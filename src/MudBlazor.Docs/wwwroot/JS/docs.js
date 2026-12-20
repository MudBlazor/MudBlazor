// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

//General functions for Docs page
class MudBlazorDocs {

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

    // Cookie access for the docs' CookieConsentService.
    // Browsers can block cookies when site data is disabled, so reads fall back to null and writes are dropped instead of throwing.
    getCookie(name) {
        try {
            const prefix = `${name}=`;
            for (const part of document.cookie.split(';')) {
                const trimmed = part.trim();
                if (trimmed.startsWith(prefix)) {
                    return trimmed.slice(prefix.length);
                }
            }
            return null;
        } catch (e) {
            return null;
        }
    }

    setCookie(name, value, maxAgeSeconds) {
        try {
            document.cookie = `${name}=${value}; max-age=${maxAgeSeconds}; path=/; SameSite=Lax`;
        } catch (e) {
            // Cookies are blocked; preferences won't persist.
        }
    }

    // Google Analytics (gtag.js) interop for GoogleAnalyticsService.
    // Loads gtag.js lazily only after cookie consent is granted and handles re-granting consent without injecting duplicate script tags.
    initGoogleAnalytics(measurementId) {
        try {
            window.dataLayer = window.dataLayer || [];
            if (typeof window.gtag !== 'function') {
                window.gtag = function () { window.dataLayer.push(arguments); };
            }

            const scriptId = 'mud-ga-gtag';
            if (!document.getElementById(scriptId)) {
                const script = document.createElement('script');
                script.id = scriptId;
                script.async = true;
                script.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(measurementId)}`;
                document.head.appendChild(script);

                window.gtag('js', new Date());
                window.gtag('config', measurementId, { send_page_view: false });
            } else {
                window.gtag('consent', 'update', { analytics_storage: 'granted' });
            }
        } catch (e) {
            // Ignore failures when analytics is blocked by privacy extensions or strict browsers.
        }
    }

    trackPageView(pagePath) {
        try {
            if (typeof window.gtag === 'function') {
                window.gtag('event', 'page_view', {
                    page_path: pagePath,
                    page_location: window.location.href,
                    page_title: document.title
                });
            }
        } catch (e) {
            // Ignore failures when analytics is blocked.
        }
    }

    revokeGoogleAnalytics() {
        try {
            if (typeof window.gtag === 'function') {
                window.gtag('consent', 'update', { analytics_storage: 'denied' });
            }
        } catch (e) {
            // Ignore failures when analytics is blocked.
        }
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
