import { afterAll, afterEach, beforeAll, beforeEach, describe, expect, jest, mock, spyOn, test } from "bun:test";
import MudPopover, { mudpopoverHelper as helper } from "./mudPopover";

type Rect = { x: number; y: number; width: number; height: number };
type Placement = { maxHeight: string; top: string };

// The helper reaches its own members through the global, as entrypoint.ts installs it.
window.mudpopoverHelper = helper;
const mudpopoverHelper = helper;
const { happyDOM } = window as unknown as {
    happyDOM: { setViewport(viewport: { width: number; height: number }): void };
};
const originalViewport = { width: window.innerWidth, height: window.innerHeight };

// Renders a menu popover the way MudMenu and MudPopoverProvider do.
// happy-dom does no layout, so the anchor and content geometry is stubbed, and the content honors its inline max-height like a browser would.
function renderPopover(origins: string, anchor: Rect, naturalHeight: number): HTMLElement {
    document.body.innerHTML = `
        <div class="mud-popover-provider">
            <div id="popovercontent-test" class="mud-popover mud-popover-open ${origins} mud-popover-overflow-flip-onopen">
                <div class="mud-menu-list-wrapper"><div class="mud-list"></div></div>
            </div>
        </div>
        <div class="mud-menu"><div id="popover-test" class="mud-popover-cascading-value"></div></div>`;

    const popoverNode = document.getElementById("popover-test") as HTMLElement;
    const content = document.getElementById("popovercontent-test") as HTMLElement;
    const height = () => Math.min(naturalHeight, Number.parseFloat(content.style.maxHeight) || Infinity);

    (popoverNode.parentNode as HTMLElement).getBoundingClientRect = () => new DOMRect(anchor.x, anchor.y, anchor.width, anchor.height);
    content.getBoundingClientRect = () => new DOMRect(0, 0, 200, height());
    Object.defineProperty(content, "offsetHeight", { get: height });
    Object.defineProperty(content, "offsetWidth", { get: () => 200 });
    clearStyleOnNull(content.style);
    clearStyleOnNull((content.querySelector(".mud-list") as HTMLElement).style);
    return popoverNode;
}

// placePopover resets max-height by assigning null, which browsers treat as an empty string that clears the property.
// happy-dom stores the string "null" instead, so restore the browser behavior on this declaration.
function clearStyleOnNull(style: CSSStyleDeclaration) {
    const setProperty = style.setProperty.bind(style);
    Object.defineProperty(style, "setProperty", {
        value: (name: string, value: string | null, priority?: string) => setProperty(name, value ?? "", priority),
    });
}

// Repositions the popover several times, as scroll and resize events do while it is open, and records each result.
function placeRepeatedly(popoverNode: HTMLElement, passes = 4): Placement[] {
    const content = document.getElementById("popovercontent-test") as HTMLElement;
    const placements: Placement[] = [];
    for (let i = 0; i < passes; i++) {
        mudpopoverHelper.placePopover(popoverNode);
        placements.push({ maxHeight: content.style.maxHeight, top: content.style.top });
    }
    return placements;
}

describe("mudpopoverHelper.placePopover list height clamp", () => {
    // The anchor's bottom edge sits at 712px, 8px above the bottom of the 720px viewport.
    const anchorNearBottom: Rect = { x: 100, y: 676, width: 200, height: 36 };

    beforeAll(() => happyDOM.setViewport({ width: 1280, height: 720 }));
    afterEach(() => { document.body.innerHTML = ""; });
    afterAll(() => happyDOM.setViewport(originalViewport));

    const flipOf = () => document.getElementById("popovercontent-test")?.getAttribute("data-mudpopover-flip");

    // #13998: a menu that grows upward and fits above its anchor keeps its natural height, whichever bottom origin it uses.
    test.each(["mud-popover-bottom-left", "mud-popover-bottom-center", "mud-popover-bottom-right"])("upward list that fits keeps its natural height (%s)", (transform) => {
        const popoverNode = renderPopover(`${transform} mud-popover-anchor-bottom-right`, anchorNearBottom, 209);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "", top: "503px" }));
    });

    // #13998: a horizontal flip at the right edge keeps the vertical anchor, so the list still grows upward from it.
    test("upward list flipped horizontally keeps its natural height", () => {
        const popoverNode = renderPopover("mud-popover-bottom-left mud-popover-anchor-bottom-right", { x: 1200, y: 676, width: 48, height: 36 }, 209);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "", top: "503px" }));
        expect(flipOf()).toBe("left");
    });

    // #13998: an upward list taller than the space above clamps to that space once, instead of shrinking on every pass.
    test("upward list that overflows clamps to the space above and stays stable", () => {
        const popoverNode = renderPopover("mud-popover-bottom-left mud-popover-anchor-bottom-right", anchorNearBottom, 1440);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "688px", top: "24px" }));
    });

    // The edge clamp skips an anchor that starts above the viewport, so the upward clamp itself must keep the bottom edge on the anchor.
    test("upward list that overflows keeps its bottom edge on an anchor partly above the viewport", () => {
        const popoverNode = renderPopover("mud-popover-bottom-left mud-popover-anchor-bottom-left", { x: 100, y: -50, width: 200, height: 500 }, 800);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "450px", top: "0px" }));
    });

    // A bottom origin list that flipped down grows downward, so it is clamped to the space below like any downward list.
    test("bottom origin list flipped down clamps to the space below", () => {
        const popoverNode = renderPopover("mud-popover-bottom-left mud-popover-anchor-top-left", { x: 100, y: 200, width: 200, height: 36 }, 500);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "460px", top: "236px" }));
        expect(flipOf()).toBe("bottom");
    });

    // An upward list with less than the minimum height above its anchor stays inside the viewport instead of being pushed above it.
    test("upward list without room for the minimum height stays inside the viewport", () => {
        const popoverNode = renderPopover("mud-popover-bottom-left mud-popover-anchor-bottom-left", { x: 100, y: 20, width: 200, height: 36 }, 50);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "", top: "20px" }));
    });

    // #11894: the space above an anchor that starts inside the top gutter is measured to the anchor's own edge.
    test("upward list measures to the anchor's own top edge inside the gutter", () => {
        const popoverNode = renderPopover("mud-popover-bottom-left mud-popover-anchor-center-left", { x: 100, y: 0, width: 200, height: 200 }, 100);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "", top: "0px" }));
    });

    // #13141: a downward list taller than the space below clamps to the viewport bottom and stays stable.
    test("downward list that overflows clamps to the space below and stays stable", () => {
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-bottom-left", { x: 100, y: 64, width: 200, height: 36 }, 1440);
        expect(placeRepeatedly(popoverNode)).toEqual(Array(4).fill({ maxHeight: "596px", top: "100px" }));
    });
});

describe("mudpopoverHelper positioning math", () => {
    const anchor = { left: 100, top: 50, right: 300, bottom: 90, width: 200, height: 40 };
    const self = { left: 0, top: 0, right: 120, bottom: 80, width: 120, height: 80 };

    test.each([
        ["mud-popover-top-left mud-popover-anchor-bottom-left", { left: 100, top: 90, offsetX: 0, offsetY: 0 }],
        ["mud-popover-top-center mud-popover-anchor-bottom-center", { left: 200, top: 90, offsetX: -60, offsetY: 0 }],
        ["mud-popover-bottom-right mud-popover-anchor-top-right", { left: 300, top: 50, offsetX: -120, offsetY: -80 }],
        ["mud-popover-center-center mud-popover-anchor-center-center", { left: 200, top: 70, offsetX: -60, offsetY: -40 }],
    ])("calculatePopoverPosition for %s", (classes, expected) => {
        expect(mudpopoverHelper.calculatePopoverPosition(classes.split(" "), anchor, self)).toMatchObject(expected);
    });

    test("a position override keeps the anchor's top-left corner", () => {
        const classes = ["mud-popover-position-override", "mud-popover-top-left", "mud-popover-anchor-bottom-right"];

        expect(mudpopoverHelper.calculatePopoverPosition(classes, anchor, self)).toMatchObject({ left: 100, top: 50 });
    });

    test("getPositionForFlippedPopver positions with the flipped origins", () => {
        const classes = ["mud-popover", "mud-popover-top-left", "mud-popover-anchor-bottom-left"];

        // Flipping "top" turns a downward popover below the anchor into an upward one above it.
        expect(mudpopoverHelper.getPositionForFlippedPopver(classes, "top", anchor, self)).toMatchObject({ left: 100, top: 50, offsetX: 0, offsetY: -80 });
    });

    test("getEffectiveZIndex returns the highest z-index of positioned ancestors", () => {
        document.body.innerHTML = `
            <div style="position: relative; z-index: 30">
                <div style="position: static; z-index: 900">
                    <div style="position: absolute; z-index: 5"><span id="leaf"></span></div>
                </div>
            </div>`;

        // The middle element is static, so its z-index does not count.
        // happy-dom does not compute the default position, so the markup states it.
        expect(mudpopoverHelper.getEffectiveZIndex(document.getElementById("leaf"))).toBe(30);
        document.body.replaceChildren();
    });
});

describe("MudPopover lifecycle", () => {
    let popover: MudPopover;
    let frames: FrameRequestCallback[];
    let now: number;
    let placePopover: ReturnType<typeof spyOn<typeof mudpopoverHelper, "placePopover">>;

    // A provider with one popover whose anchor lives outside of it, as MudPopoverProvider renders them.
    function renderProvider(open = false, transition = "") {
        document.body.innerHTML = `
            <div class="mud-popover-provider">
                <div id="popovercontent-menu" class="mud-popover ${open ? "mud-popover-open" : ""}" style="${transition}">
                    <div class="mud-menu"><div id="popover-child"></div></div>
                </div>
                <div id="popovercontent-child" class="mud-popover"></div>
                <div class="mud-overlay"></div>
            </div>
            <div class="mud-menu"><div id="popover-menu"></div></div>`;
        return {
            content: document.getElementById("popovercontent-menu")!,
            childContent: document.getElementById("popovercontent-child")!,
        };
    }

    function classMutation(target: Element) {
        return { type: "attributes", attributeName: "class", target } as unknown as MutationRecord;
    }

    // Open popovers keep requesting frames until their tracking window ends, so each frame advances the fake clock.
    function runFrames() {
        while (frames.length > 0) {
            now += 16;
            frames.shift()!(now);
        }
    }

    beforeEach(() => {
        popover = new MudPopover();
        window.mudPopover = popover;
        frames = [];
        now = 0;
        spyOn(performance, "now").mockImplementation(() => now);
        spyOn(window, "requestAnimationFrame").mockImplementation(callback => frames.push(callback));
        spyOn(window, "cancelAnimationFrame").mockImplementation(() => { });
        placePopover = spyOn(mudpopoverHelper, "placePopover").mockImplementation(() => { });
        mudpopoverHelper.mainContainerClass = "mud-popover-provider";
    });

    afterEach(() => {
        popover.dispose();
        document.body.replaceChildren();
        mudpopoverHelper.flipMargin = 0;
        mudpopoverHelper.overflowPadding = 24;
        mock.restore();
        jest.useRealTimers();
    });

    test("connect tracks a closed popover without placing it", () => {
        renderProvider();

        popover.connect("menu");
        runFrames();

        expect(popover.getAllObservedContainers()).toEqual(["menu"]);
        expect(popover.map["menu"]?.isOpened).toBe(false);
        expect(placePopover).not.toHaveBeenCalled();
    });

    test("connecting an already open popover places it on the next frame", () => {
        renderProvider(true);

        popover.connect("menu");
        expect(placePopover).not.toHaveBeenCalled();
        runFrames();

        expect(placePopover.mock.calls[0]?.[0]).toBe(document.getElementById("popover-menu"));
    });

    test("connect ignores ids without rendered popover elements", () => {
        renderProvider();

        popover.connect("missing");

        expect(popover.getAllObservedContainers()).toEqual([]);
    });

    test("opening through a class change marks the popover open and places it", () => {
        const { content } = renderProvider();
        popover.connect("menu");

        content.classList.add("mud-popover-open");
        popover.callbackPopover(classMutation(content));
        runFrames();

        expect(popover.map["menu"]?.isOpened).toBe(true);
        expect(placePopover).toHaveBeenCalled();
    });

    test("closing without a transition clears the position and flip state right away", () => {
        const { content } = renderProvider(true);
        popover.connect("menu");
        content.style.left = "10px";
        content.style.top = "20px";
        content.setAttribute("data-mudpopover-flip", "top");

        content.classList.remove("mud-popover-open");
        popover.callbackPopover(classMutation(content));

        expect(popover.map["menu"]?.isOpened).toBe(false);
        expect([content.style.left, content.style.top]).toEqual(["", ""]);
        expect(content.hasAttribute("data-mudpopover-flip")).toBe(false);
    });

    test("closing with a transition keeps the position until the fade-out ends", () => {
        jest.useFakeTimers();
        const { content } = renderProvider(true, "transition-duration: 250ms");
        popover.connect("menu");
        content.style.left = "10px";

        content.classList.remove("mud-popover-open");
        popover.callbackPopover(classMutation(content));
        jest.advanceTimersByTime(249);
        expect(content.style.left).toBe("10px");

        jest.advanceTimersByTime(1);
        expect(content.style.left).toBe("");
    });

    test("reopening during the fade-out keeps the position", () => {
        jest.useFakeTimers();
        const { content } = renderProvider(true, "transition-duration: 250ms");
        popover.connect("menu");
        content.style.left = "10px";

        content.classList.remove("mud-popover-open");
        popover.callbackPopover(classMutation(content));
        content.classList.add("mud-popover-open");
        popover.callbackPopover(classMutation(content));
        jest.advanceTimersByTime(250);

        expect(content.style.left).toBe("10px");
    });

    test("updates requested within one frame are coalesced into one placement", () => {
        renderProvider(true);
        popover.connect("menu");
        runFrames();
        placePopover.mockClear();
        // Let the open-time tracking window expire, so only the explicit requests remain.
        popover.map["menu"]!.trackUntil = 0;

        popover.schedulePopoverUpdate("menu");
        popover.scheduleUpdateAll();
        popover.scheduleUpdateByClassSelector("mud-popover");

        expect(frames).toHaveLength(1);
        runFrames();
        expect(placePopover).toHaveBeenCalledTimes(1);
    });

    test("closed popovers are not repositioned", () => {
        renderProvider();
        popover.connect("menu");

        popover.schedulePopoverUpdate("menu");
        popover.scheduleUpdateAll();
        runFrames();

        expect(placePopover).not.toHaveBeenCalled();
    });

    test("repositioning a popover also repositions open popovers anchored inside it", () => {
        const { childContent } = renderProvider(true);
        childContent.classList.add("mud-popover-open");
        popover.connect("menu");
        popover.connect("child");
        runFrames();
        placePopover.mockClear();

        popover.repositionPopover("menu");

        expect(placePopover.mock.calls.map(call => (call[0] as HTMLElement).id)).toEqual(["popover-menu", "popover-child"]);
    });

    test("handleScroll repositions one popover by node, or fixed and always-flipping popovers on window scroll", () => {
        const { content } = renderProvider(true);
        popover.connect("menu");
        runFrames();
        const scheduleById = spyOn(popover, "schedulePopoverUpdate");
        const scheduleByClass = spyOn(popover, "scheduleUpdateByClassSelector");

        mudpopoverHelper.handleScroll(document.getElementById("popover-menu"));
        mudpopoverHelper.handleScroll(content);
        mudpopoverHelper.handleScroll();

        expect(scheduleById.mock.calls).toEqual([["menu"]]);
        expect(scheduleByClass.mock.calls.map(call => call[0])).toEqual(["mud-popover-fixed", "mud-popover-overflow-flip-always"]);
    });

    test("a data-ticks change repositions an open popover", () => {
        const { content } = renderProvider(true);
        popover.connect("menu");
        runFrames();
        placePopover.mockClear();
        popover.map["menu"]!.trackUntil = 0;

        content.setAttribute("data-ticks", "3");
        popover.callbackPopover({ type: "attributes", attributeName: "data-ticks", target: content } as unknown as MutationRecord);
        runFrames();

        expect(placePopover).toHaveBeenCalledTimes(1);
    });

    test("disconnect forgets the popover and its pending update", () => {
        renderProvider(true);
        popover.connect("menu");

        popover.disconnect("menu");
        popover.disconnect("menu");
        runFrames();

        expect(popover.getAllObservedContainers()).toEqual([]);
        expect(placePopover).not.toHaveBeenCalled();
    });

    test("initialize configures the helper and dispose removes the window listeners", () => {
        renderProvider();
        const addEventListener = spyOn(window, "addEventListener");
        const removeEventListener = spyOn(window, "removeEventListener");

        popover.initialize("mud-popover-provider", 8, 16);
        expect(mudpopoverHelper.flipMargin).toBe(8);
        expect(mudpopoverHelper.overflowPadding).toBe(16);
        expect(addEventListener.mock.calls.map(call => call[0])).toEqual(["resize", "scroll"]);

        popover.dispose();
        expect(removeEventListener.mock.calls.map(call => call[0])).toEqual(["resize", "scroll"]);
    });

    test("initialize reports a missing provider", () => {
        const error = spyOn(console, "error").mockImplementation(() => { });

        popover.initialize("mud-popover-provider", 0, 24);

        expect(error).toHaveBeenCalledWith("No Popover Container found with class mud-popover-provider");
    });

    test("connect positions open popovers when their provider renders after initialization", () => {
        spyOn(console, "error").mockImplementation(() => { });
        const observe = spyOn(MutationObserver.prototype, "observe");
        popover.initialize("mud-popover-provider", 8, 16, "late-scope");

        document.body.innerHTML = `
            <div class="mud-popover-provider" data-mud-popover-provider-id="late-scope">
                <div id="popovercontent-menu" class="mud-popover mud-popover-open"></div>
            </div>
            <div class="mud-menu"><div id="popover-menu"></div></div>`;
        const content = document.getElementById("popovercontent-menu")!;

        popover.connect("menu", "late-scope");
        runFrames();

        expect(observe.mock.calls.some(([target]) => target === content.parentElement)).toBe(true);
        expect(placePopover.mock.calls[0]?.[0]).toBe(document.getElementById("popover-menu"));
    });

    test("countProviders counts the provider containers", () => {
        renderProvider();
        expect(mudpopoverHelper.countProviders()).toBe(1);

        document.body.insertAdjacentHTML("beforeend", `<div class="mud-popover-provider"></div>`);
        expect(mudpopoverHelper.countProviders()).toBe(2);
    });

    test("countProviders falls back to unscoped containers for a decorated service", () => {
        document.body.innerHTML = `
            <div class="mud-popover-provider"></div>
            <div class="mud-popover-provider"></div>
            <div class="mud-popover-provider" data-mud-popover-provider-id="server"></div>`;

        expect(mudpopoverHelper.countProviders("decorated-scope", "mud-popover-provider")).toBe(2);
        expect(mudpopoverHelper.countProviders("server", "mud-popover-provider")).toBe(1);
        expect(mudpopoverHelper.countProviders("decorated-scope", "other-class")).toBe(0);
    });

    test("separate render scopes coexist and dispose independently", () => {
        document.body.innerHTML = `
            <div class="mud-popover-provider" data-mud-popover-provider-id="server">
                <div id="popovercontent-server-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-server-menu"></div></div>
            <div class="mud-popover-provider" data-mud-popover-provider-id="wasm">
                <div id="popovercontent-wasm-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-wasm-menu"></div></div>`;

        popover.initialize("mud-popover-provider", 0, 24, "server");
        popover.initialize("mud-popover-provider", 0, 24, "wasm");
        popover.connect("server-menu", "server");
        popover.connect("wasm-menu", "wasm");

        expect(mudpopoverHelper.countProviders("server")).toBe(1);
        expect(mudpopoverHelper.countProviders("wasm")).toBe(1);
        expect(popover.getAllObservedContainers().sort()).toEqual(["server-menu", "wasm-menu"]);

        popover.dispose("server");

        expect(popover.getAllObservedContainers()).toEqual(["wasm-menu"]);
        expect(popover.map["wasm-menu"]).toBeDefined();
    });

    test("scoped id with an attribute-less provider falls back to the container class", () => {
        document.body.innerHTML = `
            <div id="decorated-provider" class="mud-popover-provider">
                <div id="popovercontent-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-menu"></div></div>`;

        popover.initialize("mud-popover-provider", 0, 24, "decorated-scope");
        popover.connect("menu", "decorated-scope");

        expect(popover.getAllObservedContainers()).toEqual(["menu"]);
        expect(popover.map["menu"]?.popoverContentNode?.parentElement?.id).toBe("decorated-provider");
    });

    test("a popover can reopen after its provider is removed and re-added", () => {
        document.body.innerHTML = `
            <div id="server-provider" class="mud-popover-provider" data-mud-popover-provider-id="server">
                <div id="popovercontent-server-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-server-menu"></div></div>`;

        popover.initialize("mud-popover-provider", 0, 24, "server");
        popover.connect("server-menu", "server");
        document.getElementById("server-provider")!.remove();

        document.body.insertAdjacentHTML("beforeend", `
            <div class="mud-popover-provider" data-mud-popover-provider-id="wasm">
                <div id="popovercontent-wasm-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-wasm-menu"></div></div>`);

        popover.initialize("mud-popover-provider", 0, 24, "wasm");
        popover.connect("wasm-menu", "wasm");

        expect(popover.getAllObservedContainers().sort()).toEqual(["server-menu", "wasm-menu"]);
        expect(popover.map["server-menu"]?.popoverContentNode).toBeNull();

        document.body.insertAdjacentHTML("beforeend", `
            <div class="mud-popover-provider" data-mud-popover-provider-id="server">
                <div id="popovercontent-server-menu" class="mud-popover"></div>
                <div id="popovercontent-new-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-new-menu"></div></div>`);
        popover.connect("new-menu", "server");

        const content = document.getElementById("popovercontent-server-menu")!;
        content.classList.add("mud-popover-open");
        popover.callbackPopover(classMutation(content));
        runFrames();

        expect(popover.map["server-menu"]?.popoverContentNode).toBe(content);
        expect(placePopover.mock.calls[0]?.[0]).toBe(document.getElementById("popover-server-menu"));
    });

    test("another scope's connect rebinds a replaced provider without dropping the scope", () => {
        document.body.innerHTML = `
            <div id="old-server" class="mud-popover-provider" data-mud-popover-provider-id="server"></div>
            <div class="mud-popover-provider" data-mud-popover-provider-id="wasm">
                <div id="popovercontent-wasm-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-wasm-menu"></div></div>`;
        const observe = spyOn(MutationObserver.prototype, "observe");

        popover.initialize("mud-popover-provider", 0, 24, "server");
        popover.initialize("mud-popover-provider", 0, 24, "wasm");
        document.getElementById("old-server")!.remove();
        document.body.insertAdjacentHTML("afterbegin", `
            <div id="new-server" class="mud-popover-provider" data-mud-popover-provider-id="server"></div>`);

        popover.connect("wasm-menu", "wasm");

        const newServer = document.getElementById("new-server")!;
        expect(observe.mock.calls.some(call => call[0] === newServer)).toBe(true);
        expect(popover.getAllObservedContainers()).toEqual(["wasm-menu"]);
    });

    test("connect rebinds a render scope whose provider element was replaced", () => {
        document.body.innerHTML = `
            <div id="old-provider" class="mud-popover-provider" data-mud-popover-provider-id="scope">
                <div id="popovercontent-menu" class="mud-popover"></div>
            </div>
            <div class="mud-menu"><div id="popover-menu"></div></div>`;
        const observe = spyOn(MutationObserver.prototype, "observe");

        popover.initialize("mud-popover-provider", 0, 24, "scope");
        popover.connect("menu", "scope");
        document.getElementById("old-provider")!.remove();
        document.body.insertAdjacentHTML("afterbegin", `
            <div id="new-provider" class="mud-popover-provider" data-mud-popover-provider-id="scope">
                <div id="popovercontent-menu" class="mud-popover"></div>
            </div>`);

        popover.connect("menu", "scope");

        const newProvider = document.getElementById("new-provider")!;
        expect(observe.mock.calls[observe.mock.calls.length - 1]?.[0]).toBe(newProvider);
        expect(popover.map["menu"]?.popoverContentNode?.parentElement).toBe(newProvider);
    });

    test("the overlay follows the z-index of the most recently opened popover", () => {
        const { content, childContent } = renderProvider(true);
        childContent.classList.add("mud-popover-open");
        content.setAttribute("data-ticks", "1");
        content.style.zIndex = "1300";
        childContent.setAttribute("data-ticks", "2");
        childContent.style.zIndex = "1400";

        mudpopoverHelper.popoverOverlayUpdates();

        expect(document.querySelector<HTMLElement>(".mud-overlay")!.style.zIndex).toBe("1400");
    });

    test("a nested popover is stacked one above its parent popover", () => {
        const { content, childContent } = renderProvider(true);
        content.style.zIndex = "1300";

        mudpopoverHelper.updatePopoverZIndex(childContent, document.getElementById("popover-child")!.parentElement!);

        expect(childContent.style.zIndex).toBe("1301");
    });

    test("parseTime and getTransitionTimes read CSS timings in milliseconds", () => {
        expect([popover.parseTime("250ms"), popover.parseTime(" 0.3s"), popover.parseTime("auto"), popover.parseTime(undefined)]).toEqual([250, 300, 0, 0]);

        document.body.innerHTML = `<div style="transition-duration: 0.2s; transition-delay: 50ms"><div id="popover-timed"></div></div>`;
        expect(popover.getTransitionTimes("timed")).toBe(250);
        expect(popover.getTrackingDuration("timed")).toBe(282);
        expect(popover.getTrackingDuration("missing")).toBe(120);
    });
});

describe("popover body zoom", () => {
    afterEach(() => {
        document.body.style.zoom = "";
        Object.defineProperty(window, "scrollX", { configurable: true, value: 0 });
        Object.defineProperty(window, "scrollY", { configurable: true, value: 0 });
        document.body.innerHTML = "";
    });

    test.each([
        ["normal", 1],
        ["1.25", 1.25],
        ["80%", 0.8],
    ])("converts body zoom %s to a scale factor", (zoom, expected) => {
        document.body.style.zoom = zoom;
        expect(mudpopoverHelper.getBodyZoom()).toBe(expected);
    });

    test.each([
        ["0.6", "666.666667px", "2000px"],
        ["1.5", "266.666667px", "800px"],
    ])("converts viewport position and scroll into body CSS pixels at zoom %s", (zoom, expectedLeft, expectedTop) => {
        document.body.style.zoom = zoom;
        Object.defineProperty(window, "scrollX", { configurable: true, value: 300 });
        Object.defineProperty(window, "scrollY", { configurable: true, value: 1000 });
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-top-left", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const content = document.getElementById("popovercontent-test") as HTMLElement;

        mudpopoverHelper.placePopover(popoverNode);

        expect(content.style.left).toBe(expectedLeft);
        expect(content.style.top).toBe(expectedTop);
    });

    test("converts relative and adaptive widths into body CSS pixels", () => {
        document.body.style.zoom = "0.5";
        const relative = renderPopover("mud-popover-top-left mud-popover-anchor-top-left mud-popover-relative-width", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const relativeContent = document.getElementById("popovercontent-test") as HTMLElement;
        mudpopoverHelper.placePopover(relative);
        expect(relativeContent.style.maxWidth).toBe("600px");

        const adaptive = renderPopover("mud-popover-top-left mud-popover-anchor-top-left mud-popover-adaptive-width", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const adaptiveContent = document.getElementById("popovercontent-test") as HTMLElement;
        mudpopoverHelper.placePopover(adaptive);
        expect(adaptiveContent.style.minWidth).toBe("600px");
    });

    test("converts clamped max-height into body CSS pixels", () => {
        document.body.style.zoom = "1.5";
        Object.defineProperty(window, "scrollX", { configurable: true, value: 0 });
        Object.defineProperty(window, "scrollY", { configurable: true, value: 0 });
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-top-left mud-popover-overflow-flip-always", { x: 100, y: 200, width: 300, height: 40 }, 400);
        const content = document.getElementById("popovercontent-test") as HTMLElement;

        mudpopoverHelper.placePopover(popoverNode);

        expect(content.style.maxHeight).toBe("362.6666666666667px");
    });

    test("keeps position-override coordinates in viewport space", () => {
        document.body.style.zoom = "0.6";
        Object.defineProperty(window, "scrollX", { configurable: true, value: 0 });
        Object.defineProperty(window, "scrollY", { configurable: true, value: 0 });
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-top-left mud-popover-position-override", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const content = document.getElementById("popovercontent-test") as HTMLElement;
        content.classList.remove("mud-popover-overflow-flip-onopen");
        content.setAttribute("data-pc-x", "1000");
        content.setAttribute("data-pc-y", "500");

        mudpopoverHelper.placePopover(popoverNode);

        expect(content.style.left).toBe("1666.666667px");
        expect(content.style.top).toBe("833.333333px");
    });
});

// #13588
describe("popover containing block", () => {
    afterEach(() => {
        Object.defineProperty(window, "scrollX", { configurable: true, value: 0 });
        Object.defineProperty(window, "scrollY", { configurable: true, value: 0 });
        document.body.innerHTML = "";
    });

    // Reports `block` as the content's offsetParent, with the geometry a positioned ancestor offset from the viewport origin would have.
    function useContainingBlock(content: HTMLElement, block: HTMLElement, rect: Rect, border = { left: 0, top: 0 }, scroll = { left: 0, top: 0 }) {
        Object.defineProperty(content, "offsetParent", { configurable: true, get: () => block });
        block.getBoundingClientRect = () => new DOMRect(rect.x, rect.y, rect.width, rect.height);
        Object.defineProperty(block, "clientLeft", { configurable: true, value: border.left });
        Object.defineProperty(block, "clientTop", { configurable: true, value: border.top });
        Object.defineProperty(block, "scrollLeft", { configurable: true, value: scroll.left });
        Object.defineProperty(block, "scrollTop", { configurable: true, value: scroll.top });
    }

    test.each([
        ["without page scroll", 0, 0],
        ["with page scroll", 300, 1000],
    ])("positions against a relative ancestor of the provider %s", (_, scrollX, scrollY) => {
        Object.defineProperty(window, "scrollX", { configurable: true, value: scrollX });
        Object.defineProperty(window, "scrollY", { configurable: true, value: scrollY });
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-top-left", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const content = document.getElementById("popovercontent-test") as HTMLElement;
        const outlet = document.createElement("div");
        useContainingBlock(content, outlet, { x: 32, y: 24, width: 1000, height: 600 });

        mudpopoverHelper.placePopover(popoverNode);

        expect(content.style.left).toBe("68px");
        expect(content.style.top).toBe("176px");
    });

    test("accounts for the border and internal scroll of the containing block", () => {
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-top-left", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const content = document.getElementById("popovercontent-test") as HTMLElement;
        const outlet = document.createElement("div");
        useContainingBlock(content, outlet, { x: 32, y: 24, width: 1000, height: 600 }, { left: 2, top: 3 }, { left: 10, top: 50 });

        mudpopoverHelper.placePopover(popoverNode);

        expect(content.style.left).toBe("76px");
        expect(content.style.top).toBe("223px");
    });

    test("keeps viewport coordinates plus page scroll when the offsetParent is the static body fallback", () => {
        Object.defineProperty(window, "scrollX", { configurable: true, value: 300 });
        Object.defineProperty(window, "scrollY", { configurable: true, value: 1000 });
        const popoverNode = renderPopover("mud-popover-top-left mud-popover-anchor-top-left", { x: 100, y: 200, width: 300, height: 40 }, 100);
        const content = document.getElementById("popovercontent-test") as HTMLElement;
        useContainingBlock(content, document.body, { x: -300, y: -1000, width: 1000, height: 3000 });

        mudpopoverHelper.placePopover(popoverNode);

        expect(content.style.left).toBe("400px");
        expect(content.style.top).toBe("1200px");
    });
});
