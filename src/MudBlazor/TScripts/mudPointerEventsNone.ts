// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

import type { DotNet } from "@microsoft/dotnet-js-interop";

/**
 * Mirrors the .NET PointerEventsNoneOptions.
 */
export type PointerEventsNoneOptions = {
    enableLogging: boolean;
    subscribeDown: boolean;
    subscribeUp: boolean;
};

type Registration = {
    dotNetReference: DotNet.DotNetObject;
    ownerId: string | null;
};

/**
 * Recovers pointer hits for elements intentionally styled with `pointer-events: none`.
 * Temporarily enables pointer events to perform hit-testing and report matches to .NET.
 *
 * The page has one instance, but several .NET services can use it: one per render mode on a mixed page, and a new one whenever the page gets a new circuit.
 * Each registration keeps the .NET reference it came with, so events reach the service that owns the element.
 */
export default class MudPointerEventsNone {
    logger: (...data: unknown[]) => void = () => { };
    pointerDownHandlerRef: ((event: PointerEvent) => void) | null = null;
    pointerUpHandlerRef: ((event: PointerEvent) => void) | null = null;
    pointerDownMap = new Map<string, Registration>();
    pointerUpMap = new Map<string, Registration>();

    /**
     * Starts global pointer listeners for an element configured with pointer-events-none behavior.
     * The owner ID groups the elements of one .NET service, because interop wraps the same .NET reference in a new object for every call.
     * It is optional so scripts that wrap this function and don't pass it on keep working.
     */
    listenForPointerEvents(dotNetReference: DotNet.DotNetObject | null, elementId: string | null, options: PointerEventsNoneOptions | null, ownerId: string | null = null) {
        if (!options) {
            this.logger("options object is required but was not provided");
            return;
        }

        if (options.enableLogging) {
            this.logger = (msg, ...args) => console.log("[MudBlazor | PointerEventsNone]", msg, ...args);
        } else {
            this.logger = () => { };
        }

        this.logger("Called listenForPointerEvents", { dotNetReference, elementId, options, ownerId });

        if (!dotNetReference) {
            this.logger("dotNetReference is required but was not provided");
            return;
        }

        if (!elementId) {
            this.logger("elementId is required but was not provided");
            return;
        }

        if (!options.subscribeDown && !options.subscribeUp) {
            this.logger("No subscriptions added: both subscribeDown and subscribeUp are false");
            return;
        }

        const registration: Registration = { dotNetReference, ownerId };

        if (options.subscribeDown) {
            this.logger("Subscribing to 'pointerdown' for element:", elementId);
            this.pointerDownMap.set(elementId, registration);

            if (!this.pointerDownHandlerRef) {
                this.logger("Registering global 'pointerdown' event listener");
                this.pointerDownHandlerRef = this.pointerDownHandler.bind(this);
                document.addEventListener("pointerdown", this.pointerDownHandlerRef, false);
            }
        }

        if (options.subscribeUp) {
            this.logger("Subscribing to 'pointerup' events for element:", elementId);
            this.pointerUpMap.set(elementId, registration);

            if (!this.pointerUpHandlerRef) {
                this.logger("Registering global 'pointerup' event listener");
                this.pointerUpHandlerRef = this.pointerUpHandler.bind(this);
                document.addEventListener("pointerup", this.pointerUpHandlerRef, false);
            }
        }
    }

    /**
     * Handles global pointerdown and routes matching IDs to .NET.
     */
    pointerDownHandler(event: PointerEvent) {
        this._handlePointerEvent(event, this.pointerDownMap, "RaiseOnPointerDown");
    }

    /**
     * Handles global pointerup and routes matching IDs to .NET.
     */
    pointerUpHandler(event: PointerEvent) {
        this._handlePointerEvent(event, this.pointerUpMap, "RaiseOnPointerUp");
    }

    _handlePointerEvent(event: PointerEvent, map: Map<string, Registration>, raiseMethod: string) {
        if (map.size === 0) {
            this.logger("No elements registered for", raiseMethod);
            return;
        }

        const elements: HTMLElement[] = [];
        for (const id of map.keys()) {
            const element = document.getElementById(id);
            if (element) {
                elements.push(element);
            } else {
                this.logger("Element", id, "not found in DOM");
            }
        }

        if (elements.length === 0) {
            this.logger("None of the registered elements were found in the DOM for", raiseMethod);
            return;
        }

        // Set the pointer events of each element to auto so they are returned in the elementsFromPoint
        elements.forEach(x => x.style.pointerEvents = "auto");

        // Get the elements directly under the event
        const elementsFromPoint = document.elementsFromPoint(event.clientX, event.clientY);

        // Reset the pointer events to none
        elements.forEach(x => x.style.pointerEvents = "none");

        const matchingIds: string[] = [];

        // Start checking the topmost element and work our way down
        for (const element of elementsFromPoint) {
            // If the element is not in the map then it should be treated
            // as a blocking element, so we break the loop.
            if (!element.id || !map.has(element.id)) {
                break;
            }

            if (this._shouldIgnorePointerEvent(element as HTMLElement, event.target)) {
                this.logger("Ignoring pointer event for element", element.id);
                continue;
            }

            matchingIds.push(element.id);
        }

        if (matchingIds.length === 0) {
            this.logger("No matching registered elements found under pointer for", raiseMethod);
            return;
        }

        this.logger("Raising", raiseMethod, "for matching element(s):", matchingIds);

        // Grouped before calling .NET, because WebAssembly runs the handler synchronously and it may cancel registrations.
        const callsByOwner = new Map<string | null, { dotNetReference: DotNet.DotNetObject; elementIds: string[] }>();
        for (const id of matchingIds) {
            const { dotNetReference, ownerId } = map.get(id)!;
            const call = callsByOwner.get(ownerId);
            if (call) {
                call.elementIds.push(id);
            } else {
                callsByOwner.set(ownerId, { dotNetReference, elementIds: [id] });
            }
        }

        for (const { dotNetReference, elementIds } of callsByOwner.values()) {
            dotNetReference.invokeMethodAsync(raiseMethod, elementIds);
        }
    }

    _shouldIgnorePointerEvent(element: HTMLElement, target: EventTarget | null) {
        const ignoreElementId = element.dataset["modelessIgnoreElementId"];
        if (!ignoreElementId || !(target instanceof Element)) {
            return false;
        }

        const ignoreElement = document.getElementById(ignoreElementId);
        return !!ignoreElement && ignoreElement.contains(target);
    }

    /**
     * Stops pointer listener participation for a specific element ID.
     */
    cancelListener(elementId: string | null) {
        if (!elementId) {
            this.logger("cancelListener called with invalid elementId");
            return;
        }

        const hadDown = this.pointerDownMap.delete(elementId);
        const hadUp = this.pointerUpMap.delete(elementId);

        if (hadDown || hadUp) {
            this.logger("Cancelled listener for element", elementId);
        } else {
            this.logger("No active listener found for element", elementId);
        }

        if (this.pointerDownMap.size === 0 && this.pointerDownHandlerRef) {
            this.logger("No more elements listening for 'pointerdown' — removing global event listener");
            document.removeEventListener("pointerdown", this.pointerDownHandlerRef);
            this.pointerDownHandlerRef = null;
        }

        if (this.pointerUpMap.size === 0 && this.pointerUpHandlerRef) {
            this.logger("No more elements listening for 'pointerup' — removing global event listener");
            document.removeEventListener("pointerup", this.pointerUpHandlerRef);
            this.pointerUpHandlerRef = null;
        }
    }

    /**
     * Stops tracking the elements of one owner, or every element when no owner is given.
     * The global listeners are removed once no elements are left.
     */
    dispose(ownerId: string | null = null) {
        this.logger("Disposing", ownerId ?? "all owners");

        for (const map of [this.pointerDownMap, this.pointerUpMap]) {
            for (const [elementId, registration] of map) {
                if (ownerId === null || registration.ownerId === ownerId) {
                    this.cancelListener(elementId);
                }
            }
        }
    }
}
