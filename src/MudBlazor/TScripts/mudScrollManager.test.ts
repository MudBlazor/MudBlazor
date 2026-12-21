import { afterEach, beforeEach, expect, mock, spyOn, test } from "bun:test";
import MudScrollManager from "./mudScrollManager";

let scrollManager: MudScrollManager;
let frames: FrameRequestCallback[];
const stubbedLayout: [HTMLElement, string][] = [];

// Frames run only when a test asks for them, so the two-step virtualized scroll can be observed in between.
function runNextFrame() {
    const frame = frames.shift();
    if (!frame) throw new Error("No animation frame was requested.");
    frame(0);
}

function stubLayout(element: HTMLElement, layout: Partial<Record<"offsetTop" | "offsetWidth" | "scrollHeight" | "clientHeight" | "scrollWidth" | "clientWidth", number>>) {
    for (const [name, value] of Object.entries(layout)) {
        Object.defineProperty(element, name, { configurable: true, get: () => value });
        stubbedLayout.push([element, name]);
    }
}

beforeEach(() => {
    scrollManager = new MudScrollManager();
    frames = [];
    spyOn(window, "requestAnimationFrame").mockImplementation(callback => frames.push(callback));
});

afterEach(() => {
    document.body.replaceChildren();
    document.body.className = "";
    document.body.removeAttribute("id");
    document.body.removeAttribute("style");
    document.documentElement.removeAttribute("style");
    // Removing the own property restores the inherited getter, which matters for the shared body element.
    for (const [element, name] of stubbedLayout.splice(0)) Reflect.deleteProperty(element, name);
    mock.restore();
});

test("scrollToYear positions the list three years above the selected year", () => {
    document.body.innerHTML = `<div id="years"><div id="year-2026"></div></div>`;
    const years = document.getElementById("years")!;
    stubLayout(years, { offsetTop: 100 });
    stubLayout(document.getElementById("year-2026")!, { offsetTop: 700, scrollHeight: 40 });

    scrollManager.scrollToYear("year-2026");
    scrollManager.scrollToYear("missing");

    expect(years.scrollTop).toBe(480);
});

test("scrollToListItem aligns the item with the top of its list", () => {
    document.body.innerHTML = `<ul id="list"><li id="item"></li></ul>`;
    stubLayout(document.getElementById("item")!, { offsetTop: 240 });

    scrollManager.scrollToListItem("item");
    scrollManager.scrollToListItem("missing");

    expect(document.getElementById("list")!.scrollTop).toBe(240);
});

test("resetScrollTop scrolls an element to its top and keeps its horizontal position", () => {
    document.body.innerHTML = `<div id="grid"></div>`;
    const grid = document.getElementById("grid")!;
    grid.scrollTop = 120;
    grid.scrollLeft = 80;

    scrollManager.resetScrollTop(grid);
    scrollManager.resetScrollTop(null);

    expect(grid.scrollTop).toBe(0);
    expect(grid.scrollLeft).toBe(80);
});

test("scrollTo scrolls the matching element, or the document element as a fallback", () => {
    document.body.innerHTML = `<div id="panel"></div>`;
    const panel = document.getElementById("panel")!;
    panel.scrollTo = mock(() => { });
    const rootScrollTo = mock(() => { });
    document.documentElement.scrollTo = rootScrollTo;

    scrollManager.scrollTo("#panel", 10, 20, "smooth");
    scrollManager.scrollTo("#missing", 0, 5, "auto");

    expect(panel.scrollTo).toHaveBeenCalledWith({ left: 10, top: 20, behavior: "smooth" });
    expect(rootScrollTo).toHaveBeenCalledWith({ left: 0, top: 5, behavior: "auto" });
});

test("scrollIntoView centers the matching element", () => {
    document.body.innerHTML = `<div id="target"></div>`;
    const target = document.getElementById("target")!;
    target.scrollIntoView = mock(() => { });

    scrollManager.scrollIntoView("#target", "smooth");

    expect(target.scrollIntoView).toHaveBeenCalledWith({ behavior: "smooth", block: "center", inline: "start" });
});

test("scrollToBottom scrolls the matching element, or the window as a fallback", () => {
    document.body.innerHTML = `<div id="log"></div>`;
    const log = document.getElementById("log")!;
    stubLayout(log, { scrollHeight: 900 });
    log.scrollTo = mock(() => { });
    stubLayout(document.body, { scrollHeight: 3000 });
    const windowScrollTo = spyOn(window, "scrollTo").mockImplementation(() => { });

    scrollManager.scrollToBottom("#log", "smooth");
    scrollManager.scrollToBottom("#missing", "auto");

    expect(log.scrollTo).toHaveBeenCalledWith({ top: 900, behavior: "smooth" });
    expect(windowScrollTo).toHaveBeenCalledWith({ top: 3000, behavior: "auto" });
});

test("nested scroll locks keep the class and measured scrollbar width until the last unlock", () => {
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 15 });

    scrollManager.lockScroll("body", "scroll-locked");
    scrollManager.lockScroll("body", "scroll-locked");
    scrollManager.unlockScroll("body", "scroll-locked");
    expect(document.body.classList.contains("scroll-locked")).toBe(true);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("15px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-right")).toBe("15px");
    expect(document.body.style.paddingRight).toBe("15px");

    scrollManager.unlockScroll("body", "scroll-locked");
    expect(document.body.classList.contains("scroll-locked")).toBe(false);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-right")).toBe("");
    expect(document.body.style.paddingRight).toBe("");
});

test("lockScroll uses the no-padding class when the page has no scroll bar", () => {
    stubLayout(document.documentElement, { clientWidth: window.innerWidth });

    scrollManager.lockScroll("#missing", "scroll-locked");

    expect([...document.body.classList]).toEqual(["scroll-locked-no-padding"]);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
});

test.each(["auto", "scroll"])("locking body leaves the viewport alone when html has overflow-y: %s", overflowY => {
    document.documentElement.style.overflowY = overflowY;
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 10 });

    scrollManager.lockScroll("body", "scroll-locked");

    expect([...document.body.classList]).toEqual(["scroll-locked-no-padding"]);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
});

test("an independently scrolling body compensates its own scrollbar without moving fixed elements", () => {
    document.documentElement.style.overflowY = "hidden";
    document.body.style.overflowY = "auto";
    stubLayout(document.documentElement, { clientWidth: window.innerWidth });
    stubLayout(document.body, { offsetWidth: 800, clientWidth: 785 });

    scrollManager.lockScroll("body", "scroll-locked");

    expect([...document.body.classList]).toEqual(["scroll-locked"]);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
    expect(document.body.style.paddingRight).toBe("");
});

test("a custom lock class owns its layout compensation", () => {
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 10 });

    scrollManager.lockScroll("body", "app-lock");

    expect([...document.body.classList]).toEqual(["app-lock"]);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");

    scrollManager.unlockScroll("body", "app-lock");
    expect(document.body.classList.contains("app-lock")).toBe(false);
});

test("a viewport lock preserves and restores existing inline body padding", () => {
    document.body.style.paddingRight = "24px";
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 10 });

    scrollManager.lockScroll("body", "scroll-locked");
    expect(document.body.style.paddingRight).toBe("34px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("10px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-right")).toBe("10px");

    scrollManager.unlockScroll("body", "scroll-locked");
    expect(document.body.style.paddingRight).toBe("24px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-right")).toBe("");
});

test("a left-side viewport scrollbar compensates left padding and exposes the left width variable", () => {
    document.body.style.paddingLeft = "12px";
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 15 });
    spyOn(document.documentElement, "getBoundingClientRect").mockReturnValue({ left: 15 } as DOMRect);

    scrollManager.lockScroll("body", "scroll-locked");
    expect(document.body.style.paddingLeft).toBe("27px");
    expect(document.body.style.paddingRight).toBe("");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("15px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-left")).toBe("15px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-right")).toBe("");

    scrollManager.unlockScroll("body", "scroll-locked");
    expect(document.body.style.paddingLeft).toBe("12px");
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width-left")).toBe("");
});

test("viewport lock preserves custom fixed appbar padding and marks non-fixed appbars unfixed", () => {
    document.body.innerHTML = `<header class="mud-appbar-fixed-top" style="position:fixed;padding-right:32px"></header>
        <footer class="mud-appbar-fixed-bottom" style="position:sticky"></footer>`;
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 10 });
    const [fixed, sticky] = document.querySelectorAll<HTMLElement>(".mud-appbar-fixed-top, .mud-appbar-fixed-bottom");
    Object.defineProperty(fixed!, "offsetWidth", {
        get: () => window.innerWidth - (document.body.classList.contains("scroll-locked") ? 0 : 10),
    });

    scrollManager.lockScroll("body", "scroll-locked");
    scrollManager.lockScroll("body", "scroll-locked");
    scrollManager.unlockScroll("body", "scroll-locked");

    expect(fixed!.style.paddingRight).toBe("42px");
    expect(fixed!.classList.contains("mud-scroll-lock-unfixed")).toBe(false);
    expect(sticky!.classList.contains("mud-scroll-lock-unfixed")).toBe(true);
    expect(sticky!.style.paddingRight).toBe("");

    scrollManager.unlockScroll("body", "scroll-locked");
    expect(fixed!.style.paddingRight).toBe("32px");
    expect(sticky!.classList.contains("mud-scroll-lock-unfixed")).toBe(false);
});

test("a fixed-width appbar that does not grow or shift is marked unfixed and not padded", () => {
    document.body.innerHTML = `<header class="mud-appbar-fixed-top" style="position:fixed"></header>`;
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 10 });
    const appbar = document.querySelector<HTMLElement>(".mud-appbar-fixed-top")!;
    stubLayout(appbar, { offsetWidth: 400 });

    scrollManager.lockScroll("body", "scroll-locked");

    expect(appbar.classList.contains("mud-scroll-lock-unfixed")).toBe(true);
    expect(appbar.style.paddingRight).toBe("");

    scrollManager.unlockScroll("body", "scroll-locked");
    expect(appbar.classList.contains("mud-scroll-lock-unfixed")).toBe(false);
});

test("interleaved locks on different elements track and release each element independently", () => {
    document.body.innerHTML = `<div id="panel"></div>`;
    const panel = document.getElementById("panel")!;
    stubLayout(panel, { offsetWidth: 320, clientWidth: 305 });
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 15 });

    scrollManager.lockScroll("#panel", "scroll-locked");
    scrollManager.lockScroll("body", "scroll-locked");

    expect(panel.classList.contains("scroll-locked")).toBe(true);
    expect(document.body.classList.contains("scroll-locked")).toBe(true);
    expect(scrollManager._lockCount).toBe(2);

    scrollManager.unlockScroll("#panel", "scroll-locked");
    expect(panel.classList.contains("scroll-locked")).toBe(false);
    expect(document.body.classList.contains("scroll-locked")).toBe(true);
    expect(scrollManager._lockCount).toBe(1);

    scrollManager.unlockScroll("body", "scroll-locked");
    expect(document.body.classList.contains("scroll-locked")).toBe(false);
    expect(document.body.style.paddingRight).toBe("");
    expect(scrollManager._lockCount).toBe(0);
});

test.each([2, 1.8])("a %s px border alone does not reserve a container gutter", border => {
    document.body.innerHTML = `<div id="panel" style="border: ${border}px solid"></div>`;
    const panel = document.getElementById("panel")!;
    stubLayout(panel, { offsetWidth: 320, clientWidth: 316 });

    scrollManager.lockScroll("#panel", "scroll-locked");

    expect([...panel.classList]).toEqual(["scroll-locked-no-padding"]);
});

test("a local lock preserves the panel padding and does not move viewport controls", () => {
    document.body.innerHTML = `<div id="panel" style="padding-right: 32px; border-left: 2px solid; border-right: 3px solid;"></div>`;
    const panel = document.getElementById("panel")!;
    stubLayout(panel, { offsetWidth: 320, clientWidth: 303 });

    scrollManager.lockScroll("#panel", "scroll-locked");

    expect(panel.classList.contains("scroll-locked")).toBe(true);
    expect(panel.style.paddingRight).toBe("32px");
    expect(panel.style.getPropertyValue("--mud-scrollbar-width")).toBe("");

    scrollManager.unlockScroll("#panel", "scroll-locked");

    expect(panel.classList.contains("scroll-locked")).toBe(false);
    expect(panel.style.paddingRight).toBe("32px");
    expect(panel.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
});

test("lockScroll skips compensation when a container reserves a stable scrollbar gutter", () => {
    document.body.innerHTML = `<div id="panel" style="scrollbar-gutter: stable;"></div>`;
    const panel = document.getElementById("panel")!;
    stubLayout(panel, { offsetWidth: 320, clientWidth: 305 });
    const getComputedStyle = spyOn(window, "getComputedStyle").mockReturnValue({
        scrollbarGutter: "stable",
        borderLeftWidth: "0px",
        borderRightWidth: "0px",
    } as CSSStyleDeclaration);

    scrollManager.lockScroll("#panel", "scroll-locked");

    expect(getComputedStyle).toHaveBeenCalledWith(panel);
    expect([...panel.classList]).toEqual(["scroll-locked-no-padding"]);
    expect(panel.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
});

test("lockScroll skips compensation when the root element reserves a stable scrollbar gutter", () => {
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 15 });
    spyOn(window, "getComputedStyle").mockReturnValue({
        scrollbarGutter: "stable both-edges",
    } as CSSStyleDeclaration);

    scrollManager.lockScroll("body", "scroll-locked");

    expect([...document.body.classList]).toEqual(["scroll-locked-no-padding"]);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("");
});

test("extra unlocks do not let the lock count go negative", () => {
    stubLayout(document.documentElement, { clientWidth: window.innerWidth - 10 });

    scrollManager.unlockScroll("body", "scroll-locked");
    scrollManager.lockScroll("body", "scroll-locked");

    expect(document.body.classList.contains("scroll-locked")).toBe(true);
    expect(document.body.style.getPropertyValue("--mud-scrollbar-width")).toBe("10px");
});

test("scrollToVirtualizedItem jumps to the estimated offset, then refines on the rendered item", () => {
    document.body.innerHTML = `<div id="grid"><div id="row-50"></div></div>`;
    const grid = document.getElementById("grid")!;
    stubLayout(grid, { scrollHeight: 5000, clientHeight: 400 });
    const row = document.getElementById("row-50")!;
    row.scrollIntoView = mock(() => { });

    scrollManager.scrollToVirtualizedItem("grid", 50, 32, "row-50", "smooth");
    runNextFrame();
    expect(grid.scrollTop).toBe(1600);
    expect(row.scrollIntoView).not.toHaveBeenCalled();

    runNextFrame();
    expect(row.scrollIntoView).toHaveBeenCalledWith({ behavior: "smooth", block: "nearest", inline: "nearest" });
});

test("scrollToVirtualizedItem scrolls the window for a non-scrollable body", () => {
    document.body.innerHTML = `<div id="row-3"></div>`;
    const windowScrollTo = spyOn(window, "scrollTo").mockImplementation(() => { });
    const row = document.getElementById("row-3")!;
    row.scrollIntoView = mock(() => { });
    document.body.id = "page";

    scrollManager.scrollToVirtualizedItem("page", 3, 50, "row-3", "instant");
    runNextFrame();
    runNextFrame();

    expect(windowScrollTo).toHaveBeenCalledWith(0, 150);
    expect(row.scrollIntoView).toHaveBeenCalledWith({ behavior: "auto", block: "nearest", inline: "nearest" });
});

test("scrollToVirtualizedItem warns about an unknown container", () => {
    const warn = spyOn(console, "warn").mockImplementation(() => { });

    scrollManager.scrollToVirtualizedItem("missing", 1, 10, "row", "auto");

    expect(warn).toHaveBeenCalledTimes(1);
    expect(frames).toHaveLength(0);
});
