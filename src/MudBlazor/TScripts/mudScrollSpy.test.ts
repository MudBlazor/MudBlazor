import { afterEach, expect, mock, spyOn, test } from "bun:test";
import type { DotNet } from "@microsoft/dotnet-js-interop";
import MudScrollSpy from "./mudScrollSpy";

const { happyDOM } = window as unknown as { happyDOM: { setURL(url: string): void } };
const originalUrl = window.location.href;

const spies: MudScrollSpy[] = [];

// happy-dom does no layout, so the container and section geometry is stubbed.
// The container spans 0-400, so the center line is at 200.
function renderPage(sectionTops: Record<string, number>) {
    document.body.innerHTML = `<div id="content"></div>`;
    const container = document.getElementById("content")!;
    container.getBoundingClientRect = () => new DOMRect(0, 0, 800, 400);
    Object.defineProperty(container, "clientHeight", { get: () => 400 });

    const sections = new Map<string, HTMLElement>();
    for (const id of Object.keys(sectionTops)) {
        const section = document.createElement("section");
        section.id = id;
        section.className = "docs-section";
        section.getBoundingClientRect = () => new DOMRect(0, sectionTops[id], 800, 100);
        container.append(section);
        sections.set(id, section);
    }
    return sections;
}

function spy(sectionTops: Record<string, number>) {
    const sections = renderPage(sectionTops);
    const invokeMethodAsync = mock(async (_method: string, _id: string) => { });
    spyOn(history, "replaceState");
    const scrollSpy = new MudScrollSpy();
    spies.push(scrollSpy);
    scrollSpy.spying({ invokeMethodAsync } as unknown as DotNet.DotNetObject, "#content", "docs-section");
    return { scrollSpy, sections, invokeMethodAsync };
}

// happy-dom does not reflect replaceState in location on its default page, so the hash is read from the recorded calls.
function replacedHashes() {
    return (history.replaceState as unknown as ReturnType<typeof mock>).mock.calls.map(call => String(call[2]).split("#")[1]);
}

function scroll() {
    document.dispatchEvent(new Event("scroll"));
}

// Blazor's router keeps its position and the app's own state in history.state.
const routerState = { userState: "from-search", _index: 3 };

function openArticle() {
    happyDOM.setURL("http://localhost/app/article?id=42#intro");
    history.replaceState(routerState, "", window.location.href);
}

afterEach(() => {
    for (const scrollSpy of spies.splice(0)) scrollSpy.unspy();
    document.body.replaceChildren();
    mock.restore();
    happyDOM.setURL(originalUrl);
});

test("activates the section closest to the center among those above it", () => {
    const { invokeMethodAsync } = spy({ intro: -100, usage: 150, api: 300 });

    scroll();

    expect(invokeMethodAsync.mock.calls).toEqual([["SectionChangeOccured", "usage"]]);
    expect(replacedHashes()).toEqual(["usage"]);
});

test("falls back to the section closest to the center when none is above it", () => {
    const { invokeMethodAsync } = spy({ usage: 260, api: 500 });

    scroll();

    expect(invokeMethodAsync.mock.calls).toEqual([["SectionChangeOccured", "usage"]]);
});

test("notifies .NET only when the active section changes", () => {
    const tops = { intro: 50, usage: 300 };
    const { invokeMethodAsync } = spy(tops);

    scroll();
    scroll();
    tops.usage = 120;
    window.dispatchEvent(new Event("resize"));

    expect(invokeMethodAsync.mock.calls).toEqual([
        ["SectionChangeOccured", "intro"],
        ["SectionChangeOccured", "usage"],
    ]);
});

test("ignores scrolling when the container or sections are missing", () => {
    const { invokeMethodAsync } = spy({});

    scroll();
    document.body.replaceChildren();
    scroll();

    expect(invokeMethodAsync).not.toHaveBeenCalled();
});

test("activateSection updates the hash and suppresses the matching scroll notification", () => {
    const { scrollSpy, invokeMethodAsync } = spy({ intro: -100, usage: 150 });

    scrollSpy.activateSection("usage");
    scroll();
    scrollSpy.activateSection("missing");

    expect(replacedHashes()).toEqual(["usage"]);
    expect(invokeMethodAsync).not.toHaveBeenCalled();
});

test("scrolling to another section keeps the query string and the router's history state", () => {
    openArticle();
    spy({ intro: -100, usage: 150 });

    scroll();

    expect(window.location.href).toBe("http://localhost/app/article?id=42#usage");
    expect(history.state).toEqual(routerState);
});

test("activateSection keeps the query string and the router's history state", () => {
    openArticle();
    const { scrollSpy } = spy({ intro: -100, usage: 150 });

    scrollSpy.activateSection("usage");

    expect(window.location.href).toBe("http://localhost/app/article?id=42#usage");
    expect(history.state).toEqual(routerState);
});

test("scrollToSection scrolls a section into view, or the page to the top without one", () => {
    const { scrollSpy, sections } = spy({ intro: 0 });
    const scrollIntoView = mock(() => { });
    sections.get("intro")!.scrollIntoView = scrollIntoView;
    const scrollTo = spyOn(window, "scrollTo").mockImplementation(() => { });

    scrollSpy.scrollToSection("intro");
    scrollSpy.scrollToSection("");

    expect(scrollIntoView).toHaveBeenCalledWith({ behavior: "smooth", block: "center", inline: "start" });
    expect(scrollTo).toHaveBeenCalledWith({ top: 0, behavior: "smooth" });
});

test("unspy stops tracking", () => {
    const { scrollSpy, invokeMethodAsync } = spy({ intro: 0 });

    scrollSpy.unspy();
    scroll();
    window.dispatchEvent(new Event("resize"));

    expect(invokeMethodAsync).not.toHaveBeenCalled();
});

test("spying again without listenerId removes the previous listener", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const firstInvoke = mock(async (_method: string, _id: string) => { });
    const secondInvoke = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();
    spies.push(scrollSpy);

    scrollSpy.spying({ invokeMethodAsync: firstInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section");
    scrollSpy.spying({ invokeMethodAsync: secondInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section");
    scroll();
    window.dispatchEvent(new Event("resize"));

    expect(firstInvoke).not.toHaveBeenCalled();
    expect(secondInvoke.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
});

test("unspy with listenerId removes only that listener and keeps newer page listeners active", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const pageAInvoke = mock(async (_method: string, _id: string) => { });
    const pageBInvoke = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: pageAInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");
        // Page B starts spying before Page A disposes during navigation.
        scrollSpy.spying({ invokeMethodAsync: pageBInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-b");
        scrollSpy.unspy("page-a");
        scroll();
        window.dispatchEvent(new Event("resize"));

        expect(pageAInvoke).not.toHaveBeenCalled();
        expect(pageBInvoke.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
    }
    finally {
        scrollSpy.unspy("page-a");
        scrollSpy.unspy("page-b");
    }
});

test("scroll during page transition overlap still notifies the newer page listener", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const pageAInvoke = mock(async (_method: string, _id: string) => { });
    const pageBInvoke = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: pageAInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");
        scrollSpy.spying({ invokeMethodAsync: pageBInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-b");
        // A scroll fires before Page A unspies, so handlerA runs first and must not suppress handlerB.
        scroll();

        expect(pageBInvoke.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
    }
    finally {
        scrollSpy.unspy("page-a");
        scrollSpy.unspy("page-b");
    }
});

test("concurrent keyed listeners track their own last known section without re-firing on repeated scrolls", () => {
    document.body.innerHTML = `<div id="pane-a"></div><div id="pane-b"></div>`;
    const paneA = document.getElementById("pane-a")!;
    const paneB = document.getElementById("pane-b")!;
    paneA.getBoundingClientRect = () => new DOMRect(0, 0, 400, 400);
    paneB.getBoundingClientRect = () => new DOMRect(400, 0, 400, 400);
    Object.defineProperty(paneA, "clientHeight", { get: () => 400 });
    Object.defineProperty(paneB, "clientHeight", { get: () => 400 });

    const sectionA = document.createElement("section");
    sectionA.id = "section-a1";
    sectionA.className = "pane-a-section";
    sectionA.getBoundingClientRect = () => new DOMRect(0, 100, 400, 100);
    paneA.append(sectionA);

    const sectionB = document.createElement("section");
    sectionB.id = "section-b1";
    sectionB.className = "pane-b-section";
    sectionB.getBoundingClientRect = () => new DOMRect(400, 100, 400, 100);
    paneB.append(sectionB);

    spyOn(history, "replaceState");
    const invokeA = mock(async (_method: string, _id: string) => { });
    const invokeB = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: invokeA } as unknown as DotNet.DotNetObject, "#pane-a", "pane-a-section", "pane-a");
        scrollSpy.spying({ invokeMethodAsync: invokeB } as unknown as DotNet.DotNetObject, "#pane-b", "pane-b-section", "pane-b");

        scroll();
        scroll();
        scroll();

        expect(invokeA.mock.calls).toEqual([["SectionChangeOccured", "section-a1"]]);
        expect(invokeB.mock.calls).toEqual([["SectionChangeOccured", "section-b1"]]);
    }
    finally {
        scrollSpy.unspy("pane-a");
        scrollSpy.unspy("pane-b");
    }
});

test("activateSection with listenerId suppresses matching scroll only for that listener", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const pageAInvoke = mock(async (_method: string, _id: string) => { });
    const pageBInvoke = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: pageAInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");
        scrollSpy.spying({ invokeMethodAsync: pageBInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-b");
        scrollSpy.activateSection("intro", "page-a");
        scroll();

        expect(pageAInvoke).not.toHaveBeenCalled();
        expect(pageBInvoke.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
    }
    finally {
        scrollSpy.unspy("page-a");
        scrollSpy.unspy("page-b");
    }
});

test("spying again with the same listenerId replaces only that listener", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const firstA = mock(async (_method: string, _id: string) => { });
    const secondA = mock(async (_method: string, _id: string) => { });
    const pageB = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: firstA } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");
        scrollSpy.spying({ invokeMethodAsync: pageB } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-b");
        scrollSpy.spying({ invokeMethodAsync: secondA } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");

        // Unspy page-a: page-b must remain active while neither page-a handler fires.
        scrollSpy.unspy("page-a");
        scroll();

        expect(firstA).not.toHaveBeenCalled();
        expect(secondA).not.toHaveBeenCalled();
        expect(pageB.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
    }
    finally {
        scrollSpy.unspy("page-a");
        scrollSpy.unspy("page-b");
    }
});

test("spying again with the same listenerId removes the prior handler for that id", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const firstA = mock(async (_method: string, _id: string) => { });
    const secondA = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: firstA } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");
        scrollSpy.spying({ invokeMethodAsync: secondA } as unknown as DotNet.DotNetObject, "#content", "docs-section", "page-a");
        scroll();

        expect(firstA).not.toHaveBeenCalled();
        expect(secondA.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
    }
    finally {
        scrollSpy.unspy("page-a");
    }
});

test("unspy with an unknown listenerId leaves active listeners intact", () => {
    renderPage({ intro: 0 });
    spyOn(history, "replaceState");
    const activeInvoke = mock(async (_method: string, _id: string) => { });
    const scrollSpy = new MudScrollSpy();

    try {
        scrollSpy.spying({ invokeMethodAsync: activeInvoke } as unknown as DotNet.DotNetObject, "#content", "docs-section", "active");
        scrollSpy.unspy("unused");
        scroll();

        expect(activeInvoke.mock.calls).toEqual([["SectionChangeOccured", "intro"]]);
    }
    finally {
        scrollSpy.unspy("active");
    }
});
