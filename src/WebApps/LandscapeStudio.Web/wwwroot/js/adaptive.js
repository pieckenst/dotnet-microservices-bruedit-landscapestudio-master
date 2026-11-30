(() => {
    "use strict";
    const root = document.documentElement;
    const mode = document.getElementById("screen-mode");
    const warning = document.getElementById("screen-mode-warning");
    const toggle = document.querySelector(".navigation-toggle");
    const nav = document.getElementById("workspace-navigation");
    const topbar = document.querySelector(".topbar");
    const scrim = document.querySelector(".navigation-scrim");
    const page = document.querySelector(".page-content");
    const footer = document.querySelector(".page-footer");
    const mobile = matchMedia("(max-width: 780px)");
    // A large screen alone is not evidence of a television. Auto only uses a
    // large, pointerless device; TV is always selectable explicitly.
    const likelyTv = matchMedia("(min-width: 1600px) and (min-height: 800px) and (pointer: none)");
    const tables = [];
    let lastDrawer = false;
    let frame = 0;
    const drawer = () => root.dataset.screen === "tv" || mobile.matches;
    const setNav = (open, restore = false) => {
        open = Boolean(open && drawer());
        root.dataset.navOpen = String(open);
        toggle?.setAttribute("aria-expanded", String(open));
        if (nav) nav.inert = drawer() && !open;
        if (page) page.inert = open;
        if (footer) footer.inert = open;
        if (open) {
            // Visibility changes with the drawer transition. Defer focus until
            // the browser has applied the open state; retry once if necessary.
            const focusActive = () => {
                if (root.dataset.navOpen !== "true" || !nav || nav.inert) return true;
                const target = nav.querySelector("a.active") || nav.querySelector("a");
                if (!target || nav.contains(document.activeElement)) return true;
                target.focus({preventScroll:true});
                return document.activeElement === target;
            };
            requestAnimationFrame(() => {
                if (!focusActive()) setTimeout(focusActive, 260);
            });
        }
        else if (restore) toggle?.focus({preventScroll:true});
    };
    function prepareTable(table) {
        const headers = Array.from(table.tHead?.rows[0]?.cells || []);
        if (!headers.length || table.tHead.rows.length !== 1 || table.tBodies.length !== 1) return;
        const body = table.tBodies[0];
        const rows = Array.from(body.rows);
        const groups = [];
        for (const row of rows) {
            if (row.matches(".record-actions-row,.order-lines-row") && groups.length) {
                groups[groups.length - 1].push(row);
                continue;
            }
            if (row.cells.length !== headers.length || Array.from(row.cells).some(c => c.colSpan !== 1 || c.rowSpan !== 1)) return;
            groups.push([row]);
        }
        if (!groups.length) return;
        table.setAttribute("role","table");
        table.tHead.setAttribute("role","rowgroup");
        table.tHead.rows[0].setAttribute("role","row");
        headers.forEach(th => {th.scope="col"; th.setAttribute("role","columnheader");});
        // Keep real forms, inputs, anti-forgery tokens and handlers; no cloning.
        for (const group of groups) {
            const section = document.createElement("tbody");
            section.setAttribute("role","rowgroup");
            for (const row of group) {
                row.setAttribute("role","row");
                Array.from(row.cells).forEach((cell,i) => {
                    cell.setAttribute("role","cell");
                    if (row === group[0]) {
                        cell.dataset.label = headers[i].textContent.trim();
                        // Semantic hints are supplied by generic grids. Dedicated
                        // views already identify their primary content with entity-cell.
                        const key = (headers[i].dataset.field || "").replace(/[^a-z0-9]/gi, "").toLowerCase();
                        const value = cell.textContent.trim();
                        const primary = cell.querySelector(".entity-cell") ||
                            /^(name|title|displayname|description|notes|address|billingaddress|siteaddress|storagelocation|latinname|fullname)$/.test(key);
                        if (primary || value.length > 65) cell.dataset.cardSpan = "full";
                        if (/^(id|.*id|correlationid)$/.test(key) || /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(value))
                            cell.dataset.cardKind = "identifier";
                    }
                });
                section.append(row);
            }
            table.append(section);
        }
        body.remove();
        tables.push({table,wrap:table.closest(".table-wrap"),columns:headers.length});
    }
    document.querySelectorAll(".table-wrap table").forEach(prepareTable);
    function layout() {
        frame = 0;
        const preference = root.dataset.screenPreference || "auto";
        root.dataset.screen = preference === "tv" || (preference === "auto" && likelyTv.matches) ? "tv" : "normal";
        if (mode && mode.value !== preference) mode.value = preference;
        if (topbar) root.style.setProperty("--nav-top", topbar.getBoundingClientRect().bottom + "px");
        const isDrawer = drawer();
        if (lastDrawer !== isDrawer) setNav(false, isDrawer && nav?.contains(document.activeElement));
        else if (nav) nav.inert = isDrawer && root.dataset.navOpen !== "true";
        lastDrawer = isDrawer;
        for (const {table,wrap,columns} of tables) {
            const width = wrap?.clientWidth || table.clientWidth;
            const cards = root.dataset.screen === "tv" || mobile.matches || width < Math.max(420,columns * 95);
            const value = cards ? "cards" : "table";
            if (table.dataset.presentation !== value) table.dataset.presentation = value;
        }
    }
    function schedule() { if (!frame) frame=requestAnimationFrame(layout); }
    root.dataset.uiReady = "true";
    mode?.addEventListener("change", () => {
        root.dataset.screenPreference = mode.value;
        try {
            localStorage.setItem("landscape.screenMode", mode.value);
            if (warning) warning.hidden = true;
        } catch {
            if (warning) warning.hidden = false;
        }
        layout();
    });
    toggle?.addEventListener("click", () => setNav(root.dataset.navOpen !== "true", root.dataset.navOpen === "true"));
    nav?.addEventListener("click", e => { if (e.target.closest("a")) setNav(false); });
    scrim?.addEventListener("click", () => setNav(false, true));
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && root.dataset.navOpen === "true") {setNav(false,true);return;}
        if (root.dataset.screen !== "tv" || !["ArrowLeft","ArrowRight","ArrowUp","ArrowDown"].includes(e.key) || e.altKey || e.ctrlKey || e.metaKey || e.shiftKey) return;
        if (e.target.closest("input,textarea,select,[contenteditable=true],summary")) return;
        const scope = root.dataset.navOpen === "true" ? nav : document;
        const candidates = Array.from(scope.querySelectorAll("a[href],button:not(:disabled),select:not(:disabled),input:not([type=hidden]):not(:disabled),textarea:not(:disabled),summary")).filter(el => !el.closest("[inert]") && el.getClientRects().length && getComputedStyle(el).visibility === "visible");
        const active = document.activeElement;
        if (!candidates.includes(active)) { if (candidates.length) {e.preventDefault();candidates[0].focus();} return; }
        const rect=active.getBoundingClientRect(), x=rect.left+rect.width/2,y=rect.top+rect.height/2;
        const horizontal=e.key==="ArrowLeft"||e.key==="ArrowRight", sign=e.key==="ArrowLeft"||e.key==="ArrowUp"?-1:1;
        let best=null, score=Infinity;
        for (const el of candidates) {
            if(el===active)continue;
            const r=el.getBoundingClientRect(),dx=r.left+r.width/2-x,dy=r.top+r.height/2-y;
            const forward=(horizontal?dx:dy)*sign, cross=Math.abs(horizontal?dy:dx);
            if(forward<=4)continue;
            const rank=forward+cross*2.7;
            if(rank<score){score=rank;best=el;}
        }
        if(best){e.preventDefault();best.focus({preventScroll:true});best.scrollIntoView({block:"nearest",inline:"nearest",behavior:"auto"});}
    });
    window.addEventListener("resize",schedule,{passive:true});
    mobile.addEventListener("change",schedule);
    likelyTv.addEventListener("change",schedule);
    if ("ResizeObserver" in window) {
        const observer=new ResizeObserver(schedule);
        if(topbar)observer.observe(topbar);
        for(const {wrap} of tables)if(wrap)observer.observe(wrap);
    }
    layout();
})();