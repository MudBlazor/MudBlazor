// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

function hasStableScrollbarGutter(style: CSSStyleDeclaration): boolean {
    const gutter = style.scrollbarGutter || style.getPropertyValue?.('scrollbar-gutter') || '';
    return gutter.includes('stable');
}

function getScrollbarWidth(element: HTMLElement): number {
    if (element === document.body || element === document.documentElement) {
        if (hasStableScrollbarGutter(window.getComputedStyle(document.documentElement))) {
            return 0;
        }
        return Math.max(0, window.innerWidth - document.documentElement.clientWidth);
    }

    const style = window.getComputedStyle(element);
    if (hasStableScrollbarGutter(style)) {
        return 0;
    }

    const borderWidth = (Number.parseFloat(style.borderLeftWidth) || 0) + (Number.parseFloat(style.borderRightWidth) || 0);
    return Math.max(0, element.offsetWidth - element.clientWidth - borderWidth);
}

/**
 * Scroll utility interop surface used by the ScrollManager service.
 * Centralizes DOM/container edge cases such as lock nesting and container fallbacks.
 */
export default class MudScrollManager {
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
        if (this._lockCount === 0) {
            const element = (document.querySelector(selector) || document.body) as HTMLElement;
            const scrollbarWidth = getScrollbarWidth(element);

            if (scrollbarWidth > 0) {
                // Expose the measured width so locked root and fixed elements compensate without hardcoded browser assumptions.
                element.style.setProperty('--mud-scrollbar-width', `${scrollbarWidth}px`);
                element.classList.add(lockclass);
            } else {
                element.style.removeProperty('--mud-scrollbar-width');
                element.classList.add(lockclass + "-no-padding");
            }
        }
        this._lockCount++;
    }

    /**
     * Removes one scroll lock and unlocks when the lock count reaches zero.
     */
    unlockScroll(selector: string, lockclass: string) {
        this._lockCount = Math.max(0, this._lockCount - 1); // subtract 1 or stop at 0
        if (this._lockCount === 0) {
            const element = (document.querySelector(selector) || document.body) as HTMLElement;
            // Remove both lock classes so an unlock always clears whichever path locked the element.
            element.classList.remove(lockclass, lockclass + "-no-padding");
            element.style.removeProperty('--mud-scrollbar-width');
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
