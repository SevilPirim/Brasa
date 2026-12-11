// File: wwwroot/js/menu.js
import { initCart, addToCart, setUpsellCandidates, showToast } from "./cart.js";
import { initModal, openItemModal } from "./modal.js";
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

const menuState = {
    category: "",
    veg: false,
    spicy: false,
    gf: false,
    search: "",
    categories: [],
    items: [],
    allCatalogItems: [],
    loading: true,
    error: null
};

let fetchSeq = 0;
let searchDebounceId = null;

function app() {
    return window.BrasaApp;
}

function getLang() {
    return app()?.getLang?.() || "en";
}

function t(path) {
    return app().t(path);
}

function esc(value) {
    return app().escapeHtml(value);
}

async function apiFetch(url, options) {
    return app().apiFetch(url, options);
}

const SEARCH_ICON_SVG = `<svg class="menu-search-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/></svg>`;

function buildMenuQueryUrl(omitSearch = false) {
    const params = new URLSearchParams();
    if (menuState.category) params.set("category", menuState.category);
    if (menuState.veg) params.set("veg", "true");
    if (menuState.spicy) params.set("spicy", "true");
    if (menuState.gf) params.set("gf", "true");
    if (!omitSearch && menuState.search.trim()) params.set("search", menuState.search.trim());
    const qs = params.toString();
    return qs ? `/api/menu?${qs}` : "/api/menu";
}

function hasActiveFilters() {
    return Boolean(menuState.category || menuState.veg || menuState.spicy || menuState.gf || menuState.search.trim());
}

async function fetchMenu() {
    const seq = ++fetchSeq;
    menuState.loading = menuState.items.length === 0;
    menuState.error = null;
    if (menuState.loading) renderMenuUi();

    const rawSearch = menuState.search.trim();
    const useClientRuSearch = getLang() === "ru" && /[а-яё]/i.test(rawSearch);

    try {
        const data = await apiFetch(buildMenuQueryUrl(useClientRuSearch));
        if (seq !== fetchSeq) return;

        let sanitizedItems = (data.items || []).map(sanitizeMenuItemDiet);
        const rawCategories = data.categories || [];

        if (!hasActiveFilters()) {
            menuState.allCatalogItems = sanitizedItems;
            setUpsellCandidates(sanitizedItems);
        }

        if (useClientRuSearch) {
            const tokens = rawSearch.toLowerCase().split(/\s+/).filter(Boolean);
            sanitizedItems = sanitizedItems.filter((item) => {
                const ruBlob = getDishRussianSearchText(item);
                const fullBlob = `${ruBlob} ${String(item.name || "").toLowerCase()} ${String(item.description || "").toLowerCase()}`;
                return tokens.every((tok) => fullBlob.includes(tok));
            });
        }

        const countSource = menuState.allCatalogItems.length > 0 ? menuState.allCatalogItems : sanitizedItems;
        menuState.categories = !hasActiveFilters()
            ? recalculateCategoryCounts(rawCategories, countSource)
            : (menuState.allCatalogItems.length > 0 ? recalculateCategoryCounts(rawCategories, menuState.allCatalogItems) : rawCategories);
        menuState.items = sanitizedItems;
        menuState.loading = false;

        renderMenuUi();
    } catch (err) {
        if (seq !== fetchSeq) return;
        menuState.loading = false;
        menuState.error = err.message || t("common.errorGeneric");
        renderMenuUi();
    }
}

function ensureMenuShell(root) {
    if (root.querySelector("[data-menu-toolbar]")) return;

    root.innerHTML = `
        <div class="menu-toolbar" data-menu-toolbar>
            <div class="menu-tabs-scroll" role="tablist" data-menu-tabs></div>
            <div class="menu-controls-row">
                <div class="menu-diet-chips" data-menu-diet></div>
                <div class="menu-search-wrap">
                    ${SEARCH_ICON_SVG}
                    <input type="search"
                           class="menu-search-input"
                           maxlength="100"
                           data-menu-search
                           aria-label="${esc(t("menu.searchPlaceholder"))}"
                           placeholder="${esc(t("menu.searchPlaceholder"))}" />
                </div>
            </div>
        </div>
        <div data-menu-grid-host></div>
    `;

    const searchInput = root.querySelector("[data-menu-search]");
    searchInput.addEventListener("input", () => {
        menuState.search = searchInput.value;
        if (searchDebounceId) window.clearTimeout(searchDebounceId);
        searchDebounceId = window.setTimeout(() => {
            fetchMenu();
        }, 220);
    });
}

function renderDietBadgesHtml(item) {
    const diet = getEffectiveDietState(item);
    const badges = [];
    if (diet.isVegetarian) {
        badges.push(`<span class="menu-badge menu-badge-veg">${DIET_SVG_ICONS.veg}<span>${esc(t("menu.veg"))}</span></span>`);
    }
    if (diet.isSpicy) {
        badges.push(`<span class="menu-badge menu-badge-fire">${DIET_SVG_ICONS.spicy}<span>${esc(t("menu.spicy"))}</span></span>`);
    }
    if (diet.isGlutenFree) {
        badges.push(`<span class="menu-badge menu-badge-gf">${DIET_SVG_ICONS.gf}<span>${esc(t("menu.gf"))}</span></span>`);
    }
    return badges.join("");
}

function renderCardPlaceholderHtml(itemName, isHidden = false) {
    return `
        <div class="menu-card-placeholder" ${isHidden ? "hidden" : ""}>
            <span class="menu-card-placeholder-kicker">BRASA</span>
            <span class="menu-card-placeholder-title">${esc(itemName)}</span>
        </div>
    `;
}

function renderMenuUi() {
    const root = document.getElementById("menu-root");
    if (!root) return;

    ensureMenuShell(root);

    const searchInput = root.querySelector("[data-menu-search]");
    if (searchInput) {
        searchInput.placeholder = t("menu.searchPlaceholder");
        searchInput.setAttribute("aria-label", t("menu.searchPlaceholder"));
        if (searchInput.value !== menuState.search) {
            searchInput.value = menuState.search;
        }
    }

    const totalCount = menuState.categories.reduce((sum, c) => sum + Number(c.itemCount || 0), 0);
    const tabsHost = root.querySelector("[data-menu-tabs]");
    if (tabsHost) {
        const tabsHtml = [
            `<button type="button" role="tab" class="menu-cat-tab ${menuState.category === "" ? "active" : ""}" data-cat-slug="">
                <span>${esc(t("menu.allCategories"))}</span>
                <span class="menu-cat-count">${esc(totalCount)}</span>
            </button>`,
            ...menuState.categories.map((cat) => `
                <button type="button" role="tab" class="menu-cat-tab ${menuState.category === cat.slug ? "active" : ""}" data-cat-slug="${esc(cat.slug)}">
                    <span>${esc(localizeCategoryName(cat, cat.name, getLang()))}</span>
                    <span class="menu-cat-count">${esc(cat.itemCount)}</span>
                </button>
            `)
        ].join("");
        tabsHost.innerHTML = tabsHtml;

        tabsHost.querySelectorAll("[data-cat-slug]").forEach((btn) => {
            btn.addEventListener("click", () => {
                menuState.category = btn.dataset.catSlug || "";
                renderMenuUi();
                fetchMenu();
            });
        });
    }

    const dietHost = root.querySelector("[data-menu-diet]");
    if (dietHost) {
        const dietSpecs = [
            { key: "veg", label: t("menu.veg"), icon: DIET_SVG_ICONS.veg, active: menuState.veg },
            { key: "spicy", label: t("menu.spicy"), icon: DIET_SVG_ICONS.spicy, active: menuState.spicy },
            { key: "gf", label: t("menu.gf"), icon: DIET_SVG_ICONS.gf, active: menuState.gf }
        ];
        dietHost.innerHTML = dietSpecs.map((d) => `
            <button type="button"
                    class="diet-chip ${d.active ? "active" : ""}"
                    aria-pressed="${d.active ? "true" : "false"}"
                    data-diet-key="${d.key}">
                ${d.icon}
                <span>${esc(d.label)}</span>
            </button>
        `).join("");

        dietHost.querySelectorAll("[data-diet-key]").forEach((btn) => {
            btn.addEventListener("click", () => {
                const key = btn.dataset.dietKey;
                menuState[key] = !menuState[key];
                renderMenuUi();
                fetchMenu();
            });
        });
    }

    const gridHost = root.querySelector("[data-menu-grid-host]");
    if (!gridHost) return;

    if (menuState.loading) {
        gridHost.innerHTML = `<p style="color:var(--text-paper-muted);">${esc(t("menu.loading"))}</p>`;
        return;
    }

    if (menuState.error) {
        gridHost.innerHTML = `<div class="menu-empty">${esc(menuState.error)}</div>`;
        return;
    }

    if (menuState.items.length === 0) {
        gridHost.innerHTML = `
            <div class="menu-empty">
                <p style="margin:0 0 0.85rem;">${esc(t("menu.empty"))}</p>
                <button type="button" class="btn btn-outline-paper btn-sm" data-clear-menu-filters>
                    ${esc(t("menu.clearFilters"))}
                </button>
            </div>
        `;
        gridHost.querySelector("[data-clear-menu-filters]")?.addEventListener("click", () => {
            menuState.category = "";
            menuState.veg = false;
            menuState.spicy = false;
            menuState.gf = false;
            menuState.search = "";
            renderMenuUi();
            fetchMenu();
        });
        return;
    }

    gridHost.innerHTML = `
        <div class="menu-grid">
            ${menuState.items.map((item) => {
                const locItem = localizeMenuItem(item, getLang());
                const requiresModal = item.applicableOptionKind === "Meat" || item.applicableOptionKind === "Pizza";
                const imgUrl = resolveDishImageUrl(item);
                const badgesHtml = renderDietBadgesHtml(item);
                const mediaHtml = imgUrl
                    ? `<img class="menu-card-img" src="${esc(imgUrl)}" alt="${esc(locItem.name)}" loading="lazy" />${renderCardPlaceholderHtml(locItem.name, true)}`
                    : renderCardPlaceholderHtml(locItem.name, false);

                return `
                <article class="menu-card ${item.isAvailable ? "" : "sold-out"}" data-menu-card-id="${item.id}">
                    <div class="menu-card-media" data-open-item="${item.id}">
                        ${mediaHtml}
                        ${item.prepMinutes > 0 ? `<span class="menu-card-prep">~${esc(item.prepMinutes)} ${esc(t("menu.prepTime"))}</span>` : ""}
                    </div>
                    <div class="menu-card-body">
                        <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;">
                            <span class="menu-card-cat">${esc(locItem.categoryName)}</span>
                            ${item.hasOptions ? `<span style="font-size:0.7rem;color:var(--text-paper-muted);font-weight:600;">${esc(t("menu.optionsBadge"))}</span>` : ""}
                        </div>
                        <div class="menu-card-head">
                            <h3 class="menu-card-title" data-open-item="${item.id}">${esc(locItem.name)}</h3>
                            <span class="menu-card-price">${esc(item.formattedPrice)}</span>
                        </div>
                        ${badgesHtml ? `<div class="menu-card-badges">${badgesHtml}</div>` : ""}
                        <p class="menu-card-desc">${esc(locItem.description)}</p>
                        <div class="menu-card-footer">
                            <button type="button"
                                    class="menu-card-action"
                                    data-add-item-id="${item.id}"
                                    ${!item.isAvailable ? "disabled" : ""}>
                                ${!item.isAvailable
                                    ? esc(t("menu.soldOut"))
                                    : requiresModal
                                        ? esc(t("menu.customize"))
                                        : esc(t("menu.quickAdd"))}
                            </button>
                        </div>
                    </div>
                </article>
            `;
            }).join("")}
        </div>
    `;

    gridHost.querySelectorAll(".menu-card-media img").forEach((imgEl) => {
        imgEl.addEventListener("error", () => {
            imgEl.hidden = true;
            const ph = imgEl.parentElement?.querySelector(".menu-card-placeholder");
            if (ph) ph.hidden = false;
        }, { once: true });
    });

    gridHost.querySelectorAll("[data-open-item]").forEach((el) => {
        el.addEventListener("click", () => {
            openItemModal(Number(el.dataset.openItem));
        });
    });

    gridHost.querySelectorAll("[data-add-item-id]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const id = Number(btn.dataset.addItemId);
            const item = menuState.items.find((x) => x.id === id);
            if (!item || !item.isAvailable) return;

            const requiresModal = item.applicableOptionKind === "Meat" || item.applicableOptionKind === "Pizza";
            if (requiresModal) {
                openItemModal(item.id);
                return;
            }

            const card = btn.closest(".menu-card");
            const cardMedia = card?.querySelector(".menu-card-img:not([hidden])")
                || card?.querySelector(".menu-card-placeholder")
                || card?.querySelector(".menu-card-media")
                || btn;

            addToCart({
                menuItemId: item.id,
                quantity: 1,
                note: null,
                donenessOptionId: null,
                sideOptionId: null,
                addOnOptionIds: [],
                imageUrl: resolveDishImageUrl(item),
                nameEn: item.nameEn,
                nameAz: item.nameAz
            }, cardMedia).catch(() => {});
        });
    });
}

function wireHeroOrderTrigger() {
    const heroBtn = document.querySelector("[data-hero-order-btn]");
    if (!heroBtn) return;

    heroBtn.addEventListener("click", (e) => {
        e.preventDefault();
        const activeTab = document.querySelector("[data-hero-dish-tab].active");
        const slug = activeTab?.dataset?.slug || "ribeye";
        openItemModal(slug).catch((err) => {
            showToast(err.message || t("common.errorGeneric"), true);
        });
    });
}

function bootMenuApp() {
    if (!window.BrasaApp) return;

    initCart();
    initModal();
    wireHeroOrderTrigger();
    fetchMenu();

    window.addEventListener("brasa:lang", () => {
        renderMenuUi();
        fetchMenu();
    });
}

function pulseMenuCardElement(card) {
    if (!card) return;
    card.classList.remove("menu-card-pulse");
    // Re-trigger pulse class cleanly across consecutive jumps without queuing overlapping timers
    void card.offsetWidth;
    card.classList.add("menu-card-pulse");
    if (card._pulseTimer) {
        window.clearTimeout(card._pulseTimer);
    }
    card._pulseTimer = window.setTimeout(() => {
        card.classList.remove("menu-card-pulse");
        card._pulseTimer = 0;
    }, 1500);
}

async function focusDishInMenu(menuItemId) {
    const targetId = Number(menuItemId);
    if (!Number.isFinite(targetId) || targetId <= 0) return;

    let card = document.querySelector(`[data-menu-card-id="${targetId}"]`);
    if (!card) {
        menuState.category = "";
        menuState.veg = false;
        menuState.spicy = false;
        menuState.gf = false;
        menuState.search = "";
        const searchInput = document.querySelector("[data-menu-search]");
        if (searchInput) searchInput.value = "";
        renderMenuUi();
        await fetchMenu();
        card = document.querySelector(`[data-menu-card-id="${targetId}"]`);
    }

    const scrollTarget = card || document.getElementById("menu");
    if (!scrollTarget) return;

    const doScroll = () => {
        if (window.BrasaLenis && typeof window.BrasaLenis.scrollTo === "function") {
            window.BrasaLenis.scrollTo(scrollTarget, {
                offset: card ? -140 : -72,
                duration: 0.9
            });
        } else {
            scrollTarget.scrollIntoView({ behavior: "smooth", block: "center" });
        }
        if (card) {
            window.setTimeout(() => pulseMenuCardElement(card), 260);
        }
    };

    window.requestAnimationFrame(doScroll);
}

window.BrasaMenu = {
    getCatalogItems: () => ({
        categories: Array.isArray(menuState.categories) ? [...menuState.categories] : [],
        items: Array.isArray(menuState.items) ? [...menuState.items] : []
    }),
    focusDish: focusDishInMenu
};

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", bootMenuApp);
} else {
    bootMenuApp();
}
