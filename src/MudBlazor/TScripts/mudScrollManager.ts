// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

interface SavedStyle {
    element: HTMLElement;
    property: string;
    value: string;
    priority: string;
}

interface LockState {
    count: number;
    lockclass: string;
    savedStyles: SavedStyle[];
    unfixedAppBars: HTMLElement[];
}

function hasStableScrollbarGutter(style: CSSStyleDeclaration): boolean {
    const gutter = style.scrollbarGutter || style.getPropertyValue?.('scrollbar-gutter') || '';
    return gutter.includes('stable');
}

function locksViewport(element: HTMLElement): boolean {
    if (element === document.documentElement) {
        return true;
    }
    if (element !== document.body) {
        return false;
    }

    // Body overflow only propagates to the viewport when html has visible overflow.
    const root = window.getComputedStyle(document.documentElement);
    return (!root.overflowX || root.overflowX === 'visible') && (!root.overflowY || root.overflowY === 'visible');
}

function isLeftScrollbar(): boolean {
    const root = document.documentElement;
    const marginLeft = Number.parseFloat(window.getComputedStyle(root).marginLeft) || 0;
    return Math.round(root.getBoundingClientRect().left - marginLeft) + root.scrollLeft > 0;
}

function getScrollbarWidth(element: HTMLElement, viewport: boolean): number {
    const style = window.getComputedStyle(viewport ? document.documentElement : element);
    if (hasStableScrollbarGutter(style)) {
        return 0;
    }

    if (viewport) {
        return Math.max(0, window.innerWidth - document.documentElement.clientWidth);
    }

    const borderWidth = (Number.parseFloat(style.borderLeftWidth) || 0) + (Number.parseFloat(style.borderRightWidth) || 0);
    // offsetWidth and clientWidth are integers, but borders can be fractional at browser zoom.
    return Math.max(0, Math.floor(element.offsetWidth - element.clientWidth - borderWidth));
}

function isViewportPositioned(element: HTMLElement): boolean {
    const position = window.getComputedStyle(element).position;
    if (position === 'fixed') {
        return true;
    }
    if (position !== 'absolute') {
        return false;
    }

    const offsetParent = element.offsetParent;
    if (!offsetParent || offsetParent === document.documentElement) {
        return true;
    }
    return offsetParent === document.body && window.getComputedStyle(document.body).position === 'static';
}

function saveAndSetStyle(savedStyles: SavedStyle[], element: HTMLElement, property: string, value: string, priority: string) {
    savedStyles.push({
        element,
        property,
        value: element.style.getPropertyValue(property),
        priority: element.style.getPropertyPriority(property),
    });
    element.style.setProperty(property, value, priority);
}

function lockViewport(element: HTMLElement, lockclass: string, scrollbarWidth: number): Pick<LockState, 'savedStyles' | 'unfixedAppBars'> {
    const leftScrollbar = isLeftScrollbar();
    const paddingProp = leftScrollbar ? 'padding-left' : 'padding-right';
    const sideVar = leftScrollbar ? '--mud-scrollbar-width-left' : '--mud-scrollbar-width-right';
    const appbarSideVar = leftScrollbar ? '--mud-appbar-scrollbar-left' : '--mud-appbar-scrollbar-right';

    const elementStyle = window.getComputedStyle(element);
    const elementPrePadding = Number.parseFloat(elementStyle.getPropertyValue(paddingProp)) || 0;
    const elementPrePriority = element.style.getPropertyPriority(paddingProp);

    const appbars = Array.from(element.querySelectorAll<HTMLElement>('.mud-appbar-fixed-top, .mud-appbar-fixed-bottom'));
    const unfixedAppBars: HTMLElement[] = [];
    const trackedAppBars: Array<{
        appbar: HTMLElement;
        preWidth: number;
        preLeft: number;
        prePadding: number;
        prePriority: string;
        drawerHandled: boolean;
    }> = [];

    for (const appbar of appbars) {
        if (!isViewportPositioned(appbar)) {
            unfixedAppBars.push(appbar);
            continue;
        }
        const style = window.getComputedStyle(appbar);
        trackedAppBars.push({
            appbar,
            preWidth: appbar.offsetWidth,
            preLeft: appbar.getBoundingClientRect().left,
            prePadding: Number.parseFloat(style.getPropertyValue(paddingProp)) || 0,
            prePriority: appbar.style.getPropertyPriority(paddingProp),
            drawerHandled: style.getPropertyValue(appbarSideVar).trim() === '0px',
        });
    }

    const savedStyles: SavedStyle[] = [];
    for (const appbar of unfixedAppBars) {
        appbar.classList.add('mud-scroll-lock-unfixed');
    }

    element.style.setProperty('--mud-scrollbar-width', `${scrollbarWidth}px`);
    element.style.setProperty(sideVar, `${scrollbarWidth}px`);
    saveAndSetStyle(savedStyles, element, paddingProp, `${elementPrePadding + scrollbarWidth}px`, elementPrePriority);
    element.classList.add(lockclass, 'mud-scroll-lock-viewport');

    // Read post-lock geometry for all fixed AppBars before writing inline fallback styles.
    const postStates = trackedAppBars.map(item => ({
        ...item,
        postWidth: item.appbar.offsetWidth,
        postLeft: item.appbar.getBoundingClientRect().left,
        postPadding: Number.parseFloat(window.getComputedStyle(item.appbar).getPropertyValue(paddingProp)) || 0,
    }));

    for (const item of postStates) {
        if (item.drawerHandled) {
            continue;
        }
        const changed = item.postWidth > item.preWidth || Math.abs(item.postLeft - item.preLeft) >= 0.5;
        if (!changed) {
            item.appbar.classList.add('mud-scroll-lock-unfixed');
            unfixedAppBars.push(item.appbar);
        } else if (item.postPadding < item.prePadding + scrollbarWidth - 0.5) {
            saveAndSetStyle(savedStyles, item.appbar, paddingProp, `${item.prePadding + scrollbarWidth}px`, item.prePriority);
        }
    }

    return { savedStyles, unfixedAppBars };
}

/**
 * Scroll utility interop surface used by the ScrollManager service.
 * Centralizes DOM/container edge cases such as lock nesting and container fallbacks.
 */
export default class MudScrollManager {
    #locks = new Map<HTMLElement, LockState>();
    _lockCount = 0; // internal tracking for the # of overlay locks

    /**
     * Scrolls the year list to center a selected year.
     */
    scrollToYear(elementId: string) {
        const element = document.getElementById(elementId);

        if (element) {
            const parent = element.parentNode as HTMLElement;
            parent.scrollTop = element.offsetTop - parent.offsetTop - element.scrollHeight * 3;
        }
    }

    /**
     * Scrolls a list container so the target item is aligned to the top.
     */
    scrollToListItem(elementId: string) {
        const element = document.getElementById(elementId);
        if (element) {
            const parent = element.parentElement;
            if (parent) {
                parent.scrollTop = element.offsetTop;
            }
        }
    }

    /**
     * Scrolls the selected container, or the root document element when not found.
     */
    scrollTo(selector: string | null, left: number, top: number, behavior: ScrollBehavior) {
        // querySelector turns a null selector into "null", which matches nothing, so the document element is used.
        const element = document.querySelector(selector as string) || document.documentElement;
        element.scrollTo({ left, top, behavior });
    }

    /**
     * Scrolls an element back to its top, keeping its horizontal position.
     */
    resetScrollTop(element: HTMLElement | null | undefined) {
        if (element)
            element.scrollTop = 0;
    }

    /**
     * Scrolls the target element into view with centered vertical alignment.
     */
    scrollIntoView(selector: string | null, behavior: ScrollBehavior) {
        // querySelector turns a null selector into "null", which matches nothing, so the document element is used.
        const element = document.querySelector(selector as string) || document.documentElement;
        if (element)
            element.scrollIntoView({ behavior, block: 'center', inline: 'start' });
    }

    /**
     * Scrolls a container (or page) to its bottom edge.
     */
    scrollToBottom(selector: string, behavior: ScrollBehavior) {
        const element = document.querySelector(selector);
        if (element) {
            element.scrollTo({
                top: element.scrollHeight,
                behavior: behavior
            });
        } else {
            window.scrollTo({
                top: document.body.scrollHeight,
                behavior: behavior
            });
        }
    }

    /**
     * Adds a scroll-lock class with lock counting to support nested overlays.
     */
    lockScroll(selector: string, lockclass: string) {
        const element = (document.querySelector(selector) || document.body) as HTMLElement;
        const existing = this.#locks.get(element);
        if (existing) {
            existing.count++;
            this._lockCount++;
            return;
        }

        const viewport = locksViewport(element);
        const scrollbarWidth = getScrollbarWidth(element, viewport);
        let state: LockState;

        if (scrollbarWidth === 0) {
            element.classList.add(lockclass + "-no-padding");
            state = { count: 1, lockclass, savedStyles: [], unfixedAppBars: [] };
        } else if (viewport && lockclass === 'scroll-locked') {
            const { savedStyles, unfixedAppBars } = lockViewport(element, lockclass, scrollbarWidth);
            state = { count: 1, lockclass, savedStyles, unfixedAppBars };
        } else {
            element.classList.add(lockclass);
            state = { count: 1, lockclass, savedStyles: [], unfixedAppBars: [] };
        }

        this.#locks.set(element, state);
        this._lockCount++;
    }

    /**
     * Removes one scroll lock and unlocks when the lock count reaches zero.
     */
    unlockScroll(selector: string, lockclass: string) {
        const element = (document.querySelector(selector) || document.body) as HTMLElement;
        const state = this.#locks.get(element);
        this._lockCount = Math.max(0, this._lockCount - 1); // subtract 1 or stop at 0

        if (!state) {
            // Remove both lock classes so an unlock always clears whichever path locked the element.
            element.classList.remove(lockclass, lockclass + "-no-padding", 'mud-scroll-lock-viewport');
            return;
        }

        state.count--;
        if (state.count === 0) {
            this.#locks.delete(element);
            element.classList.remove(state.lockclass, state.lockclass + "-no-padding", lockclass, lockclass + "-no-padding", 'mud-scroll-lock-viewport');
            element.style.removeProperty('--mud-scrollbar-width');
            element.style.removeProperty('--mud-scrollbar-width-left');
            element.style.removeProperty('--mud-scrollbar-width-right');
            for (const saved of state.savedStyles) {
                if (saved.value) {
                    saved.element.style.setProperty(saved.property, saved.value, saved.priority);
                } else {
                    saved.element.style.removeProperty(saved.property);
                }
            }
            for (const appbar of state.unfixedAppBars) {
                appbar.classList.remove('mud-scroll-lock-unfixed');
            }
        }
    }

    /**
     * Jumps near a virtualized item and then refines position once the target renders.
     */
    scrollToVirtualizedItem(containerId: string, itemIndex: number, itemHeight: number, targetItemId: string, behaviorString: string) {
        const container = document.getElementById(containerId);
        if (!container) {
            console.warn(`ScrollManager.scrollToVirtualizedItem: Container with id '${containerId}' not found.`);
            return;
        }

        // Calculate initial estimated scroll position
        const isScrollable = container.scrollHeight > container.clientHeight || container.scrollWidth > container.clientWidth;
        const actualContainer = (container === document.documentElement || container === document.body) && !isScrollable ? window : container;

        requestAnimationFrame(() => {
            // Apply the estimated scroll position.
            if (actualContainer === window) {
                actualContainer.scrollTo(0, itemIndex * itemHeight);
            } else {
                (actualContainer as HTMLElement).scrollTop = itemIndex * itemHeight;
            }

            requestAnimationFrame(() => {
                const targetElement = document.getElementById(targetItemId);
                if (targetElement) {
                    const scrollBehavior = behaviorString === 'smooth' ? 'smooth' : 'auto';
                    targetElement.scrollIntoView({ behavior: scrollBehavior, block: 'nearest', inline: 'nearest' });
                }
            });
        });
    }
}
