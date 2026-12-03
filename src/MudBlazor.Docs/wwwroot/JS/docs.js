// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

//General functions for Docs page
class MudBlazorDocs {

    _nearViewport = { observers: new WeakMap(), pending: new Map(), timer: 0, listening: false, lastScroll: -Infinity };

    // return the inner text of the element referenced by given element id
    getInnerTextById(id) {
        let element = document.getElementById(id)
        if (!element)
            return null;
        return element.innerText;
    }

    // Local storage access for the docs' BrowserStorage service.
    // Browsers can block storage, for example when site data is disabled, so reads fall back to null and writes are dropped instead of throwing.
    getStorageItem(key) {
        try {
            return window.localStorage.getItem(key);
        } catch (e) {
            return null;
        }
    }

    setStorageItem(key, value) {
        try {
            window.localStorage.setItem(key, value);
        } catch (e) {
            // Storage is blocked or full; the value just won't persist.
        }
    }

    // Calls OnNearViewport once when the element comes within a viewport height of the visible area.
    // Docs pages use it to render a live example only when the reader gets close to it.
    observeNearViewport(element, dotNetRef) {
        if (!element) {
            return;
        }

        if (!('IntersectionObserver' in window)) {
            this._notifyNearViewport(dotNetRef);
            return;
        }

        const state = this._nearViewport;
        if (!state.listening) {
            state.listening = true;
            // Only the page's own scroll counts, so inner scrollers such as the nav menu don't hold examples back.
            window.addEventListener('scroll', () => {
                state.lastScroll = performance.now();
                this._holdPinnedHeading();

                if (state.pending.size) {
                    this._scheduleNearViewportFlush();
                }
            }, { passive: true });
        }

        const observer = new IntersectionObserver(entries => {
            for (const entry of entries) {
                if (entry.isIntersecting) {
                    state.pending.set(element, dotNetRef);
                } else {
                    state.pending.delete(element);
                }
            }

            if (performance.now() - state.lastScroll >= this._scrollPauseMilliseconds) {
                this._flushNearViewport();
            } else {
                this._scheduleNearViewportFlush();
            }
        }, { rootMargin: '100% 0px' });
        state.observers.set(element, observer);
        observer.observe(element);
    }

    unobserveNearViewport(element) {
        if (!element) {
            return;
        }

        const state = this._nearViewport;
        state.observers.get(element)?.disconnect();
        state.observers.delete(element);
        state.pending.delete(element);
    }

    // While the page scrolls, examples wait until it pauses.
    // A smooth scroll to an anchor fixes its destination when it starts, so rendering every example it passes would push the target out of view.
    _scrollPauseMilliseconds = 100;

    _scheduleNearViewportFlush() {
        const state = this._nearViewport;
        clearTimeout(state.timer);
        state.timer = setTimeout(() => this._flushNearViewport(), this._scrollPauseMilliseconds);
    }

    _flushNearViewport() {
        const state = this._nearViewport;
        clearTimeout(state.timer);
        state.timer = 0;
        const pending = [...state.pending];
        if (!pending.length) {
            return;
        }

        // Examples grow from their placeholder height when they render, and again when they load their data, which pushes the section the reader is looking at down the page.
        // The browser's scroll anchoring doesn't hold it in place when the growing example straddles the top of the screen, so keep that section's heading where it is.
        // The URL's fragment names the section a link scrolled to, or the one the contents list marks as current.
        // At the top of the page nothing above the reader can grow, and a link to a section has yet to scroll there.
        const onScreen = x => x && x.getBoundingClientRect().top >= 0 && x.getBoundingClientRect().top < window.innerHeight;
        let linked = null;
        try {
            linked = location.hash.length > 1 ? document.getElementById(decodeURIComponent(location.hash.slice(1))) : null;
        } catch {
            // A fragment that isn't valid percent-encoding names no section.
        }

        const heading = onScreen(linked) ? linked : [...document.querySelectorAll('.docs-section-anchor')].find(onScreen);
        if (heading && window.scrollY > 0) {
            this._pinHeading(heading);
        }

        for (const [element, dotNetRef] of pending) {
            this.unobserveNearViewport(element);
            this._notifyNearViewport(dotNetRef);
        }
    }

    // Holds the heading at its place on screen while the page grows, until the reader scrolls, presses a key or clicks, or a few seconds pass.
    _pinHeading(heading) {
        const state = this._nearViewport;
        state.pin = { heading, top: heading.getBoundingClientRect().top, scrollY: window.scrollY, until: performance.now() + 3000 };
        if (state.pinObserver) {
            return;
        }

        const release = () => state.pin = null;
        for (const type of ['wheel', 'touchstart', 'keydown', 'pointerdown']) {
            window.addEventListener(type, release, { passive: true, capture: true });
        }

        state.pinObserver = new ResizeObserver(() => this._holdPinnedHeading());
        state.pinObserver.observe(document.body);
    }

    _holdPinnedHeading() {
        const state = this._nearViewport;
        const pin = state.pin;
        if (!pin) {
            return;
        }

        if (!pin.heading.isConnected || performance.now() > pin.until) {
            state.pin = null;
            return;
        }

        const shift = pin.heading.getBoundingClientRect().top - pin.top;
        const scrolled = window.scrollY - pin.scrollY;
        pin.scrollY = window.scrollY;
        if (Math.abs(shift) <= 1) {
            return;
        }

        // Content growing above the heading moves it without scrolling the page.
        // When the heading moved exactly as far as the page scrolled, something scrolled the page instead, such as a link to another section, so stop holding the heading.
        if (Math.abs(shift + scrolled) <= 1) {
            state.pin = null;
            return;
        }

        window.scrollBy(0, shift);
        pin.scrollY = window.scrollY;
    }

    _notifyNearViewport(dotNetRef) {
        dotNetRef.invokeMethodAsync('OnNearViewport').catch(() => { });
    }

    //scrolls to the active nav link in the NavMenu
    scrollToActiveNavLink() {
        let element = document.querySelector('.mud-nav-link.active');
        if (!element) return;
        element.scrollIntoView({ block: 'center', behavior: 'smooth' })
    }

    // Detects whether an ad blocker (or network filter) is preventing
    // Carbon Ads from rendering in the docs page.
    // Strategy:
    //   1. Inject a hidden bait element using class names from common
    //      ad-blocker filter lists (EasyList) and check whether it gets
    //      hidden/removed by element-hiding cosmetic filters.
    //   2. Check whether Carbon Ads injected its '#carbonads' container.
    //      Network-level blockers don't hide the bait but do prevent
    //      the carbon.js script from running at all.
    // Resolves true if either signal indicates the ad was blocked.
    // The wait gives the ad-blocker time to act and the carbon.js
    // script time to load on slow connections.
    detectAdBlock(waitMilliseconds) {
        return new Promise((resolve) => {
            const bait = document.createElement('div');
            bait.className = 'ad-banner ads adsbox doubleclick ad-placement carbon-ads';
            bait.setAttribute('aria-hidden', 'true');
            bait.style.cssText = 'position:absolute;left:-10000px;top:-10000px;width:1px;height:1px;pointer-events:none;';
            bait.innerHTML = '&nbsp;';
            document.body.appendChild(bait);

            const wait = typeof waitMilliseconds === 'number' && waitMilliseconds >= 0
                ? waitMilliseconds
                : 2000;

            setTimeout(() => {
                let baitBlocked = false;
                try {
                    const style = window.getComputedStyle(bait);
                    baitBlocked = !bait.offsetParent ||
                        bait.offsetHeight === 0 ||
                        style.display === 'none' ||
                        style.visibility === 'hidden';
                } catch (e) {
                    baitBlocked = false;
                }
                bait.remove();

                const carbonLoaded = !!document.getElementById('carbonads');

                resolve(baitBlocked || !carbonLoaded);
            }, wait);
        });
    }
};
window.mudBlazorDocs = new MudBlazorDocs();

// Workaround for #5482
if(typeof window.GoogleAnalyticsInterop === 'undefined') {
    window.GoogleAnalyticsInterop = {
        debug : false,
        navigate(){},
        trackEvent(){},
        configure(){}
    };
}

// Updates the background colour of the loading screen.
function setThemeForLoader(loadingScreen, observer) {
    let darkLightThemeValue;
    try {
        darkLightThemeValue = JSON.parse(window.mudBlazorDocs.getStorageItem('userPreferences') || '{}').DarkLightTheme;
    } catch (e) {
        // An unreadable value falls back to the system theme.
    }

    let useLightTheme = darkLightThemeValue === 1 ||
        (darkLightThemeValue !== 2 && window.matchMedia('(prefers-color-scheme: light)').matches);

    if (useLightTheme) {
        // Set background-color for light theme
        loadingScreen.style.backgroundColor = '#ffffff';
    }

    observer.disconnect();
}

// Observes for DOM changes to detect the loading-screen element.
const loadingScreenObserver = new MutationObserver((mutationsList, observer) => {
    for (let mutation of mutationsList) {
        if (mutation.type === 'childList') {
            let loadingScreen = document.getElementById('loading-screen');

            if (loadingScreen) {
                setThemeForLoader(loadingScreen, observer);
                break;
            }
        }
    }
});

// Start observing the document body for changes in the DOM.
loadingScreenObserver.observe(document.body, { childList: true, subtree: true });

// Return prerender status
// For users we serve the wasm app without prerendering for bots we serve a prerendered wasm app
function getPreRender() {
    return document.documentElement.dataset.prerender;
}

// BytexDigital.Blazor.Components.CookieConsent
window.CookieConsent = {
    Data: {
        LoadedScripts: []
    },

    ReadCookie: function (name) {
        return document.cookie.match('(^|;)\\s*' + name + '\\s*=\\s*([^;]+)')?.pop() || '';
    },

    RemoveCookie: function (name) {
        document.cookie = name + "=; expires=Thu, 01 Jan 1970 00:00:00 UTC; path=/;";
    },

    SetCookie: function (cookieString) {
        document.cookie = cookieString;
    },

    ApplyPreferences: function (categories, services) {
        const activatableScriptTags = document.querySelectorAll("script[type='text/plain']");

        activatableScriptTags.forEach(originalScriptElement => {
            const requiredCategory = originalScriptElement.getAttribute("data-consent-category");

            if (!requiredCategory) return;

            if (categories.includes(requiredCategory)) {
                originalScriptElement.type = "text/javascript";
                originalScriptElement.removeAttribute("data-consent-category");

                let sourceUri = originalScriptElement.getAttribute("data-src");

                if (sourceUri) {
                    originalScriptElement.removeAttribute("data-src");
                } else {
                    sourceUri = originalScriptElement.src;
                }

                let scriptId = null;
                let scriptDataId = originalScriptElement.getAttribute("data-consent-script-id");
                let scriptDomId = originalScriptElement.id;

                // Determine ID which the script may be found with later once checking which script tags have already
                // been loaded for safe usage.
                if (scriptDataId) {
                    scriptId = scriptDataId;
                } else if (scriptDomId) {
                    scriptId = scriptDomId;
                } else if (originalScriptElement.src) {
                    scriptId = originalScriptElement.src;
                }

                // Create the new script element and copy all attributes
                const newScriptElement = document.createElement("script");
                newScriptElement.textContent = originalScriptElement.innerHTML;

                const sourceAttributes = originalScriptElement.attributes;

                for (let i = 0; i < sourceAttributes.length; i++) {
                    const attributeName = sourceAttributes[i].nodeName;

                    newScriptElement.setAttribute(
                        attributeName,
                        originalScriptElement[attributeName] || originalScriptElement.getAttribute(attributeName));
                }

                // Once the script has loaded and executed, fire an event into Blazor to let subscribers know when it is safe
                // to assume the JS libraries are ready for usage e.g. in components.
                newScriptElement.addEventListener("load", () => {
                    const loadedScript = {
                        Category: requiredCategory,
                        Id: scriptId
                    };

                    CookieConsent.Data.LoadedScripts.push(loadedScript);

                    CookieConsent.BroadcastEventAll("JsBroadcastEventScriptLoaded", JSON.stringify({
                        AllLoadedScripts: CookieConsent.Data.LoadedScripts,
                        Script: loadedScript
                    }));
                });

                // Load the script and place it in the DOM
                if (sourceUri) {
                    newScriptElement.src = sourceUri;
                }

                originalScriptElement.parentNode.replaceChild(newScriptElement, originalScriptElement);
            }
        });
    },

    ReadLoadedScripts: function () {
        return JSON.stringify(CookieConsent.Data.LoadedScripts);
    },

    /**
     * Registers a target to receive service events across the network.
     * @param context .NET object to notify when an event is broadcasted.
     * @param isWasm True if the context is Blazor WASM, false if it's Blazor Server.
     * @constructor
     */
    RegisterBroadcastReceiver: function (context, isWasm) {
        if (typeof window.CookieConsentContext === 'undefined') {
            console.log("CookieConsent: Creating default value for window.CookieConsentContext.Broadcasting")

            window.CookieConsentContext = {
                Broadcasting: {
                    ServerContext: null,
                    WasmContext: null
                }
            };
        }

        if (isWasm) {
            console.log("CookieConsent: Registered context for WASM");

            window.CookieConsentContext.Broadcasting.WasmContext = context;
        } else {
            console.log("CookieConsent: Registered context for Server");

            window.CookieConsentContext.Broadcasting.ServerContext = context;
        }
    },

    /**
     * Broadcasts the given event data to the other party if they have registered to receive them.
     * @param toWasm If true, will attempt to notify WASM about the event, if false, will notify the server.
     * @param eventName Name of the event.
     * @param eventDataJson JSON data of the event.
     * @constructor
     */
    BroadcastEvent: function (toWasm, eventName, eventDataJson) {
        console.log("CookieConsent: Broadcasting " + eventName + " (toWasm=" + toWasm + ") with data " + eventDataJson);

        if (toWasm && window.CookieConsentContext.Broadcasting.WasmContext !== null) {
            window.CookieConsentContext.Broadcasting.WasmContext.invokeMethodAsync("OnReceivedBroadcastAsync", eventName, eventDataJson);
        } else if (window.CookieConsentContext.Broadcasting.ServerContext !== null) {
            window.CookieConsentContext.Broadcasting.ServerContext.invokeMethodAsync("OnReceivedBroadcastAsync", eventName, eventDataJson);
        }
    },

    /**
     * Broadcasts the given event data to the both client and server if they have registered to receive them.
     * @param eventName Name of the event.
     * @param eventDataJson JSON data of the event.
     * @constructor
     */
    BroadcastEventAll: function (eventName, eventDataJson) {
        this.BroadcastEvent(true, eventName, eventDataJson);
        this.BroadcastEvent(false, eventName, eventDataJson);
    }
};
