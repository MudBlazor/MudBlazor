// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

import type { DotNet } from "@microsoft/dotnet-js-interop";

type SpyListener = { handler: EventListener; lastKnownElement: string | null };

// Track keyed listeners outside the class so window.mudScrollSpy keeps its exact JS API surface.
const listenersByInstance = new WeakMap<MudScrollSpy, Map<string, SpyListener>>();

// Blazor's router keeps its position in history.state, and pages with a NavigationLock need it when the user goes back.
function replaceHash(sectionId: string) {
    history.replaceState(history.state, '', window.location.pathname + window.location.search + "#" + sectionId);
}

/**
 * Scroll section tracking for the ScrollSpy service.
 * Updates URL hash and section callbacks directly in JS to minimize interop churn.
 */
export default class MudScrollSpy {
    lastKnowElement: string | null = null;
    //needed as variable to remove the event listeners
    handlerRef: EventListener | null = null;

    /**
     * Starts section tracking for a scroll container and section selector.
     */
    spying(dotnetReference: DotNet.DotNetObject, containerSelector: string, sectionClassSelector: string, listenerId = "") {
        this.unspy(listenerId);
        this.lastKnowElement = null;

        const handler: EventListener = this.handleScroll.bind(this, dotnetReference, containerSelector, sectionClassSelector, listenerId);
        if (listenerId) {
            let listeners = listenersByInstance.get(this);
            if (!listeners) {
                listeners = new Map<string, SpyListener>();
                listenersByInstance.set(this, listeners);
            }
            listeners.set(listenerId, { handler, lastKnownElement: null });
        }
        else {
            this.handlerRef = handler;
        }

        // add the event for scroll. In case of zooming this event is also fired
        document.addEventListener('scroll', handler, true);

        // a window resize could change the size of the relevant viewport
        window.addEventListener('resize', handler, true);
    }

    /**
     * Recomputes the active section and notifies .NET when it changes.
     */
    handleScroll(dotnetReference: DotNet.DotNetObject, containerSelector: string, sectionClassSelector: string, listenerId = "") {
        const container = document.querySelector(containerSelector);
        if (container === null) {
            return;
        }

        const elements = document.getElementsByClassName(sectionClassSelector);
        if (elements.length === 0) {
            return;
        }

        const containerTop = container.tagName === 'HTML' ? 0 : container.getBoundingClientRect().top;
        const containerHeight = container.clientHeight;
        const center = containerTop + containerHeight / 2.0;

        let minDifference = Number.MAX_SAFE_INTEGER;
        let foundAbove = false;
        let elementId = '';
        for (let i = 0; i < elements.length; i++) {
            const element = elements[i]!;

            const rect = element.getBoundingClientRect();
            const diff = Math.abs(rect.top - center);

            if (!foundAbove && rect.top < center) {
                // Prefer the most recent section above center so active state follows reading direction.
                foundAbove = true;
                minDifference = diff;
                elementId = element.id;
                continue;
            }

            if (foundAbove && rect.top >= center) {
                continue;
            }

            if (diff < minDifference) {
                minDifference = diff;
                elementId = element.id;
            }
        }

        const listener = listenerId ? listenersByInstance.get(this)?.get(listenerId) : undefined;
        const lastKnownElement = listener ? listener.lastKnownElement : this.lastKnowElement;

        if (elementId !== lastKnownElement) {
            if (listener) {
                listener.lastKnownElement = elementId;
            }
            this.lastKnowElement = elementId;
            // replaceState updates deep-linking without polluting browser history while scrolling.
            replaceHash(elementId);
            dotnetReference.invokeMethodAsync('SectionChangeOccured', elementId);
        }
    }

    /**
     * Marks a section as active and updates the URL hash without scrolling.
     */
    activateSection(sectionId: string, listenerId = "") {
        const element = document.getElementById(sectionId);
        if (element) {
            this.lastKnowElement = sectionId;
            if (listenerId) {
                const listener = listenersByInstance.get(this)?.get(listenerId);
                if (listener) {
                    listener.lastKnownElement = sectionId;
                }
            }
            else {
                const listeners = listenersByInstance.get(this);
                if (listeners) {
                    for (const listener of listeners.values()) {
                        listener.lastKnownElement = sectionId;
                    }
                }
            }
            replaceHash(sectionId);
        }
    }

    /**
     * Scrolls to a section ID, or to the top when no section is provided.
     */
    scrollToSection(sectionId: string) {
        if (sectionId) {
            const element = document.getElementById(sectionId);
            if (element) {
                element.scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'start' });
            }
        }
        else {
            window.scrollTo({ top: 0, behavior: 'smooth' });
        }
    }

    /**
     * Stops section tracking and removes registered listeners.
     */
    unspy(listenerId = "") {
        let handler: EventListener | null = null;
        if (listenerId) {
            const listeners = listenersByInstance.get(this);
            handler = listeners?.get(listenerId)?.handler ?? null;
            listeners?.delete(listenerId);
            if (listeners && listeners.size === 0) {
                listenersByInstance.delete(this);
            }
        }
        else {
            handler = this.handlerRef;
            this.handlerRef = null;
        }

        // Removing a null listener is a no-op in the browser, so the guard keeps the behavior of an unspy before spying.
        if (!handler) return;

        document.removeEventListener('scroll', handler, true);
        window.removeEventListener('resize', handler, true);
    }
}
