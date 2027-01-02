// Choose the prerendered palette before the first paint, without varying the HTML cache.
(() => {
    let mode;
    try {
        mode = JSON.parse(localStorage.getItem("userPreferences"))?.DarkLightTheme;
    } catch {
        // The system preference still works when storage is disabled.
    }
    const dark = mode === 2 || (mode !== 1 && matchMedia("(prefers-color-scheme: dark)").matches);
    document.documentElement.toggleAttribute("data-docs-dark", dark);
})();
