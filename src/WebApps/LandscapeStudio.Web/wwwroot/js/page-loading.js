(() => {
    "use strict";
    const overlay = document.getElementById("page-loading-overlay");
    const content = document.querySelector(".page-content");
    const label = overlay?.querySelector(".page-loading-label");
    if (!overlay || !label) return;
    let pending = 0;
    let watchdog = 0;

    function reset() {
        clearTimeout(pending);
        clearTimeout(watchdog);
        pending = watchdog = 0;
        overlay.hidden = true;
        content?.removeAttribute("aria-busy");
    }

    function begin(event, submitting) {
        clearTimeout(pending);
        // Let normal navigation, constraint validation and application handlers
        // run first. Fast responses need no overlay; never delay a real request.
        pending = setTimeout(() => {
            pending = 0;
            if (event.defaultPrevented) return;
            label.textContent = submitting ? overlay.dataset.submittingText : overlay.dataset.loadingText;
            overlay.hidden = false;
            content?.setAttribute("aria-busy", "true");
            clearTimeout(watchdog);
            // Recover from a cancelled browser navigation or a response that
            // never replaces this document. This does not cancel the request.
            watchdog = setTimeout(reset, 60000);
        }, 120);
    }

    function sameWindow(target) {
        return !target || target.toLowerCase() === "_self";
    }

    function internal(url) {
        return (url.protocol === "http:" || url.protocol === "https:") &&
            url.origin === location.origin;
    }

    window.addEventListener("click", event => {
        if (event.defaultPrevented || event.button !== 0 || event.ctrlKey ||
            event.metaKey || event.shiftKey || event.altKey) return;
        const link = event.target instanceof Element ? event.target.closest("a[href]") : null;
        if (!link || link.hasAttribute("download") || link.closest("[data-no-page-loading]") ||
            !sameWindow(link.getAttribute("target") ?? document.querySelector("base[target]")?.target)) return;
        const href = link.getAttribute("href");
        if (!href || href.startsWith("#")) return;
        const url = new URL(link.href, location.href);
        if (!internal(url)) return;
        if (url.pathname === location.pathname && url.search === location.search && url.hash) return;
        begin(event, false);
    });

    window.addEventListener("submit", event => {
        if (event.defaultPrevented || !(event.target instanceof HTMLFormElement)) return;
        const form = event.target, submitter = event.submitter;
        if (form.closest("[data-no-page-loading]") || submitter?.closest("[data-no-page-loading]")) return;
        const target = submitter?.getAttribute("formtarget") ?? form.getAttribute("target") ??
            document.querySelector("base[target]")?.target;
        const method = (submitter?.getAttribute("formmethod") ?? form.method ?? "get").toLowerCase();
        if (!sameWindow(target) || method === "dialog") return;
        const action = submitter?.getAttribute("formaction") ?? form.action;
        if (!internal(new URL(action || location.href, document.baseURI))) return;
        begin(event, method !== "get");
    });

    // A cached page must never come back with its old loading mask visible.
    window.addEventListener("pagehide", reset);
    window.addEventListener("pageshow", reset);
    window.addEventListener("keydown", event => {
        if (event.key === "Escape") reset();
    });
})();
