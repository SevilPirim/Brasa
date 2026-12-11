// File: wwwroot/js/search.js
import { apiFetch } from "./account.js";
import { addToCart } from "./cart.js";
import { openItemModal } from "./modal.js";
import {
    DIET_SVG_ICONS,
    getDishRussianSearchText,
    getEffectiveDietState,
    localizeCategoryName,
    localizeMenuItem,
    recalculateCategoryCounts,
    resolveDishImageUrl,
    sanitizeMenuItemDiet
} from "./menu-data.js";

const RECENT_STORAGE_KEY = "brasa.recent";
const MAX_RECENT_SEARCHES = 6;
const MAX_RESULTS_TAKE = 12;
const SEARCH_DEBOUNCE_MS = 220;
const POPULAR_CHIP_LIMIT = 6;

const SORT_OPTIONS = [
    { value: "relevance", key: "search.sortRelevance" },
    { value: "priceAsc", key: "search.sortPriceAsc" },
    { value: "priceDesc", key: "search.sortPriceDesc" },
    { value: "fastest", key: "search.sortFastest" }
];

const SVG = {
    search: `<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="11" cy="11" r="8"></circle><path d="m21 21-4.3-4.3"></path></svg>`,
    clear: `<svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M18 6 6 18"></path><path d="m6 6 12 12"></path></svg>`,
    close: `<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M18 6 6 18"></path><path d="m6 6 12 12"></path></svg>`,
    clock: `<svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M12 7v5l3 2"></path></svg>`,
    veg: `<svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M11 20A7 7 0 0 1 9.8 6.1C15.5 5 17 4.48 19 2c1 2 2 4.18 2 8 0 5.5-4.78 10-10 10Z"></path><path d="M2 21c0-3 1.85-5.36 5.08-6C9.5 14.52 12 13 13 12"></path></svg>`,
    spicy: `<svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 2c.5 4-2 5.5-2 9a4 4 0 0 0 8 0c0-2.5-1.5-4.5-2-6-1 1.5-1 2.5-2 3-.2-2-.8-4.2-2-6Z"></path><path d="M8.5 14.5A4 4 0 0 0 16 16"></path></svg>`,
    gf: `<svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="m9 12 2 2 4-4"></path></svg>`
};

const state = {
    initialized: false,
    isOpen: false,
    query: "",
    category: "",
    vegetarian: false,
    spicy: false,
    glutenFree: false,
    sort: "relevance",
    isComposing: false,
    loading: false,
    error: null,
    mode: "empty", // "empty" | "suggest" | "results" | "zero"
    results: [],
    total: 0,
    suggestions: [],
    typeaheadItems: [],
    facetCategories: [],
    catalogCategories: [],
    catalogItems: [],
    catalogById: new Map(),
    catalogLoadedLang: "",
    activeIndex: -1,
    renderedOptions: [],
    requestSeq: 0,
    debounceId: null,
    activeController: null,
    lastTriggerEl: null,
    didInteractThisSession: false
};

// Persistent DOM refs + keyed row pool (reuses elements across updates without innerHTML rebuilds)
const dom = {
    backdrop: null,
    dialog: null,
    titleEl: null,
    inputEl: null,
    clearBtn: null,
    closeBtn: null,
    closeLabelEl: null,
    filtersWrap: null,
    catRowEl: null,
    vegBtn: null,
    spicyBtn: null,
    gfBtn: null,
    sortLabelEl: null,
    sortSelectEl: null,
    bodyEl: null,
    footEl: null,
    recentSection: null,
    recentTitleEl: null,
    clearRecentBtn: null,
    recentChipsWrap: null,
    popularSection: null,
    popularTitleEl: null,
    popularChipsWrap: null,
    hintBannerEl: null,
    statusRowEl: null,
    statusTextEl: null,
    resetFiltersBtn: null,
    skeletonEl: null,
    listboxEl: null,
    stateBoxEl: null,
    stateTitleEl: null,
    stateSubtitleEl: null,
    retryBtn: null,
    suggestionsSection: null,
    suggestionsTitleEl: null,
    suggestionsWrap: null,
    rowPool: new Map(),
    typeaheadPool: new Map()
};

function getApp() {
    return window.BrasaApp;
}

function getLang() {
    return getApp()?.getLang?.() || "en";
}

function t(path) {
    return getApp()?.t ? getApp().t(path) : path;
}

function formatMessage(path, vars = {}) {
    let text = String(t(path) || "");
    Object.entries(vars).forEach(([k, v]) => {
        text = text.replace(`{${k}}`, String(v ?? ""));
    });
    return text;
}

function formatDishPrice(amount, currencySymbol) {
    const sym = currencySymbol || (getLang() === "az" ? "₼" : "$");
    const num = Number(amount || 0);
    const fixed = Number.isFinite(num) ? num.toFixed(2).replace(/\.00$/, "") : "0";
    return sym === "₼" ? `${fixed} ₼` : `${sym}${fixed}`;
}

function prefersReducedMotion() {
    return Boolean(window.matchMedia?.("(prefers-reduced-motion: reduce)")?.matches);
}

// Mirrors backend Services/Search/TextNormalizer.cs so highlighting stays accurate for Azerbaijani + diacritics
function mapNormalizedChar(ch) {
    switch (ch) {
        case "ə":
        case "Ə":
            return "e";
        case "ı":
        case "I":
        case "i":
        case "İ":
            return "i";
        case "ö":
        case "Ö":
            return "o";
        case "ü":
        case "Ü":
            return "u";
        case "ç":
        case "Ç":
            return "c";
        case "ş":
        case "Ş":
            return "s";
        case "ğ":
        case "Ğ":
            return "g";
        case "ё":
        case "Ё":
            return "е";
        default:
            if (/[\u0400-\u04ff]/.test(ch)) {
                return ch.toLowerCase();
            }
            return ch.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
    }
}

function normalizePlainText(input) {
    if (!input) return "";
    let out = "";
    for (let i = 0; i < input.length; ) {
        const cp = input.codePointAt(i);
        const ch = String.fromCodePoint(cp);
        i += ch.length;
        if (/^[\u0300-\u036f]+$/.test(ch)) continue;
        out += mapNormalizedChar(ch);
    }
    return out;
}

function extractQueryTokens(query) {
    const normalized = normalizePlainText(query);
    if (!normalized) return [];
    const seen = new Set();
    const tokens = [];
    for (const part of normalized.split(/[^a-z0-9\u0400-\u04ff]+/)) {
        if (!part || seen.has(part)) continue;
        seen.add(part);
        tokens.push(part);
    }
    // Match longer tokens first when spans overlap
    tokens.sort((a, b) => b.length - a.length);
    return tokens;
}

// Safely renders original text with <mark> elements using DOM Text nodes only (zero innerHTML)
function buildHighlightedFragment(originalText, queryTokens) {
    const frag = document.createDocumentFragment();
    const source = String(originalText ?? "");
    if (!source) return frag;

    if (!Array.isArray(queryTokens) || queryTokens.length === 0) {
        frag.appendChild(document.createTextNode(source));
        return frag;
    }

    let normStr = "";
    const origRanges = [];
    for (let i = 0; i < source.length; ) {
        const cp = source.codePointAt(i);
        const ch = String.fromCodePoint(cp);
        const step = ch.length;
        if (/^[\u0300-\u036f]+$/.test(ch)) {
            if (origRanges.length > 0) {
                origRanges[origRanges.length - 1][1] = i + step;
            }
            i += step;
            continue;
        }
        const mapped = mapNormalizedChar(ch);
        for (const mc of mapped) {
            normStr += mc;
            origRanges.push([i, i + step]);
        }
        i += step;
    }

    const spans = [];
    for (const token of queryTokens) {
        let searchFrom = 0;
        while (searchFrom <= normStr.length - token.length) {
            const idx = normStr.indexOf(token, searchFrom);
            if (idx === -1) break;
            const startOrig = origRanges[idx][0];
            const endOrig = origRanges[idx + token.length - 1][1];
            spans.push([startOrig, endOrig]);
            searchFrom = idx + token.length;
        }
    }

    if (spans.length === 0) {
        frag.appendChild(document.createTextNode(source));
        return frag;
    }

    spans.sort((a, b) => a[0] - b[0] || b[1] - a[1]);
    const merged = [spans[0]];
    for (let i = 1; i < spans.length; i++) {
        const prev = merged[merged.length - 1];
        const curr = spans[i];
        if (curr[0] <= prev[1]) {
            prev[1] = Math.max(prev[1], curr[1]);
        } else {
            merged.push(curr);
        }
    }

    let cursor = 0;
    for (const [start, end] of merged) {
        if (start > cursor) {
            frag.appendChild(document.createTextNode(source.slice(cursor, start)));
        }
        const mark = document.createElement("mark");
        mark.className = "search-hl";
        mark.textContent = source.slice(start, end);
        frag.appendChild(mark);
        cursor = end;
    }
    if (cursor < source.length) {
        frag.appendChild(document.createTextNode(source.slice(cursor)));
    }

    return frag;
}

function setNodeHighlightedText(el, originalText, queryTokens) {
    if (!el) return;
    el.replaceChildren(buildHighlightedFragment(originalText, queryTokens));
}

// Recent search persistence (brasa.recent, max 6)
function readRecentSearches() {
    try {
        const raw = window.localStorage?.getItem(RECENT_STORAGE_KEY);
        if (!raw) return [];
        const parsed = JSON.parse(raw);
        if (!Array.isArray(parsed)) return [];
        return parsed
            .filter((item) => typeof item === "string" && item.trim().length >= 2)
            .map((item) => item.trim())
            .slice(0, MAX_RECENT_SEARCHES);
    } catch {
        return [];
    }
}

function saveRecentSearch(query) {
    const trimmed = String(query || "").trim();
    if (trimmed.length < 2) return;
    const normNew = normalizePlainText(trimmed);
    if (!normNew) return;

    const current = readRecentSearches().filter((item) => normalizePlainText(item) !== normNew);
    current.unshift(trimmed);
    try {
        window.localStorage?.setItem(
            RECENT_STORAGE_KEY,
            JSON.stringify(current.slice(0, MAX_RECENT_SEARCHES))
        );
    } catch {
        // Ignore storage quota / private browsing errors cleanly
    }
}

function clearRecentSearches() {
    try {
        window.localStorage?.removeItem(RECENT_STORAGE_KEY);
    } catch {
        // Ignore storage errors cleanly
    }
}

async function ensureCatalogMetadata(forceReload = false) {
    const lang = getLang();
    if (!forceReload && state.catalogById.size > 0 && state.catalogLoadedLang === lang) {
        return;
    }

    // Use menu.js catalog synchronously if it contains unfiltered items in current language
    if (!forceReload && window.BrasaMenu?.getCatalogItems) {
        const snap = window.BrasaMenu.getCatalogItems();
        if (Array.isArray(snap.items) && snap.items.length > 0 && Array.isArray(snap.categories) && snap.categories.length > 0) {
            const totalCatCount = snap.categories.reduce((acc, c) => acc + Number(c.itemCount || 0), 0);
            if (snap.items.length >= totalCatCount) {
                applyCatalogData(snap.categories, snap.items, lang);
                return;
            }
        }
    }

    try {
        const data = await apiFetch("/api/menu");
        if (data && Array.isArray(data.items)) {
            applyCatalogData(data.categories || [], data.items, getLang());
        }
    } catch {
        // Keep existing catalog map if transient error occurs
    }
}

function applyCatalogData(categories, items, lang) {
    const sanitizedItems = Array.isArray(items) ? items.map(sanitizeMenuItemDiet) : [];
    state.catalogItems = sanitizedItems;
    state.catalogCategories = recalculateCategoryCounts(
        Array.isArray(categories) ? categories : [],
        sanitizedItems
    );
    state.catalogById.clear();
    for (const item of state.catalogItems) {
        state.catalogById.set(Number(item.id), item);
    }
    state.catalogLoadedLang = lang;
    if (state.isOpen) {
        renderCategoryChips();
        if (state.mode === "empty") {
            renderEmptyAndPopular();
        }
    }
}

function getSvgHtml(key) {
    return SVG[key] || "";
}

function createSvgFromMarkup(markup) {
    const tpl = document.createElement("template");
    tpl.innerHTML = markup;
    return tpl.content.firstElementChild;
}

function buildOverlayDom() {
    if (dom.backdrop) return;

    const backdrop = document.createElement("div");
    backdrop.className = "search-backdrop";
    backdrop.id = "brasa-search-backdrop";
    backdrop.setAttribute("aria-hidden", "true");

    const dialog = document.createElement("div");
    dialog.className = "search-dialog";
    dialog.setAttribute("role", "dialog");
    dialog.setAttribute("aria-modal", "true");
    dialog.setAttribute("aria-labelledby", "search-dialog-title");

    const titleEl = document.createElement("h2");
    titleEl.id = "search-dialog-title";
    titleEl.className = "sr-only";

    // Header
    const head = document.createElement("div");
    head.className = "search-head";

    const comboboxWrap = document.createElement("div");
    comboboxWrap.className = "search-combobox-wrap";

    const searchIcon = createSvgFromMarkup(SVG.search);
    if (searchIcon) searchIcon.classList.add("search-input-icon");

    const inputEl = document.createElement("input");
    inputEl.type = "search";
    inputEl.className = "search-input";
    inputEl.id = "brasa-search-input";
    inputEl.maxLength = 60;
    inputEl.autocomplete = "off";
    inputEl.spellcheck = false;
    inputEl.setAttribute("role", "combobox");
    inputEl.setAttribute("aria-autocomplete", "list");
    inputEl.setAttribute("aria-expanded", "false");
    inputEl.setAttribute("aria-controls", "search-results-listbox");

    const clearBtn = document.createElement("button");
    clearBtn.type = "button";
    clearBtn.className = "search-clear-btn";
    clearBtn.hidden = true;
    clearBtn.appendChild(createSvgFromMarkup(SVG.clear));

    comboboxWrap.append(searchIcon, inputEl, clearBtn);

    const closeBtn = document.createElement("button");
    closeBtn.type = "button";
    closeBtn.className = "search-close-btn";
    closeBtn.appendChild(createSvgFromMarkup(SVG.close));
    const closeLabelEl = document.createElement("span");
    closeLabelEl.className = "search-close-label";
    closeBtn.appendChild(closeLabelEl);

    head.append(comboboxWrap, closeBtn);

    // Filters bar
    const filtersWrap = document.createElement("div");
    filtersWrap.className = "search-filters";

    const catRowEl = document.createElement("div");
    catRowEl.className = "search-cat-scroll";

    const subfilters = document.createElement("div");
    subfilters.className = "search-subfilters";

    const dietGroup = document.createElement("div");
    dietGroup.className = "search-diet-group";

    const vegBtn = createDietToggleButton("vegetarian", DIET_SVG_ICONS.veg);
    const spicyBtn = createDietToggleButton("spicy", DIET_SVG_ICONS.spicy);
    const gfBtn = createDietToggleButton("glutenFree", DIET_SVG_ICONS.gf);
    dietGroup.append(vegBtn, spicyBtn, gfBtn);

    const sortWrap = document.createElement("div");
    sortWrap.className = "search-sort-wrap";
    const sortLabelEl = document.createElement("label");
    sortLabelEl.className = "search-sort-label";
    sortLabelEl.htmlFor = "brasa-search-sort";
    const sortSelectEl = document.createElement("select");
    sortSelectEl.id = "brasa-search-sort";
    sortSelectEl.className = "search-sort-select";
    SORT_OPTIONS.forEach((opt) => {
        const o = document.createElement("option");
        o.value = opt.value;
        sortSelectEl.appendChild(o);
    });
    sortWrap.append(sortLabelEl, sortSelectEl);

    subfilters.append(dietGroup, sortWrap);
    filtersWrap.append(catRowEl, subfilters);

    // Body
    const bodyEl = document.createElement("div");
    bodyEl.className = "search-body";

    const hintBannerEl = document.createElement("p");
    hintBannerEl.className = "search-hint-banner";
    hintBannerEl.hidden = true;

    const recentSection = document.createElement("section");
    recentSection.className = "search-section-block";
    recentSection.hidden = true;
    const recentHead = document.createElement("div");
    recentHead.className = "search-section-head";
    const recentTitleEl = document.createElement("h3");
    recentTitleEl.className = "search-section-title";
    const clearRecentBtn = document.createElement("button");
    clearRecentBtn.type = "button";
    clearRecentBtn.className = "search-text-btn";
    clearRecentBtn.setAttribute("data-search-clear-recent", "true");
    recentHead.append(recentTitleEl, clearRecentBtn);
    const recentChipsWrap = document.createElement("div");
    recentChipsWrap.className = "search-chips-wrap";
    recentSection.append(recentHead, recentChipsWrap);

    const popularSection = document.createElement("section");
    popularSection.className = "search-section-block";
    popularSection.hidden = true;
    const popularHead = document.createElement("div");
    popularHead.className = "search-section-head";
    const popularTitleEl = document.createElement("h3");
    popularTitleEl.className = "search-section-title";
    popularHead.appendChild(popularTitleEl);
    const popularChipsWrap = document.createElement("div");
    popularChipsWrap.className = "search-chips-wrap";
    popularSection.append(popularHead, popularChipsWrap);

    const statusRowEl = document.createElement("div");
    statusRowEl.className = "search-status-row";
    statusRowEl.hidden = true;
    const statusTextEl = document.createElement("p");
    statusTextEl.className = "search-status-text";
    const resetFiltersBtn = document.createElement("button");
    resetFiltersBtn.type = "button";
    resetFiltersBtn.className = "search-text-btn";
    resetFiltersBtn.hidden = true;
    statusRowEl.append(statusTextEl, resetFiltersBtn);

    const skeletonEl = document.createElement("div");
    skeletonEl.className = "search-skeleton-list";
    skeletonEl.hidden = true;
    for (let i = 0; i < 3; i++) {
        const sk = document.createElement("div");
        sk.className = "search-skeleton-row";
        skeletonEl.appendChild(sk);
    }

    const listboxEl = document.createElement("div");
    listboxEl.id = "search-results-listbox";
    listboxEl.className = "search-results-list";
    listboxEl.setAttribute("role", "listbox");
    listboxEl.hidden = true;

    const stateBoxEl = document.createElement("div");
    stateBoxEl.className = "search-state-box";
    stateBoxEl.hidden = true;
    const stateTitleEl = document.createElement("h3");
    stateTitleEl.className = "search-state-title";
    const stateSubtitleEl = document.createElement("p");
    stateSubtitleEl.className = "search-state-subtitle";
    const retryBtn = document.createElement("button");
    retryBtn.type = "button";
    retryBtn.className = "search-retry-btn";
    retryBtn.hidden = true;
    stateBoxEl.append(stateTitleEl, stateSubtitleEl, retryBtn);

    const suggestionsSection = document.createElement("section");
    suggestionsSection.className = "search-section-block";
    suggestionsSection.hidden = true;
    const sugHead = document.createElement("div");
    sugHead.className = "search-section-head";
    const suggestionsTitleEl = document.createElement("h3");
    suggestionsTitleEl.className = "search-section-title";
    sugHead.appendChild(suggestionsTitleEl);
    const suggestionsWrap = document.createElement("div");
    suggestionsWrap.className = "search-results-list";
    suggestionsSection.append(sugHead, suggestionsWrap);

    bodyEl.append(
        hintBannerEl,
        recentSection,
        popularSection,
        statusRowEl,
        skeletonEl,
        listboxEl,
        stateBoxEl,
        suggestionsSection
    );

    const footEl = document.createElement("div");
    footEl.className = "search-foot";

    dialog.append(titleEl, head, filtersWrap, bodyEl, footEl);
    backdrop.appendChild(dialog);
    document.body.appendChild(backdrop);

    dom.backdrop = backdrop;
    dom.dialog = dialog;
    dom.titleEl = titleEl;
    dom.inputEl = inputEl;
    dom.clearBtn = clearBtn;
    dom.closeBtn = closeBtn;
    dom.closeLabelEl = closeLabelEl;
    dom.filtersWrap = filtersWrap;
    dom.catRowEl = catRowEl;
    dom.vegBtn = vegBtn;
    dom.spicyBtn = spicyBtn;
    dom.gfBtn = gfBtn;
    dom.sortLabelEl = sortLabelEl;
    dom.sortSelectEl = sortSelectEl;
    dom.bodyEl = bodyEl;
    dom.footEl = footEl;
    dom.hintBannerEl = hintBannerEl;
    dom.recentSection = recentSection;
    dom.recentTitleEl = recentTitleEl;
    dom.clearRecentBtn = clearRecentBtn;
    dom.recentChipsWrap = recentChipsWrap;
    dom.popularSection = popularSection;
    dom.popularTitleEl = popularTitleEl;
    dom.popularChipsWrap = popularChipsWrap;
    dom.statusRowEl = statusRowEl;
    dom.statusTextEl = statusTextEl;
    dom.resetFiltersBtn = resetFiltersBtn;
    dom.skeletonEl = skeletonEl;
    dom.listboxEl = listboxEl;
    dom.stateBoxEl = stateBoxEl;
    dom.stateTitleEl = stateTitleEl;
    dom.stateSubtitleEl = stateSubtitleEl;
    dom.retryBtn = retryBtn;
    dom.suggestionsSection = suggestionsSection;
    dom.suggestionsTitleEl = suggestionsTitleEl;
    dom.suggestionsWrap = suggestionsWrap;

    wireOverlayEvents();
    applyLocalizedStaticTexts();
}

function createDietToggleButton(filterKey, iconMarkup) {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "search-diet-chip";
    btn.dataset.dietFilter = filterKey;
    btn.setAttribute("aria-pressed", "false");
    const iconEl = createSvgFromMarkup(iconMarkup);
    if (iconEl) btn.appendChild(iconEl);
    const labelSpan = document.createElement("span");
    btn.appendChild(labelSpan);
    return btn;
}

function applyLocalizedStaticTexts() {
    if (!dom.dialog) return;

    dom.titleEl.textContent = t("search.title");
    dom.inputEl.placeholder = t("search.placeholder");
    dom.inputEl.setAttribute("aria-label", t("search.inputAria"));
    dom.clearBtn.setAttribute("aria-label", t("search.clear"));
    dom.closeBtn.setAttribute("aria-label", t("search.close"));
    dom.closeLabelEl.textContent = t("search.close");
    dom.filtersWrap.setAttribute("aria-label", t("search.filterToolbarAria"));
    dom.listboxEl.setAttribute("aria-label", t("search.resultsAria"));

    dom.vegBtn.querySelector("span").textContent = t("search.dietVeg");
    dom.spicyBtn.querySelector("span").textContent = t("search.dietSpicy");
    dom.gfBtn.querySelector("span").textContent = t("search.dietGf");

    dom.sortLabelEl.textContent = t("search.sortLabel");
    SORT_OPTIONS.forEach((opt, index) => {
        if (dom.sortSelectEl.options[index]) {
            dom.sortSelectEl.options[index].textContent = t(opt.key);
        }
    });
    dom.sortSelectEl.value = state.sort;

    dom.recentTitleEl.textContent = t("search.recentTitle");
    dom.clearRecentBtn.textContent = t("search.clearRecent");
    dom.popularTitleEl.textContent = t("search.popularTitle");
    dom.suggestionsTitleEl.textContent = t("search.suggestionsTitle");
    dom.resetFiltersBtn.textContent = t("search.filtersReset");
    dom.retryBtn.textContent = t("search.retry");
    dom.footEl.textContent = t("search.keyboardHint");
}

function wireOverlayEvents() {
    dom.backdrop.addEventListener("click", (e) => {
        if (e.target === dom.backdrop) {
            closeSearch({ restoreFocus: true });
        }
    });

    dom.closeBtn.addEventListener("click", () => {
        closeSearch({ restoreFocus: true });
    });

    dom.clearBtn.addEventListener("click", () => {
        state.query = "";
        dom.inputEl.value = "";
        dom.clearBtn.hidden = true;
        abortPendingRequests();
        state.error = null;
        renderEmptyAndPopular();
        dom.inputEl.focus();
    });

    dom.clearRecentBtn.addEventListener("click", () => {
        clearRecentSearches();
        renderEmptyAndPopular();
        dom.inputEl.focus();
    });

    dom.inputEl.addEventListener("compositionstart", () => {
        state.isComposing = true;
    });

    dom.inputEl.addEventListener("compositionend", () => {
        state.isComposing = false;
        handleQueryInputChange();
    });

    dom.inputEl.addEventListener("input", (e) => {
        if (e.isComposing || state.isComposing) return;
        handleQueryInputChange();
    });

    [dom.vegBtn, dom.spicyBtn, dom.gfBtn].forEach((btn) => {
        btn.addEventListener("click", () => {
            const key = btn.dataset.dietFilter;
            if (!key) return;
            state[key] = !state[key];
            syncFilterControls();
            onFilterOrSortChanged();
        });
    });

    dom.sortSelectEl.addEventListener("change", () => {
        state.sort = dom.sortSelectEl.value || "relevance";
        onFilterOrSortChanged();
    });

    dom.resetFiltersBtn.addEventListener("click", () => {
        state.category = "";
        state.vegetarian = false;
        state.spicy = false;
        state.glutenFree = false;
        state.sort = "relevance";
        syncFilterControls();
        renderCategoryChips();
        onFilterOrSortChanged();
        dom.inputEl.focus();
    });

    dom.retryBtn.addEventListener("click", () => {
        executeQueryNow();
    });

    dom.dialog.addEventListener("keydown", (e) => {
        if (e.key === "Escape") {
            if (window.BrasaOverlays && !window.BrasaOverlays.isTopmost("search")) return;
            e.preventDefault();
            e.stopPropagation();
            closeSearch({ restoreFocus: true });
            return;
        }

        if (e.key === "Tab") {
            if (window.BrasaOverlays && !window.BrasaOverlays.isTopmost("search")) return;
            trapFocusInDialog(e);
            return;
        }

        if (e.key === "ArrowDown" || e.key === "ArrowUp") {
            if (e.target === dom.sortSelectEl || state.renderedOptions.length === 0) return;
            e.preventDefault();
            const delta = e.key === "ArrowDown" ? 1 : -1;
            const total = state.renderedOptions.length;
            let nextIdx = state.activeIndex;
            if (nextIdx < 0) {
                nextIdx = delta > 0 ? 0 : total - 1;
            } else {
                nextIdx = (nextIdx + delta + total) % total;
            }
            setActiveOptionIndex(nextIdx, { scrollIntoView: true });
            return;
        }

        if (e.key === "Enter" && document.activeElement === dom.inputEl) {
            if (state.renderedOptions.length > 0) {
                const targetIdx = state.activeIndex >= 0 ? state.activeIndex : 0;
                const activeOpt = state.renderedOptions[targetIdx];
                if (activeOpt) {
                    e.preventDefault();
                    activateOption(activeOpt);
                }
            }
        }
    });
}

function getFocusableElements() {
    if (!dom.dialog) return [];
    const selector = [
        'button:not([disabled]):not([hidden])',
        'input:not([disabled]):not([hidden])',
        'select:not([disabled]):not([hidden])',
        'a[href]',
        '[tabindex]:not([tabindex="-1"])'
    ].join(",");

    return Array.from(dom.dialog.querySelectorAll(selector)).filter((el) => {
        if (el.closest("[hidden]")) return false;
        return el.offsetParent !== null;
    });
}

function trapFocusInDialog(e) {
    const focusables = getFocusableElements();
    if (focusables.length === 0) return;

    const first = focusables[0];
    const last = focusables[focusables.length - 1];
    const active = document.activeElement;

    if (e.shiftKey) {
        if (active === first || !dom.dialog.contains(active)) {
            e.preventDefault();
            last.focus();
        }
    } else if (active === last || !dom.dialog.contains(active)) {
        e.preventDefault();
        first.focus();
    }
}

function abortPendingRequests() {
    if (state.debounceId) {
        window.clearTimeout(state.debounceId);
        state.debounceId = null;
    }
    if (state.activeController) {
        state.activeController.abort();
        state.activeController = null;
    }
    state.requestSeq += 1;
}

function handleQueryInputChange() {
    state.query = dom.inputEl.value;
    dom.clearBtn.hidden = state.query.length === 0;
    state.error = null;

    const trimmed = state.query.trim();
    if (trimmed.length === 0) {
        abortPendingRequests();
        renderEmptyAndPopular();
        return;
    }

    scheduleDebouncedQuery();
}

function scheduleDebouncedQuery() {
    if (state.debounceId) {
        window.clearTimeout(state.debounceId);
    }
    state.debounceId = window.setTimeout(() => {
        state.debounceId = null;
        executeQueryNow();
    }, SEARCH_DEBOUNCE_MS);
}

function onFilterOrSortChanged() {
    const trimmed = state.query.trim();
    if (trimmed.length >= 2) {
        executeQueryNow();
    } else {
        renderCategoryChips();
        if (trimmed.length === 0) {
            renderEmptyAndPopular();
        }
    }
}

function hasAnyFilterActive() {
    return Boolean(state.category || state.vegetarian || state.spicy || state.glutenFree || state.sort !== "relevance");
}

function syncFilterControls() {
    dom.vegBtn.classList.toggle("active", state.vegetarian);
    dom.vegBtn.setAttribute("aria-pressed", String(state.vegetarian));
    dom.spicyBtn.classList.toggle("active", state.spicy);
    dom.spicyBtn.setAttribute("aria-pressed", String(state.spicy));
    dom.gfBtn.classList.toggle("active", state.glutenFree);
    dom.gfBtn.setAttribute("aria-pressed", String(state.glutenFree));
    dom.sortSelectEl.value = state.sort;
    dom.resetFiltersBtn.hidden = !hasAnyFilterActive();
}

function renderCategoryChips() {
    if (!dom.catRowEl) return;

    const facetCountById = new Map();
    if (state.mode === "results" || state.mode === "zero") {
        for (const facet of state.facetCategories) {
            facetCountById.set(Number(facet.id), Number(facet.count || 0));
        }
    }

    const frag = document.createDocumentFragment();

    const allBtn = document.createElement("button");
    allBtn.type = "button";
    allBtn.className = `search-cat-chip${state.category === "" ? " active" : ""}`;
    allBtn.setAttribute("aria-pressed", String(state.category === ""));
    const allLabel = document.createElement("span");
    allLabel.textContent = t("search.allCategories");
    allBtn.appendChild(allLabel);
    if ((state.mode === "results" || state.mode === "zero") && state.total > 0) {
        const cnt = document.createElement("span");
        cnt.className = "search-cat-count";
        cnt.textContent = String(state.total);
        allBtn.appendChild(cnt);
    }
    allBtn.addEventListener("click", () => {
        if (state.category === "") return;
        state.category = "";
        renderCategoryChips();
        syncFilterControls();
        onFilterOrSortChanged();
    });
    frag.appendChild(allBtn);

    const cats = state.catalogCategories.length > 0
        ? state.catalogCategories
        : state.facetCategories;

    for (const cat of cats) {
        const catIdStr = String(cat.id);
        const isActive = state.category === catIdStr;
        const chip = document.createElement("button");
        chip.type = "button";
        chip.className = `search-cat-chip${isActive ? " active" : ""}`;
        chip.setAttribute("aria-pressed", String(isActive));

        const nameSpan = document.createElement("span");
        nameSpan.textContent = localizeCategoryName(cat, cat.name || "", getLang());
        chip.appendChild(nameSpan);

        const countVal = (state.mode === "results" || state.mode === "zero")
            ? facetCountById.get(Number(cat.id))
            : (typeof cat.itemCount === "number" ? cat.itemCount : null);

        if (typeof countVal === "number" && countVal >= 0) {
            const countSpan = document.createElement("span");
            countSpan.className = "search-cat-count";
            countSpan.textContent = String(countVal);
            chip.appendChild(countSpan);
        }

        chip.addEventListener("click", () => {
            state.category = isActive ? "" : catIdStr;
            renderCategoryChips();
            syncFilterControls();
            onFilterOrSortChanged();
        });

        frag.appendChild(chip);
    }

    dom.catRowEl.replaceChildren(frag);
}

function hideResultContainers() {
    dom.hintBannerEl.hidden = true;
    dom.recentSection.hidden = true;
    dom.popularSection.hidden = true;
    dom.statusRowEl.hidden = true;
    dom.skeletonEl.hidden = true;
    dom.listboxEl.hidden = true;
    dom.stateBoxEl.hidden = true;
    dom.retryBtn.hidden = true;
    dom.suggestionsSection.hidden = true;
    dom.inputEl.setAttribute("aria-expanded", "false");
    dom.inputEl.removeAttribute("aria-activedescendant");
    state.renderedOptions = [];
    state.activeIndex = -1;
}

function renderEmptyAndPopular() {
    state.mode = "empty";
    state.facetCategories = [];
    hideResultContainers();
    syncFilterControls();
    renderCategoryChips();

    const recent = readRecentSearches();
    if (recent.length > 0) {
        const frag = document.createDocumentFragment();
        for (const qText of recent) {
            const chip = document.createElement("button");
            chip.type = "button";
            chip.className = "search-quick-chip";
            const icon = createSvgFromMarkup(getSvgHtml("clock"));
            if (icon) chip.appendChild(icon);
            const span = document.createElement("span");
            span.textContent = qText;
            chip.appendChild(span);
            chip.addEventListener("click", () => runChipQuery(qText));
            frag.appendChild(chip);
        }
        dom.recentChipsWrap.replaceChildren(frag);
        dom.recentSection.hidden = false;
    }

    const filteredCatalog = state.catalogItems.filter((item) => {
        if (!item.isAvailable) return false;
        if (state.category && String(item.categoryId) !== state.category) return false;
        if (state.vegetarian && !item.isVegetarian) return false;
        if (state.spicy && !item.isSpicy) return false;
        if (state.glutenFree && !item.isGlutenFree) return false;
        return true;
    });

    const featuredFirst = [
        ...filteredCatalog.filter((x) => x.isFeatured),
        ...filteredCatalog.filter((x) => !x.isFeatured)
    ];

    // Fall back to full popular list if strict empty-state filters exclude everything
    const picks = (featuredFirst.length > 0 ? featuredFirst : state.catalogItems.filter((x) => x.isFeatured || x.isAvailable))
        .slice(0, POPULAR_CHIP_LIMIT);

    if (picks.length > 0) {
        const curLang = getLang();
        const frag = document.createDocumentFragment();
        for (const rawItem of picks) {
            const item = localizeMenuItem(rawItem, curLang);
            const chip = document.createElement("button");
            chip.type = "button";
            chip.className = "search-quick-chip";
            const nameSpan = document.createElement("span");
            nameSpan.textContent = item.name || "";
            const priceSpan = document.createElement("span");
            priceSpan.className = "search-quick-chip-meta";
            priceSpan.textContent = formatDishPrice(item.price, item.currencySymbol);
            chip.append(nameSpan, priceSpan);
            chip.addEventListener("click", () => runChipQuery(item.name));
            frag.appendChild(chip);
        }
        dom.popularChipsWrap.replaceChildren(frag);
        dom.popularSection.hidden = false;
    }
}

function runChipQuery(queryText) {
    if (!queryText) return;
    state.query = queryText;
    dom.inputEl.value = queryText;
    dom.clearBtn.hidden = false;
    state.didInteractThisSession = true;
    saveRecentSearch(queryText);
    executeQueryNow();
    dom.inputEl.focus();
}

async function executeQueryNow() {
    const trimmed = state.query.trim();
    if (!trimmed) {
        renderEmptyAndPopular();
        return;
    }

    abortPendingRequests();
    const seq = state.requestSeq;
    const controller = new AbortController();
    state.activeController = controller;
    state.loading = true;
    state.error = null;

    if (trimmed.length === 1) {
        await runSuggestRequest(trimmed, seq, controller);
    } else {
        await runFullSearchRequest(trimmed, seq, controller);
    }
}

function runLocalRussianSearch(trimmed, isSuggest = false) {
    const queryTokens = extractQueryTokens(trimmed);
    const items = Array.isArray(state.catalogItems) ? state.catalogItems : [];
    const matchedAll = [];

    for (const rawItem of items) {
        if (isSuggest && rawItem.isAvailable === false) continue;
        const loc = localizeMenuItem(rawItem, "ru");
        const nameNorm = normalizePlainText(loc.name || "");
        const catNorm = normalizePlainText(loc.categoryName || "");
        const descNorm = normalizePlainText(loc.description || "");
        const extraBlob = normalizePlainText(getDishRussianSearchText(rawItem));
        const combined = `${nameNorm} ${catNorm} ${descNorm} ${extraBlob}`;
        if (queryTokens.length > 0 && !queryTokens.every((tok) => combined.includes(tok))) {
            continue;
        }
        let score = 0;
        for (const tok of queryTokens) {
            if (nameNorm.startsWith(tok)) score += 120;
            else if (nameNorm.includes(tok)) score += 80;
            if (extraBlob.includes(tok)) score += 40;
            if (catNorm.includes(tok)) score += 25;
            if (descNorm.includes(tok)) score += 15;
        }
        matchedAll.push({ rawItem, loc, score });
    }

    if (isSuggest) {
        return matchedAll
            .sort((a, b) => b.score - a.score || (b.rawItem.isFeatured ? 1 : 0) - (a.rawItem.isFeatured ? 1 : 0))
            .slice(0, 6)
            .map((x) => ({
                id: x.loc.id,
                slug: x.loc.slug,
                name: x.loc.name,
                categoryName: x.loc.categoryName,
                price: x.loc.price,
                currencySymbol: x.loc.currencySymbol || "$"
            }));
    }

    const facetCounts = new Map();
    for (const m of matchedAll) {
        const catId = Number(m.rawItem.categoryId || 0);
        if (catId > 0) facetCounts.set(catId, (facetCounts.get(catId) || 0) + 1);
    }

    const filtered = matchedAll.filter(({ rawItem }) => {
        if (state.category && String(rawItem.categoryId) !== state.category) return false;
        if (state.vegetarian && !rawItem.isVegetarian) return false;
        if (state.spicy && !rawItem.isSpicy) return false;
        if (state.glutenFree && !rawItem.isGlutenFree) return false;
        return true;
    });

    filtered.sort((a, b) => {
        if (state.sort === "priceAsc") return Number(a.rawItem.price || 0) - Number(b.rawItem.price || 0);
        if (state.sort === "priceDesc") return Number(b.rawItem.price || 0) - Number(a.rawItem.price || 0);
        if (state.sort === "fastest") return Number(a.rawItem.prepMinutes || 99) - Number(b.rawItem.prepMinutes || 99);
        return b.score - a.score;
    });

    const categories = (state.catalogCategories || []).map((c) => ({
        id: c.id,
        name: localizeCategoryName(c, c.name || "", "ru"),
        count: facetCounts.get(Number(c.id)) || 0
    }));

    const suggestions = filtered.length === 0
        ? items
            .filter((x) => x.isAvailable !== false)
            .sort((a, b) => (b.isFeatured ? 1 : 0) - (a.isFeatured ? 1 : 0))
            .slice(0, 5)
            .map((x) => localizeMenuItem(x, "ru"))
        : [];

    return {
        total: filtered.length,
        items: filtered.slice(0, MAX_RESULTS_TAKE).map((x) => x.loc),
        categories,
        suggestions
    };
}

async function runSuggestRequest(trimmed, seq, controller) {
    hideResultContainers();
    dom.hintBannerEl.textContent = t("search.minCharsHint");
    dom.hintBannerEl.hidden = false;
    dom.skeletonEl.hidden = false;

    try {
        if (getLang() === "ru" && /[а-яё]/i.test(trimmed)) {
            await ensureCatalogMetadata();
            if (seq !== state.requestSeq) return;
            state.loading = false;
            state.mode = "suggest";
            state.typeaheadItems = runLocalRussianSearch(trimmed, true);
            renderSuggestResults(trimmed, state.typeaheadItems);
            return;
        }

        const url = `/api/search/suggest?q=${encodeURIComponent(trimmed)}`;
        const data = await apiFetch(url, { signal: controller.signal });
        if (seq !== state.requestSeq) return;

        const curLang = getLang();
        state.loading = false;
        state.mode = "suggest";
        state.typeaheadItems = Array.isArray(data?.items)
            ? data.items.slice(0, 6).map((x) => localizeMenuItem(x, curLang))
            : [];
        renderSuggestResults(trimmed, state.typeaheadItems);
    } catch (err) {
        if (err?.name === "AbortError" || seq !== state.requestSeq) return;
        state.loading = false;
        renderErrorState(err?.message || t("search.errorTitle"));
    }
}

function renderSuggestResults(trimmed, items) {
    hideResultContainers();
    dom.hintBannerEl.textContent = t("search.minCharsHint");
    dom.hintBannerEl.hidden = false;
    syncFilterControls();

    if (!items.length) {
        renderEmptyAndPopular();
        dom.hintBannerEl.hidden = false;
        dom.hintBannerEl.textContent = t("search.minCharsHint");
        return;
    }

    const queryTokens = extractQueryTokens(trimmed);
    const activeNodes = [];
    const optionsList = [];

    for (let i = 0; i < items.length; i++) {
        const item = items[i];
        const entry = getOrCreateTypeaheadRow(item.id);
        entry.currentItem = item;
        entry.rowEl.dataset.idx = String(i);
        setNodeHighlightedText(entry.nameEl, item.name, queryTokens);
        entry.catEl.textContent = item.categoryName || "";
        entry.priceEl.textContent = formatDishPrice(item.price, item.currencySymbol);
        entry.rowEl.classList.remove("is-active");
        entry.rowEl.setAttribute("aria-selected", "false");
        activeNodes.push(entry.rowEl);
        optionsList.push({
            kind: "suggest",
            id: entry.rowEl.id,
            el: entry.rowEl,
            item
        });
    }

    dom.statusTextEl.textContent = t("search.typeaheadTitle");
    dom.statusRowEl.hidden = false;
    dom.listboxEl.replaceChildren(...activeNodes);
    dom.listboxEl.hidden = false;
    dom.inputEl.setAttribute("aria-expanded", "true");

    state.renderedOptions = optionsList;
    setActiveOptionIndex(0, { scrollIntoView: false });
}

function getOrCreateTypeaheadRow(itemId) {
    const key = Number(itemId);
    if (dom.typeaheadPool.has(key)) {
        return dom.typeaheadPool.get(key);
    }

    const rowEl = document.createElement("div");
    rowEl.className = "search-typeahead-row";
    rowEl.id = `search-suggest-opt-${key}`;
    rowEl.setAttribute("role", "option");
    rowEl.setAttribute("aria-selected", "false");

    const leftEl = document.createElement("div");
    leftEl.className = "search-typeahead-left";
    const nameEl = document.createElement("div");
    nameEl.className = "search-typeahead-name";
    const catEl = document.createElement("div");
    catEl.className = "search-typeahead-cat";
    leftEl.append(nameEl, catEl);

    const priceEl = document.createElement("div");
    priceEl.className = "search-result-price";

    rowEl.append(leftEl, priceEl);

    const entry = { rowEl, nameEl, catEl, priceEl, currentItem: null };

    rowEl.addEventListener("pointerenter", () => {
        const idx = Number(rowEl.dataset.idx);
        if (Number.isInteger(idx)) {
            setActiveOptionIndex(idx, { scrollIntoView: false });
        }
    });

    rowEl.addEventListener("click", () => {
        if (entry.currentItem) {
            runChipQuery(entry.currentItem.name);
        }
    });

    dom.typeaheadPool.set(key, entry);
    return entry;
}

async function runFullSearchRequest(trimmed, seq, controller) {
    hideResultContainers();
    dom.statusRowEl.hidden = false;
    dom.statusTextEl.textContent = t("search.loading");
    dom.skeletonEl.hidden = false;
    syncFilterControls();

    const curLang = getLang();
    if (curLang === "ru" && /[а-яё]/i.test(trimmed)) {
        try {
            await ensureCatalogMetadata();
            if (seq !== state.requestSeq) return;
            const localData = runLocalRussianSearch(trimmed, false);
            state.loading = false;
            state.results = localData.items;
            state.total = localData.total;
            state.suggestions = localData.suggestions;
            state.facetCategories = localData.categories;

            if (state.results.length === 0) {
                state.mode = "zero";
                renderZeroMatchState(trimmed, state.suggestions);
            } else {
                state.mode = "results";
                renderSearchResults(trimmed, state.results, state.total);
            }
            renderCategoryChips();
        } catch (err) {
            if (seq !== state.requestSeq) return;
            state.loading = false;
            renderErrorState(err?.message || t("search.errorTitle"));
        }
        return;
    }

    const params = new URLSearchParams();
    params.set("q", trimmed);
    params.set("sort", state.sort);
    params.set("take", String(MAX_RESULTS_TAKE));
    if (state.category) params.set("category", state.category);
    if (state.vegetarian) params.set("vegetarian", "true");
    if (state.spicy) params.set("spicy", "true");
    if (state.glutenFree) params.set("glutenFree", "true");

    try {
        const [data] = await Promise.all([
            apiFetch(`/api/search?${params.toString()}`, { signal: controller.signal }),
            ensureCatalogMetadata()
        ]);
        if (seq !== state.requestSeq) return;

        state.loading = false;
        state.results = Array.isArray(data?.items)
            ? data.items.slice(0, MAX_RESULTS_TAKE).map((x) => localizeMenuItem(x, curLang))
            : [];
        state.total = Number(data?.total || 0);
        state.suggestions = Array.isArray(data?.suggestions)
            ? data.suggestions.slice(0, 5).map((x) => localizeMenuItem(x, curLang))
            : [];
        state.facetCategories = Array.isArray(data?.categories) ? data.categories : [];

        if (state.results.length === 0) {
            state.mode = "zero";
            renderZeroMatchState(trimmed, state.suggestions);
        } else {
            state.mode = "results";
            renderSearchResults(trimmed, state.results, state.total);
        }
        renderCategoryChips();
    } catch (err) {
        if (err?.name === "AbortError" || seq !== state.requestSeq) return;
        state.loading = false;
        renderErrorState(err?.message || t("search.errorTitle"));
    }
}

function renderSearchResults(trimmed, items, total) {
    hideResultContainers();
    syncFilterControls();

    dom.statusTextEl.textContent = total === 1
        ? formatMessage("search.singleResultCount", { query: trimmed })
        : formatMessage("search.resultsCount", { count: total, query: trimmed });
    dom.statusRowEl.hidden = false;

    const queryTokens = extractQueryTokens(trimmed);
    const activeNodes = [];
    const optionsList = [];

    if (window.gsap) {
        const previousRows = Array.from(dom.listboxEl.children);
        if (previousRows.length > 0) {
            window.gsap.killTweensOf(previousRows);
        }
    }

    for (let i = 0; i < items.length; i++) {
        const item = items[i];
        const entry = getOrCreateResultRow(item.id);
        updateResultRowEntry(entry, item, queryTokens, i);
        activeNodes.push(entry.rowEl);
        optionsList.push({
            kind: "result",
            id: entry.rowEl.id,
            el: entry.rowEl,
            item
        });
    }

    dom.listboxEl.replaceChildren(...activeNodes);
    dom.listboxEl.hidden = false;
    dom.inputEl.setAttribute("aria-expanded", "true");

    state.renderedOptions = optionsList;
    setActiveOptionIndex(0, { scrollIntoView: false });

    animateResultRows(activeNodes);
}

function animateResultRows(rows) {
    if (!rows || rows.length === 0) return;

    if (window.gsap && !prefersReducedMotion()) {
        window.gsap.killTweensOf(rows);
        window.gsap.fromTo(
            rows,
            { opacity: 0, y: 12 },
            {
                opacity: 1,
                y: 0,
                duration: 0.24,
                stagger: 0.03,
                ease: "power2.out",
                clearProps: "transform,opacity"
            }
        );
    } else {
        for (const row of rows) {
            row.style.opacity = "";
            row.style.transform = "";
        }
    }
}

function getOrCreateResultRow(itemId) {
    const key = Number(itemId);
    if (dom.rowPool.has(key)) {
        return dom.rowPool.get(key);
    }

    const rowEl = document.createElement("div");
    rowEl.className = "search-result-row";
    rowEl.id = `search-result-opt-${key}`;
    rowEl.setAttribute("role", "option");
    rowEl.setAttribute("aria-selected", "false");

    const thumbWrapEl = document.createElement("div");
    thumbWrapEl.className = "search-result-thumb-wrap";

    const imgEl = document.createElement("img");
    imgEl.className = "search-result-thumb";
    imgEl.width = 68;
    imgEl.height = 68;
    imgEl.loading = "lazy";

    const thumbPlaceholderEl = document.createElement("div");
    thumbPlaceholderEl.className = "search-result-thumb-placeholder";
    thumbPlaceholderEl.hidden = true;
    const thumbPlaceholderTextEl = document.createElement("span");
    thumbPlaceholderTextEl.className = "search-result-thumb-placeholder-text";
    thumbPlaceholderEl.appendChild(thumbPlaceholderTextEl);

    imgEl.addEventListener("error", () => {
        imgEl.hidden = true;
        thumbPlaceholderEl.hidden = false;
    });

    thumbWrapEl.append(imgEl, thumbPlaceholderEl);

    const infoEl = document.createElement("div");
    infoEl.className = "search-result-info";

    const topEl = document.createElement("div");
    topEl.className = "search-result-top";
    const nameEl = document.createElement("h3");
    nameEl.className = "search-result-name";
    const soldOutEl = document.createElement("span");
    soldOutEl.className = "search-soldout-pill";
    soldOutEl.hidden = true;
    topEl.append(nameEl, soldOutEl);

    const metaEl = document.createElement("div");
    metaEl.className = "search-result-meta";
    const catEl = document.createElement("span");
    catEl.className = "search-result-cat";
    const prepEl = document.createElement("span");
    prepEl.className = "search-result-prep";
    const prepIcon = createSvgFromMarkup(SVG.clock);
    const prepTextEl = document.createElement("span");
    if (prepIcon) prepEl.appendChild(prepIcon);
    prepEl.appendChild(prepTextEl);
    const dietsEl = document.createElement("span");
    dietsEl.className = "search-result-diets";
    metaEl.append(catEl, prepEl, dietsEl);

    const descEl = document.createElement("p");
    descEl.className = "search-result-desc";

    infoEl.append(topEl, metaEl, descEl);

    const actionsEl = document.createElement("div");
    actionsEl.className = "search-result-actions";
    const priceEl = document.createElement("span");
    priceEl.className = "search-result-price";
    const addBtnEl = document.createElement("button");
    addBtnEl.type = "button";
    addBtnEl.className = "search-add-btn";
    actionsEl.append(priceEl, addBtnEl);

    rowEl.append(thumbWrapEl, infoEl, actionsEl);

    const entry = {
        rowEl,
        thumbWrapEl,
        imgEl,
        thumbPlaceholderEl,
        thumbPlaceholderTextEl,
        nameEl,
        soldOutEl,
        catEl,
        prepEl,
        prepTextEl,
        dietsEl,
        descEl,
        priceEl,
        addBtnEl,
        currentItem: null
    };

    // No layout reads inside pointerenter (pure index update)
    rowEl.addEventListener("pointerenter", () => {
        const idx = Number(rowEl.dataset.idx);
        if (Number.isInteger(idx)) {
            setActiveOptionIndex(idx, { scrollIntoView: false });
        }
    });

    addBtnEl.addEventListener("click", (e) => {
        e.stopPropagation();
        if (entry.currentItem) {
            const visualSource = entry.imgEl.hidden ? entry.thumbPlaceholderEl : entry.imgEl;
            handleAddDish(entry.currentItem, visualSource);
        }
    });

    rowEl.addEventListener("click", () => {
        if (entry.currentItem) {
            handleOpenDishInMenu(entry.currentItem);
        }
    });

    dom.rowPool.set(key, entry);
    return entry;
}

function updateResultRowEntry(entry, item, queryTokens, index) {
    entry.currentItem = item;
    entry.rowEl.dataset.idx = String(index);
    entry.rowEl.dataset.menuItemId = String(item.id);
    entry.rowEl.classList.toggle("is-soldout", !item.isAvailable);
    entry.rowEl.classList.remove("is-active");
    entry.rowEl.setAttribute("aria-selected", "false");

    const nextSrc = resolveDishImageUrl(item);
    entry.thumbPlaceholderTextEl.textContent = item.name || "BRASA";
    if (nextSrc) {
        if (entry.imgEl.getAttribute("src") !== nextSrc) {
            entry.imgEl.setAttribute("src", nextSrc);
        }
        entry.imgEl.alt = item.name || "";
        entry.imgEl.hidden = false;
        entry.thumbPlaceholderEl.hidden = true;
    } else {
        entry.imgEl.removeAttribute("src");
        entry.imgEl.alt = "";
        entry.imgEl.hidden = true;
        entry.thumbPlaceholderEl.hidden = false;
    }

    setNodeHighlightedText(entry.nameEl, item.name, queryTokens);

    if (item.isAvailable) {
        entry.soldOutEl.hidden = true;
    } else {
        entry.soldOutEl.textContent = t("search.unavailable");
        entry.soldOutEl.hidden = false;
    }

    setNodeHighlightedText(entry.catEl, item.categoryName, queryTokens);

    if (Number(item.prepMinutes) > 0) {
        entry.prepEl.hidden = false;
        entry.prepTextEl.textContent = `${item.prepMinutes} ${t("search.minSuffix")}`;
    } else {
        entry.prepEl.hidden = true;
    }

    renderDietBadgesInto(entry.dietsEl, item.dietTags, queryTokens, item);

    if (item.description) {
        entry.descEl.hidden = false;
        setNodeHighlightedText(entry.descEl, item.description, queryTokens);
    } else {
        entry.descEl.hidden = true;
        entry.descEl.replaceChildren();
    }

    entry.priceEl.textContent = formatDishPrice(item.price, item.currencySymbol);
    entry.addBtnEl.textContent = item.isAvailable ? t("search.addBtn") : t("search.unavailable");
    entry.addBtnEl.disabled = !item.isAvailable;
}

function renderDietBadgesInto(host, dietTags, queryTokens, itemOrDish = null) {
    if (!host) return;
    const effective = getEffectiveDietState(itemOrDish, dietTags).dietTags;
    if (!Array.isArray(effective) || effective.length === 0) {
        host.hidden = true;
        host.replaceChildren();
        return;
    }

    const frag = document.createDocumentFragment();
    for (const rawTag of effective) {
        const norm = String(rawTag || "").toLowerCase();
        let iconMarkup = DIET_SVG_ICONS.gf;
        let labelText = rawTag;
        let variantClass = "is-gf";
        if (norm === "vegetarian") {
            iconMarkup = DIET_SVG_ICONS.veg;
            labelText = t("search.dietVeg");
            variantClass = "is-veg";
        } else if (norm === "spicy") {
            iconMarkup = DIET_SVG_ICONS.spicy;
            labelText = t("search.dietSpicy");
            variantClass = "is-spicy";
        } else if (norm === "glutenfree") {
            iconMarkup = DIET_SVG_ICONS.gf;
            labelText = t("search.dietGf");
            variantClass = "is-gf";
        }

        const badge = document.createElement("span");
        badge.className = `search-diet-badge ${variantClass}`;
        const iconEl = createSvgFromMarkup(iconMarkup);
        if (iconEl) badge.appendChild(iconEl);
        const textSpan = document.createElement("span");
        setNodeHighlightedText(textSpan, labelText, queryTokens);
        badge.appendChild(textSpan);
        frag.appendChild(badge);
    }

    host.hidden = false;
    host.replaceChildren(frag);
}

function renderZeroMatchState(trimmed, suggestions) {
    hideResultContainers();
    syncFilterControls();

    dom.statusTextEl.textContent = formatMessage("search.resultsCount", { count: 0, query: trimmed });
    dom.statusRowEl.hidden = false;

    dom.stateTitleEl.textContent = formatMessage("search.emptyTitle", { query: trimmed });
    dom.stateSubtitleEl.textContent = t("search.emptySubtitle");
    dom.retryBtn.hidden = true;
    dom.stateBoxEl.hidden = false;

    if (Array.isArray(suggestions) && suggestions.length > 0) {
        const frag = document.createDocumentFragment();
        const optionsList = [];

        suggestions.forEach((dish, i) => {
            const rowEl = document.createElement("div");
            rowEl.className = `search-result-row${dish.isAvailable ? "" : " is-soldout"}`;
            rowEl.id = `search-fallback-opt-${dish.id}`;
            rowEl.setAttribute("role", "option");
            rowEl.setAttribute("aria-selected", "false");
            rowEl.dataset.idx = String(i);

            const thumbWrapEl = document.createElement("div");
            thumbWrapEl.className = "search-result-thumb-wrap";
            const imgEl = document.createElement("img");
            imgEl.className = "search-result-thumb";
            imgEl.width = 68;
            imgEl.height = 68;
            imgEl.loading = "lazy";
            const thumbPlaceholderEl = document.createElement("div");
            thumbPlaceholderEl.className = "search-result-thumb-placeholder";
            const thumbPlaceholderTextEl = document.createElement("span");
            thumbPlaceholderTextEl.className = "search-result-thumb-placeholder-text";
            thumbPlaceholderTextEl.textContent = dish.name || "BRASA";
            thumbPlaceholderEl.appendChild(thumbPlaceholderTextEl);

            const sugSrc = resolveDishImageUrl(dish);
            if (sugSrc) {
                imgEl.src = sugSrc;
                imgEl.alt = dish.name || "";
                imgEl.hidden = false;
                thumbPlaceholderEl.hidden = true;
                imgEl.addEventListener("error", () => {
                    imgEl.hidden = true;
                    thumbPlaceholderEl.hidden = false;
                }, { once: true });
            } else {
                imgEl.hidden = true;
                thumbPlaceholderEl.hidden = false;
            }
            thumbWrapEl.append(imgEl, thumbPlaceholderEl);

            const infoEl = document.createElement("div");
            infoEl.className = "search-result-info";

            const topEl = document.createElement("div");
            topEl.className = "search-result-top";
            const nameEl = document.createElement("h3");
            nameEl.className = "search-result-name";
            nameEl.textContent = dish.name || "";
            topEl.appendChild(nameEl);

            const metaEl = document.createElement("div");
            metaEl.className = "search-result-meta";
            const catEl = document.createElement("span");
            catEl.className = "search-result-cat";
            catEl.textContent = dish.categoryName || "";
            const dietsEl = document.createElement("span");
            dietsEl.className = "search-result-diets";
            renderDietBadgesInto(dietsEl, dish.dietTags, [], dish);
            metaEl.append(catEl, dietsEl);

            infoEl.append(topEl, metaEl);

            const actionsEl = document.createElement("div");
            actionsEl.className = "search-result-actions";
            const priceEl = document.createElement("span");
            priceEl.className = "search-result-price";
            priceEl.textContent = formatDishPrice(dish.price, dish.currencySymbol);
            const addBtnEl = document.createElement("button");
            addBtnEl.type = "button";
            addBtnEl.className = "search-add-btn";
            addBtnEl.textContent = dish.isAvailable ? t("search.addBtn") : t("search.unavailable");
            addBtnEl.disabled = !dish.isAvailable;
            actionsEl.append(priceEl, addBtnEl);

            rowEl.append(thumbWrapEl, infoEl, actionsEl);

            rowEl.addEventListener("pointerenter", () => {
                setActiveOptionIndex(i, { scrollIntoView: false });
            });
            addBtnEl.addEventListener("click", (e) => {
                e.stopPropagation();
                handleAddDish(dish, sugSrc ? imgEl : thumbPlaceholderEl);
            });
            rowEl.addEventListener("click", () => {
                handleOpenDishInMenu(dish);
            });

            frag.appendChild(rowEl);
            optionsList.push({
                kind: "suggestion",
                id: rowEl.id,
                el: rowEl,
                item: dish
            });
        });

        dom.suggestionsWrap.replaceChildren(frag);
        dom.suggestionsSection.hidden = false;
        dom.inputEl.setAttribute("aria-expanded", "true");
        state.renderedOptions = optionsList;
        setActiveOptionIndex(0, { scrollIntoView: false });
    }
}

function renderErrorState(message) {
    hideResultContainers();
    syncFilterControls();
    dom.stateTitleEl.textContent = t("search.errorTitle");
    dom.stateSubtitleEl.textContent = String(message || "");
    dom.retryBtn.hidden = false;
    dom.stateBoxEl.hidden = false;
}

function setActiveOptionIndex(nextIndex, { scrollIntoView = false } = {}) {
    const prev = state.renderedOptions[state.activeIndex];
    if (prev) {
        prev.el.classList.remove("is-active");
        prev.el.setAttribute("aria-selected", "false");
    }

    if (nextIndex < 0 || nextIndex >= state.renderedOptions.length) {
        state.activeIndex = -1;
        dom.inputEl.removeAttribute("aria-activedescendant");
        return;
    }

    state.activeIndex = nextIndex;
    const current = state.renderedOptions[nextIndex];
    current.el.classList.add("is-active");
    current.el.setAttribute("aria-selected", "true");
    dom.inputEl.setAttribute("aria-activedescendant", current.id);

    if (scrollIntoView) {
        current.el.scrollIntoView({ block: "nearest" });
    }
}

function activateOption(option) {
    if (!option || !option.item) return;
    if (option.kind === "suggest") {
        runChipQuery(option.item.name);
        return;
    }
    handleOpenDishInMenu(option.item);
}

async function handleAddDish(dish, sourceImgEl) {
    if (!dish || !dish.id || !dish.isAvailable) return;

    state.didInteractThisSession = true;
    saveRecentSearch(state.query);

    await ensureCatalogMetadata();
    const catalogItem = state.catalogById.get(Number(dish.id));
    const optionKind = catalogItem?.applicableOptionKind || "";

    if (optionKind === "Meat" || optionKind === "Pizza") {
        closeSearch({ restoreFocus: false });
        openItemModal(dish.id);
        return;
    }

    await addToCart(
        {
            menuItemId: dish.id,
            quantity: 1,
            donenessOptionId: null,
            sideOptionId: null,
            addOnOptionIds: [],
            imageUrl: resolveDishImageUrl(dish) || resolveDishImageUrl(catalogItem),
            nameEn: catalogItem?.nameEn || dish.name || "",
            nameAz: catalogItem?.nameAz || dish.name || ""
        },
        sourceImgEl || null
    );
}

async function handleOpenDishInMenu(dish) {
    if (!dish || !dish.id) return;
    state.didInteractThisSession = true;
    saveRecentSearch(state.query);
    closeSearch({ restoreFocus: false });

    if (window.BrasaMenu && typeof window.BrasaMenu.focusDish === "function") {
        await window.BrasaMenu.focusDish(dish.id);
    } else {
        const card = document.querySelector(`[data-menu-card-id="${Number(dish.id)}"]`) || document.getElementById("menu");
        card?.scrollIntoView({ behavior: "smooth", block: "center" });
    }
}

function isTypingTarget(target) {
    if (!(target instanceof Element)) return false;
    const tag = target.tagName;
    if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return true;
    if (target.isContentEditable) return true;
    return Boolean(target.closest('[contenteditable=""], [contenteditable="true"]'));
}

function isBlockingOverlayOpen() {
    return Boolean(document.querySelector(".brasa-modal-backdrop.open, .acc-backdrop.open"));
}

function lockSearchPageScroll() {
    if (window.BrasaOverlays) return;
    window.BrasaLenis?.stop?.();
    const docEl = document.documentElement;
    if (docEl.dataset.accScrollLocked === "1" || docEl.dataset.searchScrollLocked === "1") return;
    const sbWidth = Math.max(0, window.innerWidth - docEl.clientWidth);
    docEl.dataset.searchPrevPaddingRight = document.body.style.paddingRight || "";
    docEl.dataset.searchScrollLocked = "1";
    if (sbWidth > 0) {
        document.body.style.paddingRight = `${sbWidth}px`;
    }
    docEl.style.overflow = "hidden";
}

function unlockSearchPageScroll() {
    if (window.BrasaOverlays) return;
    const docEl = document.documentElement;
    if (!document.querySelector(".acc-backdrop.open, .acc-drawer.open, .search-backdrop.open")) {
        if (docEl.dataset.searchScrollLocked === "1") {
            docEl.style.overflow = "";
            document.body.style.paddingRight = docEl.dataset.searchPrevPaddingRight || "";
            delete docEl.dataset.searchScrollLocked;
            delete docEl.dataset.searchPrevPaddingRight;
        }
    }
    if (!document.querySelector(".acc-backdrop.open, .acc-drawer.open, .brasa-modal-backdrop.open, .cart-drawer.open, .search-backdrop.open")) {
        window.BrasaLenis?.start?.();
    }
}

export function openSearch(query) {
    if (!state.initialized) initSearch();
    buildOverlayDom();

    if (!state.isOpen) {
        const active = document.activeElement;
        state.lastTriggerEl = active instanceof HTMLElement ? active : document.querySelector("[data-open-search]");
    }

    state.isOpen = true;
    state.didInteractThisSession = false;
    window.BrasaOverlays?.open("search", {
        element: dom.dialog,
        lockScroll: true,
        onEscape: () => closeSearch({ restoreFocus: true })
    });
    lockSearchPageScroll();

    dom.backdrop.classList.add("open");
    dom.backdrop.setAttribute("aria-hidden", "false");
    document.querySelectorAll("[data-open-search]").forEach((btn) => {
        btn.setAttribute("aria-expanded", "true");
    });

    applyLocalizedStaticTexts();
    syncFilterControls();
    ensureCatalogMetadata().then(() => {
        if (state.isOpen && state.query.trim().length === 0) {
            renderEmptyAndPopular();
        }
    });

    if (typeof query === "string" && query.trim().length > 0) {
        state.query = query.trim();
        dom.inputEl.value = state.query;
        dom.clearBtn.hidden = false;
        executeQueryNow();
    } else {
        state.query = dom.inputEl.value || "";
        dom.clearBtn.hidden = state.query.length === 0;
        if (state.query.trim().length === 0) {
            renderEmptyAndPopular();
        } else if (state.query.trim().length === 1) {
            executeQueryNow();
        } else if (state.renderedOptions.length === 0) {
            executeQueryNow();
        }
    }

    window.requestAnimationFrame(() => {
        dom.inputEl?.focus();
    });
}

export function closeSearch({ restoreFocus = true } = {}) {
    if (!state.isOpen) return;

    try {
        if (state.didInteractThisSession || (state.mode === "results" && state.query.trim().length >= 2)) {
            saveRecentSearch(state.query);
        }

        abortPendingRequests();
        if (window.gsap && dom.listboxEl) {
            window.gsap.killTweensOf(Array.from(dom.listboxEl.children));
        }

        state.isOpen = false;
        if (dom.backdrop) {
            dom.backdrop.classList.remove("open");
            dom.backdrop.setAttribute("aria-hidden", "true");
        }

        document.querySelectorAll("[data-open-search]").forEach((btn) => {
            btn.setAttribute("aria-expanded", "false");
        });
    } finally {
        window.BrasaOverlays?.close("search");
        unlockSearchPageScroll();

        if (restoreFocus && state.lastTriggerEl && state.lastTriggerEl.isConnected && typeof state.lastTriggerEl.focus === "function") {
            const targetToFocus = state.lastTriggerEl;
            window.requestAnimationFrame(() => {
                if (targetToFocus.isConnected) targetToFocus.focus();
            });
        }
    }
}

export function initSearch() {
    if (state.initialized) return;
    state.initialized = true;

    buildOverlayDom();

    document.addEventListener("click", (e) => {
        const trigger = e.target instanceof Element ? e.target.closest("[data-open-search]") : null;
        if (trigger) {
            e.preventDefault();
            state.lastTriggerEl = trigger;
            openSearch();
            return;
        }

        // If user clicks "View cart" inside a toast while Search overlay is open, dismiss Search cleanly
        if (state.isOpen && e.target instanceof Element && e.target.closest(".brasa-toast-action")) {
            closeSearch({ restoreFocus: false });
        }
    });

    document.addEventListener("keydown", (e) => {
        if (state.isOpen) {
            if (e.key === "Escape" && (!window.BrasaOverlays || window.BrasaOverlays.isTopmost("search"))) {
                e.preventDefault();
                closeSearch({ restoreFocus: true });
            }
            return;
        }

        const isCmdK = (e.metaKey || e.ctrlKey) && !e.altKey && e.code === "KeyK";
        if (isCmdK) {
            if (isTypingTarget(e.target) || isBlockingOverlayOpen()) return;
            e.preventDefault();
            openSearch();
            return;
        }

        const isSlash = !e.metaKey && !e.ctrlKey && !e.altKey && ((e.code === "Slash" && !e.shiftKey) || e.key === "/");
        if (isSlash) {
            if (isTypingTarget(e.target) || isBlockingOverlayOpen()) return;
            e.preventDefault();
            openSearch();
        }
    });

    window.addEventListener("brasa:lang", async () => {
        applyLocalizedStaticTexts();
        state.catalogLoadedLang = "";
        await ensureCatalogMetadata(true);

        const trimmed = state.query.trim();
        if (trimmed.length >= 2 || trimmed.length === 1) {
            if (state.isOpen) {
                executeQueryNow();
            } else {
                // Force fresh localized query on next open
                state.renderedOptions = [];
            }
        } else if (state.isOpen) {
            renderEmptyAndPopular();
        }
    });

    window.BrasaSearch = {
        initSearch,
        openSearch,
        closeSearch,
        isOpen: () => state.isOpen
    };
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initSearch);
} else {
    initSearch();
}
