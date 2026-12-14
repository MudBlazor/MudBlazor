// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

import type { DotNet } from "@microsoft/dotnet-js-interop";

// Legacy Internet Explorer text range API, still feature-detected before the standard selection APIs.
type TextRange = {
    collapse(start: boolean): void;
    moveStart(unit: string, count: number): void;
    moveEnd(unit: string, count: number): void;
    select(): void;
};

// The interop passes arbitrary elements, so the text APIs are optional and feature-detected.
type ReferenceElement = HTMLElement & {
    type?: string;
    selectionStart?: number | null;
    selectionEnd?: number | null;
    setSelectionRange?: (start: number, end: number) => void;
    createTextRange?: () => TextRange;
    select?: () => void;
    // Expandos the helpers store on the element across interop calls.
    mudblazor_savedFocus?: Element | null;
    _mudBlurHandler?: (e: FocusEvent) => void;
};

type InputModality = "unknown" | "keyboard" | "pointer";

// Input types that do not take typed text, so browsers already match :focus-visible only for keyboard focus.
const nonTextInputTypes = new Set(["button", "checkbox", "radio", "range", "color", "file", "submit", "reset", "image"]);
const modifierKeys = new Set(["Control", "Alt", "AltGraph", "Meta", "Shift", "OS"]);

let inputModality: InputModality = "unknown";
// The input that moved focus to each element, so typing after a click does not turn it into keyboard focus.
let focusModality = new WeakMap<Element, InputModality>();
// The element that had focus when the window lost it; the browser focuses it again when the window regains focus.
let windowBlurredFrom: Element | null = null;

/**
 * Records whether the last user input was a key press or a pointer press, and which of them moved focus to each element.
 * Shortcut chords such as Ctrl+Tab or Alt+Tab switch browser tabs or windows and do not count as keyboard input.
 */
function trackInputModality() {
    document.addEventListener("keydown", e => {
        if (e.metaKey || e.altKey || e.ctrlKey || modifierKeys.has(e.key)) {
            return;
        }
        inputModality = "keyboard";
    }, true);
    document.addEventListener("pointerdown", () => {
        inputModality = "pointer";
    }, true);
    // Capture runs before Blazor's bubbling focusin handler, so the record exists before a component asks isFocusVisible.
    document.addEventListener("focusin", e => {
        const target = e.target as Element;
        // Returning to the tab focuses the same element again; it keeps the input that focused it originally.
        if (target !== windowBlurredFrom) {
            focusModality.set(target, inputModality);
        }
        windowBlurredFrom = null;
    }, true);
    window.addEventListener("blur", e => {
        // Only the window's own blur, not an element's blur seen while it travels to the target.
        if (e.target === e.currentTarget) {
            windowBlurredFrom = document.activeElement;
        }
    });
}

if (typeof document !== "undefined") {
    trackInputModality();
}

/**
 * Forgets the last input and every recorded focus so tests start from the state of a freshly loaded page.
 */
export function resetInputModality() {
    inputModality = "unknown";
    focusModality = new WeakMap();
    windowBlurredFrom = null;
}

function isTextEntry(element: Element) {
    if (element instanceof HTMLTextAreaElement) {
        return true;
    }
    if (element instanceof HTMLInputElement) {
        return !nonTextInputTypes.has(element.type.toLowerCase());
    }
    return element instanceof HTMLElement && element.isContentEditable;
}

/**
 * Shared ElementReference interop surface for focus, selection, and DOM metrics.
 * Centralizes browser-specific behavior used by components and extension helpers.
 */
export default class MudElementReference {
    listenerId = 0;
    eventListeners: Record<number, EventListener> = {};

    /**
     * Some input types (e.g., "email" and "number") can surface caret APIs but still throw at runtime when selecting ranges.
     */
    _supportsTextSelection(element: ReferenceElement | null | undefined) {
        if (!element) {
            return false;
        }

        const tagName = element.tagName?.toUpperCase();
        if (tagName === 'TEXTAREA') {
            return true;
        }

        if (tagName !== 'INPUT') {
            return typeof element.setSelectionRange === 'function'
                || !!element.createTextRange
                || typeof element.selectionStart === 'number';
        }

        const type = (element.type || 'text').toLowerCase();
        return type === 'text'
            || type === 'search'
            || type === 'tel'
            || type === 'url'
            || type === 'password';
    }

    /**
     * Moves focus to the provided element.
     */
    focus (element: HTMLElement | null | undefined) {
        if (element)
        {
            element.focus();
        }
    }

    /**
     * Removes focus from the provided element.
     */
    blur(element: HTMLElement | null | undefined) {
        if (element) {
            element.blur();
        }
    }

    /**
     * Focuses the first tabbable descendant, with optional skipping.
     * Falls back to the container when not enough tabbable elements exist.
     */
    focusFirst (element: HTMLElement | null | undefined, skip = 0, min = 0) {
        if (element)
        {
            // Looked up on window at call time, so an application that replaces the global still affects focus trapping.
            const tabbables = window.getTabbableElements(element);
            // Fallback avoids trapping focus when a dialog/container has too few tabbable children.
            if (tabbables.length <= min)
                element.focus();
            else
                tabbables[skip]!.focus();
        }
    }

    /**
     * Focuses the descendant marked to take focus first, such as a calendar's selected day.
     * Falls back to the first tabbable descendant when none is marked or the marked one can't take focus.
     */
    focusInitial (element: HTMLElement | null | undefined, skip = 0, min = 0) {
        const marked = element?.querySelector<HTMLElement>("[data-mud-initial-focus]");
        marked?.focus();
        if (!marked || document.activeElement !== marked) {
            this.focusFirst(element, skip, min);
        }
    }

    /**
     * Focuses the last tabbable descendant, with optional reverse skipping.
     * Falls back to the container when not enough tabbable elements exist.
     */
    focusLast (element: HTMLElement | null | undefined, skip = 0, min = 0) {
        if (element)
        {
            const tabbables = window.getTabbableElements(element);
            if (tabbables.length <= min)
                element.focus();
            else
                tabbables[tabbables.length - skip - 1]!.focus();
        }
    }

    registerFocusTrap(root: HTMLElement, top: HTMLElement, firstBumper: HTMLElement, fallback: HTMLElement, lastBumper: HTMLElement, bottom: HTMLElement) {
        // A dialog's close button is rendered before the trap, so the dialog marks its trap to have the button included between the last control and the first.
        const dialog = root.hasAttribute("data-mud-trap-close-button") ? root.closest<HTMLElement>(".mud-dialog") : null;
        // Looked up each time because the button can come and go, and left out when the title bar has other controls, which Shift+Tab would skip.
        const getCloseButton = () => {
            const title = dialog?.querySelector(":scope > .mud-dialog-title");
            const controls = title ? window.getTabbableElements(title) : [];
            return controls.length === 1 && controls[0]!.matches(".mud-button-close") ? controls[0]! : null;
        };
        const focusCloseButton = () => {
            const closeButton = getCloseButton();
            closeButton?.focus();
            return closeButton !== null && document.activeElement === closeButton;
        };

        const focusBoundary = (bumper: HTMLElement, backwards: (event: FocusEvent) => boolean) => {
            bumper.addEventListener("focus", event => {
                if (bumper.tabIndex < 0) return;

                if ((bumper === firstBumper || bumper === lastBumper) && cameFromContent(event) && focusCloseButton()) return;

                // Focus events must wrap in the browser before another Tab can leave the trap.
                if (backwards(event)) {
                    this.focusLast(root, 2, 4);
                } else {
                    this.focusFirst(root, 2, 4);
                }
            });
        };

        // Focus leaving an iframe has no related target, so only a known outside element reverses a bumper.
        const cameFromOutside = (event: FocusEvent) =>
            event.relatedTarget instanceof Node && !root.contains(event.relatedTarget);

        // An outer guard keeps focus when the control it wraps to can't take it, and going back to the close button from there would loop.
        const cameFromContent = (event: FocusEvent) =>
            !cameFromOutside(event) && event.relatedTarget !== top && event.relatedTarget !== bottom;

        focusBoundary(top, () => false);
        focusBoundary(firstBumper, event => !cameFromOutside(event));
        focusBoundary(lastBumper, cameFromOutside);
        focusBoundary(bottom, () => true);
        root.addEventListener("focus", () => fallback.focus());

        // A replaced MudDialog leaves this handler behind, which does nothing because its removed elements can't take focus.
        dialog?.addEventListener("keydown", event => {
            if (event.key !== "Tab" || event.ctrlKey || event.defaultPrevented) return;

            const closeButton = getCloseButton();
            if (closeButton === null || document.activeElement !== closeButton) return;

            // Without a listed control to focus, the browser moves on from the content's edge, because the content can have tab stops that getTabbableElements doesn't list, such as scrollable text.
            if (event.shiftKey) {
                this.focusLast(root, 2, 4);
                if (document.activeElement === closeButton) {
                    lastBumper.focus();
                } else {
                    event.preventDefault();
                }
            } else if (window.getTabbableElements(root).length <= 4) {
                fallback.focus();
            }
        });
    }

    /**
     * Stores the currently active element on the container for later restoration.
     */
    saveFocus (element: ReferenceElement | null | undefined) {
        if (element)
        {
            // Store on the container instance so restoration survives intermediate re-renders.
            element['mudblazor_savedFocus'] = document.activeElement;
        }
    }

    /**
     * Returns whether the focused element shows a keyboard focus indicator.
     * Browsers re-focus an element when its tab regains focus, and dialogs restore focus by script; only :focus-visible separates keyboard focus from those.
     * Text inputs match :focus-visible for any focus, so for them the input that moved focus there decides: focus after a pointer press is not keyboard focus.
     */
    isFocusVisible() {
        try {
            const element = document.activeElement;
            if (!element?.matches(':focus-visible')) {
                return false;
            }
            return !(focusModality.get(element) === "pointer" && isTextEntry(element));
        } catch (_) {
            // Browsers without :focus-visible keep treating every focus as keyboard focus.
            return true;
        }
    }

    /**
     * Restores focus previously captured by saveFocus.
     */
    restoreFocus (element: ReferenceElement | null | undefined) {
        if (element)
        {
            const previous = element['mudblazor_savedFocus'] as HTMLElement | null | undefined;
            delete element['mudblazor_savedFocus'];
            if (previous)
                previous.focus();
        }
    }

    /**
     * Selects a text range and focuses the element.
     * Uses legacy-compatible APIs when needed.
     */
    selectRange(element: ReferenceElement | null | undefined, pos1: number, pos2: number) {
        if (element)
        {
            if (this._supportsTextSelection(element)) {
                if (element.createTextRange) {
                    const selRange = element.createTextRange();
                    selRange.collapse(true);
                    selRange.moveStart('character', pos1);
                    selRange.moveEnd('character', pos2);
                    selRange.select();
                } else if (element.setSelectionRange) {
                    element.setSelectionRange(pos1, pos2);
                } else if (element.selectionStart) {
                    element.selectionStart = pos1;
                    element.selectionEnd = pos2;
                }
            }
            element.focus();
        }
    }

    /**
     * Sets the selection while the element has focus, and does nothing otherwise, so it never takes focus from another element.
     */
    selectRangeIfFocused(element: ReferenceElement | null | undefined, pos1: number, pos2: number) {
        if (element && document.activeElement === element) {
            this.selectRange(element, pos1, pos2);
        }
    }

    /**
     * Selects the element's full text content.
     */
    select(element: ReferenceElement | null | undefined) {
        if (element)
        {
            element.select!();
        }
    }

    /**
     * Returns a serializable bounding rectangle enriched with scroll and viewport data.
     */
    getBoundingClientRect(element: Element | null | undefined) {
        if (!element) return;

        const rect = JSON.parse(JSON.stringify(element.getBoundingClientRect()));

        rect.scrollY = window.scrollY || document.documentElement.scrollTop;
        rect.scrollX = window.scrollX || document.documentElement.scrollLeft;

        rect.windowHeight = window.innerHeight;
        rect.windowWidth = window.innerWidth;
        return rect;
    }

    /**
     * Replaces the element className in one operation.
     */
    changeCss (element: Element | null | undefined, css: string) {
        if (element)
        {
            element.className = css;
        }
    }

    /**
     * Removes a tracked event listener by event name and listener ID.
     */
    removeEventListener (element: Element, event: string, eventId: number) {
        element.removeEventListener(event, this.eventListeners[eventId]!);
        delete this.eventListeners[eventId];
    }

    /**
     * Adds an event listener that always prevents default behavior.
     * Returns a generated listener ID for later removal.
     */
    addDefaultPreventingHandler(element: Element, eventName: string) {
        const listener = function (e: Event) {
            // Only prevent default if not already prevented
            if (!e.defaultPrevented) {
                e.preventDefault();
            }
        };

        element.addEventListener(eventName, listener, { passive: false });
        this.eventListeners[++this.listenerId] = listener;
        return this.listenerId;
    }

    /**
     * Removes a default-preventing listener by its generated listener ID.
     */
    removeDefaultPreventingHandler(element: Element, eventName: string, listenerId: number) {
        this.removeEventListener(element, eventName, listenerId);
    }

    /**
     * Adds default-preventing listeners for multiple event names.
     * Returns listener IDs aligned with the provided event list.
     */
    addDefaultPreventingHandlers(element: Element, eventNames: string[]) {
        const listeners: number[] = [];

        for (const eventName of eventNames) {
            const listenerId = this.addDefaultPreventingHandler(element, eventName);
            listeners.push(listenerId);
        }

        return listeners;
    }

    /**
     * Removes default-preventing listeners for multiple event names.
     */
    removeDefaultPreventingHandlers(element: Element, eventNames: string[], listenerIds: number[]) {
        for (let index = 0; index < eventNames.length; ++index) {
            const eventName = eventNames[index]!;
            const listenerId = listenerIds[index]!;
            this.removeDefaultPreventingHandler(element, eventName, listenerId);
        }
    }

    // Some virtual keyboard flows can dismiss focus without Blazor observing the blur.
    // Bridge only those fallback cases and keep normal focus-to-control transitions on Blazor's native path.
    /**
     * Attaches a blur bridge that calls back into .NET.
     * Used as a fallback when blur doesn't move focus to another interactive element.
     */
    addOnBlurEvent(element: ReferenceElement | null | undefined, dotNetReference: DotNet.DotNetObject | null | undefined) {
        if (!element) return;

        // The handler outlives this call, so it keeps a reference to the instance for its cleanup.
        // oxlint-disable-next-line typescript/no-this-alias
        const elementRef = this;
        element._mudBlurHandler = function (e) {
            const relatedTarget = e.relatedTarget as Node | null;

            window.setTimeout(() => {
                if (!element || !document.contains(element)) {
                    // Virtual keyboard flows can blur after disposal; clean up to prevent stale callbacks.
                    elementRef.removeOnBlurEvent(element);
                    return;
                }

                const activeElement = document.activeElement;
                const nextFocusedElement = relatedTarget && document.contains(relatedTarget)
                    ? relatedTarget
                    : activeElement;
                const movedFocusToAnotherElement = !!nextFocusedElement
                    && nextFocusedElement !== element
                    && nextFocusedElement !== document.body
                    && nextFocusedElement !== document.documentElement;

                if (movedFocusToAnotherElement) {
                    return;
                }

                if (dotNetReference) {
                    dotNetReference.invokeMethodAsync('CallOnBlurredAsync').catch(err => {
                        console.warn("Error invoking CallOnBlurredAsync, possibly disposed:", err);
                        elementRef.removeOnBlurEvent(element);
                    });
                } else {
                    console.error("No dotNetReference found for blur fallback");
                }
            }, 0);
        };

        element.addEventListener('blur', element._mudBlurHandler);
    }

    /**
     * Detaches the blur bridge previously installed by addOnBlurEvent.
     */
    removeOnBlurEvent(element: ReferenceElement | null | undefined) {
        if (!element) return;
        if (element._mudBlurHandler) {
            element.removeEventListener('blur', element._mudBlurHandler);
            delete element._mudBlurHandler;
        }
    }
}
