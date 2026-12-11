// File: wwwroot/js/cart.js
import { apiFetch, getUser, onAuthChange, openAccount, whenAccountReady } from "./account.js";
import {
    DIET_SVG_ICONS,
    MENU_ITEMS_BY_ID,
    getEffectiveDietState,
    localizeMenuItem,
    localizeOptionName,
    resolveDishImageUrl,
    sanitizeMenuItemDiet
} from "./menu-data.js";

const CART_TOKEN_KEY = "brasa.cart";
const LEGACY_CART_TOKEN_KEY = "brasa.cartToken";
const TRACK_LATER_KEY = "brasa.trackOrder";
const LEGACY_TRACK_KEY = "brasa_active_order_v1";
const STAFF_FALLBACK_KEY = "brasa_staff_cart_v1";

const QTY_DEBOUNCE_MS = 250;
const TRACKING_POLL_MS = 2200;
const UNDO_TOAST_MS = 5000;
const MAX_LINE_QTY = 20;
const TERMINAL_ORDER_STATUSES = new Set(["Delivered", "ReadyForPickup", "Cancelled"]);

const state = {
    initialized: false,
    mode: "server", // "server" | "staff"
    serverCart: null,
    items: [],
    orderType: "Delivery",
    tipPercent: 10,
    warnings: [],

    // Optimistic & async control state (no float math on client)
    optimisticQuantities: new Map(), // lineId -> qty
    optimisticAddDelta: 0,
    debounceTimers: new Map(), // lineId -> timeoutId
    abortControllers: new Map(), // scope -> AbortController
    inFlightLineUpdates: new Set(),

    // UI flow inside drawer
    isOpen: false,
    view: "bag", // "empty" | "bag" | "checkout" | "tracking"
    checkoutStep: 1, // 1 | 2
    editingNoteLineId: null,
    clearConfirmOpen: false,
    returnFocusEl: null,

    // Checkout form draft & address management
    checkoutDraft: {
        customerName: "",
        customerPhone: "",
        customerEmail: "",
        selectedAddressId: "",
        useCustomAddress: false,
        deliveryAddress: "",
        notes: "",
        paymentMethod: "CardOnDelivery",
        paymentTouched: false
    },
    addAddressOpen: false,
    addAddressSaving: false,
    addAddressError: "",
    checkoutError: "",
    checkoutFieldErrors: {},
    isSubmitting: false,

    // Confirmation + Live Tracking
    lastCheckoutResult: null,
    activeOrderNumber: null,
    trackingData: null,

    // Catalog metadata for upsells / thumbnails / safe diet flags / gift card price
    upsellPool: [],
    itemImageMap: new Map(),
    itemMetaMap: new Map(),
    giftCardPriceText: "$50.00"
};

const cartListeners = new Set();
let trackingTimerId = null;
let trackingPollInFlight = false;
let upsellFetchInFlight = false;
let domRefs = null;
let lineElementMap = new Map(); // lineKey -> { el, keyHash }
let flyThumbNode = null;
let flyAnim = null;
let cartCloseTimer = 0;
let prevAuthUserId = null;

function app() {
    return window.BrasaApp;
}

function getLang() {
    return app()?.getLang?.() || "en";
}

function localizeCartItemName(item) {
    if (!item) return "";
    const meta = item.menuItemId
        ? (state.itemMetaMap.get(Number(item.menuItemId)) || MENU_ITEMS_BY_ID.get(Number(item.menuItemId)))
        : null;
    const merged = meta ? { ...meta, ...item } : item;
    return localizeMenuItem(merged, getLang()).name || item.name || "";
}

function localizeTrackingStepLabel(step) {
    if (!step) return "";
    if (getLang() === "ru" && step.status) {
        const key = `account.ordStatuses.${step.status}`;
        const translated = t(key);
        if (translated && translated !== key) return translated;
    }
    return step.label || "";
}

function t(path) {
    return app()?.t ? app().t(path) : path;
}

function esc(value) {
    if (app()?.escapeHtml) return app().escapeHtml(value);
    return String(value ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

function clearAllDebounceTimers() {
    state.debounceTimers.forEach((timerId) => window.clearTimeout(timerId));
    state.debounceTimers.clear();
}

function getCurrentUser() {
    return getUser() || window.BrasaAccount?.getUser?.() || null;
}

function getCurrentProfile() {
    return window.BrasaAccount?.getProfile?.() || null;
}

function isStaffRole() {
    const role = getCurrentUser()?.role;
    return role === "Admin" || role === "SuperAdmin";
}

/* ==========================================================================
   Server Money Formatting (Zero Client Float Math)
   ========================================================================== */
function activeCurrencySymbol() {
    return state.serverCart?.currencySymbol || (getLang() === "az" ? "₼" : "$");
}

function formatServerMoney(amount, symbol = activeCurrencySymbol()) {
    const numeric = Number(amount ?? 0).toFixed(2);
    return symbol === "₼" ? `${numeric} ₼` : `${symbol}${numeric}`;
}

function formatShortClock(isoUtc) {
    if (!isoUtc) return "";
    try {
        const dt = new Date(isoUtc);
        if (Number.isNaN(dt.getTime())) return "";
        const lang = getLang();
        const locale = lang === "az" ? "az-AZ" : lang === "ru" ? "ru-RU" : "en-US";
        return new Intl.DateTimeFormat(locale, {
            hour: "2-digit",
            minute: "2-digit",
            hour12: lang === "en"
        }).format(dt);
    } catch {
        return "";
    }
}

/* ==========================================================================
   Storage & Header Token Helpers (localStorage brasa.cart / brasa.trackOrder)
   ========================================================================== */
export function getCartToken() {
    try {
        const token = localStorage.getItem(CART_TOKEN_KEY);
        if (token) return token;
        const legacy = localStorage.getItem(LEGACY_CART_TOKEN_KEY);
        if (legacy) {
            localStorage.setItem(CART_TOKEN_KEY, legacy);
            localStorage.removeItem(LEGACY_CART_TOKEN_KEY);
            return legacy;
        }
        return "";
    } catch {
        return "";
    }
}

function saveCartToken(token) {
    if (!token) return;
    try {
        localStorage.setItem(CART_TOKEN_KEY, token);
        localStorage.removeItem(LEGACY_CART_TOKEN_KEY);
    } catch {
        // Storage blocked
    }
}

export function clearCartToken() {
    try {
        localStorage.removeItem(CART_TOKEN_KEY);
        localStorage.removeItem(LEGACY_CART_TOKEN_KEY);
    } catch {
        // Storage blocked
    }
}

function readTrackLaterOrder() {
    try {
        const val = localStorage.getItem(TRACK_LATER_KEY);
        if (val) return val;
        const legacy = localStorage.getItem(LEGACY_TRACK_KEY);
        if (legacy) {
            localStorage.setItem(TRACK_LATER_KEY, legacy);
            localStorage.removeItem(LEGACY_TRACK_KEY);
            return legacy;
        }
        return "";
    } catch {
        return "";
    }
}

function saveTrackLaterOrder(orderNumber) {
    try {
        if (orderNumber) {
            localStorage.setItem(TRACK_LATER_KEY, orderNumber);
            localStorage.removeItem(LEGACY_TRACK_KEY);
        } else {
            localStorage.removeItem(TRACK_LATER_KEY);
            localStorage.removeItem(LEGACY_TRACK_KEY);
        }
    } catch {
        // Storage blocked
    }
}

export function hasGuestCartItems() {
    return !getCurrentUser() && state.items.length > 0;
}

/* ==========================================================================
   AbortController & Unified apiFetch Wrapper
   ========================================================================== */
function nextSignal(scopeKey) {
    const prev = state.abortControllers.get(scopeKey);
    if (prev) {
        prev.abort();
    }
    const ctrl = new AbortController();
    state.abortControllers.set(scopeKey, ctrl);
    return ctrl.signal;
}

function releaseSignal(scopeKey, signal) {
    const current = state.abortControllers.get(scopeKey);
    if (current && current.signal === signal) {
        state.abortControllers.delete(scopeKey);
    }
}

function extractProblemMessage(payload) {
    if (!payload) return t("common.errorGeneric");
    if (typeof payload === "string") return payload.trim() || t("common.errorGeneric");
    if (payload.errors && typeof payload.errors === "object") {
        const flat = Object.values(payload.errors).flat().filter(Boolean);
        if (flat.length > 0) return flat.join(" ");
    }
    return payload.detail || payload.title || t("common.errorGeneric");
}

async function cartRequest(url, options = {}) {
    const { scopeKey, ...fetchOpts } = options;
    const signal = scopeKey ? nextSignal(scopeKey) : fetchOpts.signal;
    const headers = new Headers(fetchOpts.headers || {});

    if (!getCurrentUser() && !isStaffRole()) {
        const token = getCartToken();
        if (token) {
            headers.set("X-Cart-Token", token);
        }
    }

    try {
        const response = await apiFetch(url, {
            ...fetchOpts,
            headers,
            signal,
            rawResponse: true
        });

        const returnedToken = response.headers.get("X-Cart-Token");
        if (returnedToken && !getCurrentUser()) {
            saveCartToken(returnedToken);
        }

        const ct = response.headers.get("content-type") || "";
        return ct.includes("json") ? await response.json() : await response.text();
    } finally {
        if (scopeKey && signal) {
            releaseSignal(scopeKey, signal);
        }
    }
}

/* ==========================================================================
   Live Region, Notifications, Badges, Subscribers & Flying Thumbnail
   ========================================================================== */
function announceLive(message) {
    const el = document.getElementById("brasa-cart-live");
    if (!el || !message) return;
    el.textContent = "";
    window.requestAnimationFrame(() => {
        el.textContent = message;
    });
}

export function getCartItemCount() {
    if (state.mode === "staff") {
        return state.items.reduce((sum, item) => sum + Number(item.quantity || 0), 0);
    }

    let baseCount = 0;
    for (const item of state.items) {
        const optQty = state.optimisticQuantities.get(item.id);
        baseCount += optQty !== undefined ? optQty : Number(item.quantity || 0);
    }
    return Math.max(0, baseCount + state.optimisticAddDelta);
}

function notifyCartListeners() {
    const snapshot = {
        cart: state.serverCart,
        items: state.items,
        itemCount: getCartItemCount(),
        orderType: state.orderType,
        tipPercent: state.tipPercent,
        warnings: state.warnings,
        activeOrderNumber: state.activeOrderNumber
    };
    cartListeners.forEach((cb) => {
        try {
            cb(snapshot);
        } catch (err) {
            console.warn("onCartChange listener error:", err);
        }
    });
    window.BrasaEvents?.emit("brasa:cart", snapshot);
    if (!window.BrasaEvents) {
        window.dispatchEvent(new CustomEvent("brasa:cart", { detail: snapshot }));
    }
}

export function onCartChange(cb) {
    if (typeof cb !== "function") return () => {};
    cartListeners.add(cb);
    return () => cartListeners.delete(cb);
}

function updateCartBadge(shouldPop = false) {
    const count = getCartItemCount();
    document.querySelectorAll("[data-cart-count]").forEach((badge) => {
        const changed = badge.textContent !== String(count);
        badge.textContent = String(count);
        if (shouldPop || changed) {
            badge.classList.remove("pop");
            void badge.offsetWidth;
            badge.classList.add("pop");
        }
    });
    document.querySelectorAll("[data-cart-count-mini]").forEach((badge) => {
        badge.textContent = String(count);
        badge.toggleAttribute("hidden", count <= 0);
    });
}

function pulseCartBadge() {
    document.querySelectorAll("[data-cart-count]").forEach((badge) => {
        badge.classList.remove("pop");
        void badge.offsetWidth;
        badge.classList.add("pop");
    });
}

export function showToast(message, isError = false, options = {}) {
    let stack = document.getElementById("brasa-toast-stack");
    if (!stack) {
        stack = document.createElement("div");
        stack.id = "brasa-toast-stack";
        stack.className = "brasa-toast-stack";
        stack.setAttribute("aria-live", "polite");
        document.body.appendChild(stack);
    }

    const toast = document.createElement("div");
    toast.className = `brasa-toast${isError ? " err" : ""}`;
    toast.setAttribute("role", "status");

    const msgSpan = document.createElement("span");
    msgSpan.className = "brasa-toast-msg";
    msgSpan.textContent = message;
    toast.appendChild(msgSpan);

    let removed = false;
    const dismiss = () => {
        if (removed) return;
        removed = true;
        toast.classList.remove("show");
        window.setTimeout(() => toast.remove(), 260);
    };

    if (options.actionLabel && typeof options.onAction === "function") {
        const actionBtn = document.createElement("button");
        actionBtn.type = "button";
        actionBtn.className = "brasa-toast-action";
        actionBtn.textContent = options.actionLabel;
        actionBtn.addEventListener("click", () => {
            dismiss();
            options.onAction();
        });
        toast.appendChild(actionBtn);
    }

    stack.appendChild(toast);
    window.requestAnimationFrame(() => toast.classList.add("show"));

    const ttl = Number(options.durationMs || 3600);
    window.setTimeout(dismiss, ttl);
}

function ensureFlyThumbEl() {
    if (flyThumbNode && flyThumbNode.isConnected) return flyThumbNode;
    const el = document.createElement("div");
    el.className = "cart-fly-thumb";
    el.setAttribute("aria-hidden", "true");
    document.body.appendChild(el);
    flyThumbNode = el;
    return el;
}

function resolveFlyThumbnailImage(sourceElement, explicitUrl = "") {
    if (explicitUrl) return explicitUrl;
    if (!sourceElement) return "";
    if (sourceElement.tagName === "IMG" && sourceElement.src) return sourceElement.src;
    const cardImg = sourceElement.closest?.(".menu-card")?.querySelector("img");
    if (cardImg?.src) return cardImg.src;
    const modalImg = sourceElement.closest?.(".brasa-modal-dialog")?.querySelector("[data-modal-img]");
    if (modalImg?.src) return modalImg.src;
    return "";
}

export function flyToCart(sourceElement, imageUrl = "") {
    const targetBtn = document.querySelector("[data-open-cart]");
    if (!sourceElement || !targetBtn) {
        pulseCartBadge();
        return;
    }

    const prefersReduced = Boolean(window.matchMedia?.("(prefers-reduced-motion: reduce)").matches);
    if (prefersReduced || typeof HTMLElement.prototype.animate !== "function") {
        pulseCartBadge();
        return;
    }

    const srcEl = sourceElement.closest?.(".menu-card")?.querySelector(".menu-card-img:not([hidden])")
        || sourceElement.closest?.(".menu-card")?.querySelector(".menu-card-placeholder")
        || sourceElement;
    const srcRect = srcEl.getBoundingClientRect();
    const dstRect = targetBtn.getBoundingClientRect();
    if (!srcRect.width || !dstRect.width) {
        pulseCartBadge();
        return;
    }

    const startX = srcRect.left + srcRect.width / 2;
    const startY = srcRect.top + srcRect.height / 2;
    const endX = dstRect.left + dstRect.width / 2;
    const endY = dstRect.top + dstRect.height / 2;
    const arcY = Math.min(startY, endY) - 52;

    const thumb = ensureFlyThumbEl();
    if (flyAnim) {
        flyAnim.cancel();
        flyAnim = null;
    }

    const imgUrl = resolveFlyThumbnailImage(srcEl, imageUrl);
    if (imgUrl) {
        thumb.style.backgroundImage = `url("${imgUrl.replace(/"/g, "%22")}")`;
        thumb.innerHTML = "";
    } else {
        thumb.style.backgroundImage = "none";
        thumb.innerHTML = `<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M8.5 14.5A2.5 2.5 0 0 0 11 12c0-1.38-.5-2-1-3-1.07-2.14-.22-4.05 2-6 .5 2.5 2 4.9 4 6.5 2 1.6 3 3.5 3 5.5a7 7 0 1 1-14 0c0-1.15.43-2.29 1-3a2.5 2.5 0 0 0 2.5 2.5z"/></svg>`;
    }

    thumb.classList.add("is-flying");
    flyAnim = thumb.animate(
        [
            { transform: `translate3d(${startX}px, ${startY}px, 0) scale(1)`, opacity: 1 },
            { transform: `translate3d(${(startX + endX) / 2}px, ${arcY}px, 0) scale(0.86)`, opacity: 0.96, offset: 0.45 },
            { transform: `translate3d(${endX}px, ${endY}px, 0) scale(0.28)`, opacity: 0.14 }
        ],
        {
            duration: 500,
            easing: "cubic-bezier(.16, 1, .3, 1)",
            fill: "forwards"
        }
    );

    const finalize = () => {
        thumb.classList.remove("is-flying");
        thumb.style.opacity = "0";
        thumb.style.transform = "translate3d(-9999px, -9999px, 0) scale(1)";
        flyAnim = null;
        pulseCartBadge();
    };

    flyAnim.onfinish = finalize;
    flyAnim.oncancel = finalize;
}

/* ==========================================================================
   Server State Hydration & Warning Resolution
   ========================================================================== */
export function applyServerCartResponse(cartRes, options = {}) {
    if (!cartRes) return null;

    state.mode = "server";
    state.serverCart = cartRes;
    state.orderType = cartRes.orderType === "Pickup" ? "Pickup" : "Delivery";
    state.tipPercent = [0, 10, 15].includes(Number(cartRes.tipPercent)) ? Number(cartRes.tipPercent) : 0;
    state.warnings = Array.isArray(cartRes.warnings) ? cartRes.warnings.filter(Boolean) : [];
    state.items = Array.isArray(cartRes.items)
        ? cartRes.items.map((item) => {
            const meta = item.menuItemId ? state.itemMetaMap.get(Number(item.menuItemId)) : null;
            const diet = item.isGiftCard
                ? { dietTags: [] }
                : getEffectiveDietState(meta || {
                    id: item.menuItemId ?? null,
                    menuItemId: item.menuItemId ?? null,
                    slug: meta?.slug || "",
                    name: item.name || "",
                    dietTags: item.dietTags ?? meta?.dietTags
                });
            return {
                id: Number(item.id),
                lineKey: String(item.id),
                menuItemId: item.menuItemId ?? null,
                slug: meta?.slug || "",
                name: item.name || "",
                imageUrl: item.isGiftCard ? "" : resolveDishImageUrl(meta || item),
                quantity: Number(item.quantity || 1),
                unitPrice: Number(item.unitPrice ?? 0),
                lineTotal: Number(item.lineTotal ?? 0),
                options: Array.isArray(item.options) ? item.options : [],
                dietTags: diet.dietTags,
                note: item.note || "",
                isGiftCard: Boolean(item.isGiftCard)
            };
        })
        : [];

    if (!state.checkoutDraft.paymentTouched) {
        state.checkoutDraft.paymentMethod = state.orderType === "Pickup" ? "PayAtPickup" : "CardOnDelivery";
    }

    if (options.clearActiveOrder) {
        clearTrackingState(false);
        state.view = state.items.length === 0 ? "empty" : "bag";
        state.checkoutStep = 1;
    } else if (state.view !== "tracking" && state.view !== "checkout") {
        state.view = state.items.length === 0 ? "empty" : "bag";
    } else if (state.view === "checkout" && state.items.length === 0) {
        state.view = "empty";
        state.checkoutStep = 1;
    }

    updateCartBadge(Boolean(options.popBadge));
    notifyCartListeners();

    if (state.isOpen) {
        renderActiveDrawerView();
    }
    return cartRes;
}

function getLineWarning(line) {
    if (!line || state.warnings.length === 0) return null;
    const loweredName = (line.name || "").trim().toLowerCase();
    for (const warning of state.warnings) {
        const lowWarn = warning.toLowerCase();
        if (loweredName && lowWarn.includes(loweredName)) {
            return {
                text: warning,
                isUnavailable: lowWarn.includes("unavailable") || lowWarn.includes("mövcud deyil") || lowWarn.includes("removed") || lowWarn.includes("silinməlidir")
            };
        }
        if (line.menuItemId && lowWarn.includes(`#${line.menuItemId}`)) {
            return {
                text: warning,
                isUnavailable: true
            };
        }
    }
    return null;
}

export async function refreshCart() {
    return syncCartFromServer();
}

export async function syncCartFromServer() {
    if (isStaffRole()) {
        state.mode = "staff";
        updateCartBadge(false);
        if (state.isOpen) renderActiveDrawerView();
        return null;
    }

    try {
        const res = await cartRequest("/api/cart", { scopeKey: "cart-sync" });
        return applyServerCartResponse(res);
    } catch (err) {
        if (err?.name === "AbortError") return null;
        if (err?.status === 403) {
            state.mode = "staff";
            if (state.isOpen) renderActiveDrawerView();
            return null;
        }
        console.warn("Cart sync failed:", err);
        return null;
    }
}

async function ensureUpsellPoolLoaded() {
    if (state.upsellPool.length > 0 || upsellFetchInFlight) return;
    upsellFetchInFlight = true;
    try {
        const menuRes = await apiFetch("/api/menu");
        if (Array.isArray(menuRes?.items)) {
            setUpsellCandidates(menuRes.items);
        }
    } catch {
        // Ignore silent background upsell fetch
    } finally {
        upsellFetchInFlight = false;
    }
}

export function setUpsellCandidates(items) {
    if (!Array.isArray(items)) return;
    state.itemImageMap.clear();
    state.itemMetaMap.clear();
    const sanitizedList = items.map(sanitizeMenuItemDiet);
    sanitizedList.forEach((it) => {
        if (!it?.id) return;
        const numericId = Number(it.id);
        state.itemMetaMap.set(numericId, it);
        const resolvedUrl = resolveDishImageUrl(it);
        if (resolvedUrl) {
            state.itemImageMap.set(numericId, resolvedUrl);
        }
    });

    // Hydrate already-loaded cart items with sanitized slug, imageUrl, and safe diet tags
    state.items.forEach((line) => {
        if (line.isGiftCard) return;
        const meta = line.menuItemId ? state.itemMetaMap.get(Number(line.menuItemId)) : null;
        if (meta) {
            line.slug = meta.slug || line.slug || "";
            line.imageUrl = resolveDishImageUrl(meta);
            line.dietTags = getEffectiveDietState(meta).dietTags;
        }
    });

    const isDrinkOrDessert = (item) => {
        const cat = (item.categorySlug || "").toLowerCase();
        return cat === "drinks" || cat === "desserts";
    };

    const filtered = sanitizedList.filter((it) => it && it.isAvailable && !it.hasOptions && isDrinkOrDessert(it));
    state.upsellPool = filtered;

    if (state.isOpen && state.view === "bag") {
        reconcileBagLines();
        patchBagUpsells();
    }
}

/* ==========================================================================
   Public Dish / Gift Card Mutations (Optimistic Update + Rollback)
   ========================================================================== */
export async function addToCart(payload, sourceElement = null) {
    if (!payload || !payload.menuItemId) return null;

    if (state.activeOrderNumber && TERMINAL_ORDER_STATUSES.has(state.trackingData?.order?.status)) {
        clearTrackingState(false);
    }

    const qty = Math.max(1, Math.min(MAX_LINE_QTY, Number(payload.quantity || 1)));
    const note = typeof payload.note === "string"
        ? (payload.note.trim() || null)
        : typeof payload.specialInstructions === "string"
            ? (payload.specialInstructions.trim() || null)
            : null;
    const donenessOptionId = payload.donenessOptionId ? Number(payload.donenessOptionId) : null;
    const sideOptionId = payload.sideOptionId ? Number(payload.sideOptionId) : null;
    const addOnOptionIds = Array.isArray(payload.addOnOptionIds)
        ? payload.addOnOptionIds.map(Number).filter((n) => Number.isFinite(n) && n > 0)
        : [];
    const imgUrl = payload.imageUrl || state.itemImageMap.get(Number(payload.menuItemId)) || "";

    if (isStaffRole()) {
        return addStaffFallbackItem({
            menuItemId: Number(payload.menuItemId),
            quantity: qty,
            note,
            donenessOptionId,
            sideOptionId,
            addOnOptionIds,
            selectedOptionIds: payload.selectedOptionIds || [donenessOptionId, sideOptionId, ...addOnOptionIds].filter(Boolean),
            nameEn: payload.nameEn || "",
            nameAz: payload.nameAz || "",
            optionLabelsEn: payload.optionLabelsEn || [],
            optionLabelsAz: payload.optionLabelsAz || []
        }, sourceElement, imgUrl);
    }

    const snapshot = {
        serverCart: state.serverCart,
        items: state.items,
        warnings: state.warnings,
        addDelta: state.optimisticAddDelta
    };

    state.optimisticAddDelta += qty;
    updateCartBadge(true);

    try {
        const cartRes = await cartRequest("/api/cart/items", {
            method: "POST",
            body: JSON.stringify({
                menuItemId: Number(payload.menuItemId),
                quantity: qty,
                note,
                donenessOptionId,
                sideOptionId,
                addOnOptionIds
            })
        });

        state.optimisticAddDelta = Math.max(0, state.optimisticAddDelta - qty);
        if (state.view === "tracking") {
            state.view = "bag";
        }
        applyServerCartResponse(cartRes, { popBadge: true });

        if (sourceElement) {
            flyToCart(sourceElement, imgUrl);
        } else {
            pulseCartBadge();
        }

        announceLive(t("cart.ariaAddedItem"));
        showToast(t("cart.addedToast"), false, {
            actionLabel: t("cart.viewCartAction"),
            onAction: () => openCart()
        });
        return cartRes;
    } catch (err) {
        if (err?.name === "AbortError") return null;
        state.optimisticAddDelta = snapshot.addDelta;
        state.serverCart = snapshot.serverCart;
        state.items = snapshot.items;
        state.warnings = snapshot.warnings;
        updateCartBadge(false);
        if (state.isOpen) renderActiveDrawerView();

        const msg = extractProblemMessage(err?.payload) || err.message || t("common.errorGeneric");
        showToast(msg, true);
        announceLive(msg);
        throw err;
    }
}

export async function addMenuItemToCart(itemPayload, sourceElement = null) {
    return addToCart({
        menuItemId: itemPayload.menuItemId,
        quantity: itemPayload.quantity,
        note: itemPayload.note ?? itemPayload.specialInstructions ?? null,
        donenessOptionId: itemPayload.donenessOptionId ?? null,
        sideOptionId: itemPayload.sideOptionId ?? null,
        addOnOptionIds: itemPayload.addOnOptionIds ?? [],
        imageUrl: itemPayload.imageUrl || "",
        selectedOptionIds: itemPayload.selectedOptionIds,
        nameEn: itemPayload.nameEn,
        nameAz: itemPayload.nameAz,
        optionLabelsEn: itemPayload.optionLabelsEn,
        optionLabelsAz: itemPayload.optionLabelsAz
    }, sourceElement);
}

export async function addGiftCardToCart(sourceElement = null, recipientDetails = null) {
    if (state.activeOrderNumber && TERMINAL_ORDER_STATUSES.has(state.trackingData?.order?.status)) {
        clearTrackingState(false);
    }

    if (isStaffRole()) {
        return addStaffGiftCard(sourceElement, recipientDetails);
    }

    const qty = Math.max(1, Math.min(MAX_LINE_QTY, Number(recipientDetails?.quantity || 1)));
    const note = (recipientDetails?.note || recipientDetails?.personalMessage || "").trim() || null;

    state.optimisticAddDelta += qty;
    updateCartBadge(true);

    try {
        const cartRes = await cartRequest("/api/cart/gift-card", {
            method: "POST",
            body: JSON.stringify({
                useDefaultAmount: true,
                quantity: qty,
                note
            })
        });

        state.optimisticAddDelta = Math.max(0, state.optimisticAddDelta - qty);
        if (state.view === "tracking") state.view = "bag";
        applyServerCartResponse(cartRes, { popBadge: true });

        if (sourceElement) flyToCart(sourceElement);
        else pulseCartBadge();

        showToast(t("cart.giftCardAddedToast"), false, {
            actionLabel: t("cart.viewCartAction"),
            onAction: () => openCart()
        });
        return cartRes;
    } catch (err) {
        if (err?.name === "AbortError") return null;
        state.optimisticAddDelta = Math.max(0, state.optimisticAddDelta - qty);
        updateCartBadge(false);
        showToast(extractProblemMessage(err?.payload) || err.message, true);
        return null;
    }
}

/* ==========================================================================
   Line Quantity (250 ms Debounced + Optimistic + AbortController + Rollback)
   ========================================================================== */
function extractOptionPayload(line) {
    let donenessOptionId = null;
    let sideOptionId = null;
    const addOnOptionIds = [];

    for (const opt of (line.options || [])) {
        if (opt.optionType === "Doneness") donenessOptionId = Number(opt.id);
        else if (opt.optionType === "Side") sideOptionId = Number(opt.id);
        else if (opt.optionType === "AddOn") addOnOptionIds.push(Number(opt.id));
    }

    return { donenessOptionId, sideOptionId, addOnOptionIds };
}

function getEffectiveLineQty(line) {
    if (state.mode === "staff") return Number(line.quantity || 1);
    const pending = state.optimisticQuantities.get(line.id);
    return pending !== undefined ? pending : Number(line.quantity || 1);
}

function queueLineQuantityDelta(lineId, delta) {
    const line = state.items.find((x) => x.id === lineId || x.lineKey === lineId);
    if (!line) return;

    if (state.mode === "staff") {
        updateStaffQuantity(line.lineKey, delta);
        return;
    }

    const currentQty = getEffectiveLineQty(line);
    const nextQty = Math.max(1, Math.min(MAX_LINE_QTY, currentQty + delta));
    if (nextQty === currentQty) return;

    state.optimisticQuantities.set(line.id, nextQty);
    updateCartBadge(true);
    patchSingleLineRow(line.id);

    const existingTimer = state.debounceTimers.get(line.id);
    if (existingTimer) window.clearTimeout(existingTimer);

    const timerId = window.setTimeout(() => {
        state.debounceTimers.delete(line.id);
        commitLineQuantity(line.id);
    }, QTY_DEBOUNCE_MS);

    state.debounceTimers.set(line.id, timerId);
}

async function commitLineQuantity(lineId) {
    const line = state.items.find((x) => x.id === lineId);
    const targetQty = state.optimisticQuantities.get(lineId);
    if (!line || targetQty === undefined) return;

    if (targetQty === Number(line.quantity)) {
        state.optimisticQuantities.delete(lineId);
        patchSingleLineRow(lineId);
        updateCartBadge(false);
        return;
    }

    state.inFlightLineUpdates.add(lineId);
    patchSingleLineRow(lineId);

    const optIds = line.isGiftCard
        ? { donenessOptionId: null, sideOptionId: null, addOnOptionIds: [] }
        : extractOptionPayload(line);

    try {
        const cartRes = await cartRequest(`/api/cart/items/${lineId}`, {
            method: "PUT",
            scopeKey: `line-${lineId}`,
            body: JSON.stringify({
                quantity: targetQty,
                note: line.note || null,
                ...optIds
            })
        });

        // Clear optimistic lock only if no newer click occurred while request was in flight
        if (state.optimisticQuantities.get(lineId) === targetQty) {
            state.optimisticQuantities.delete(lineId);
        }
        state.inFlightLineUpdates.delete(lineId);
        applyServerCartResponse(cartRes);
        announceLive(`${t("cart.ariaUpdatedQty")}: ${line.name} ${targetQty}`);
    } catch (err) {
        if (err?.name === "AbortError") return;
        // Roll back cleanly to last authoritative server quantity
        state.inFlightLineUpdates.delete(lineId);
        state.optimisticQuantities.delete(lineId);
        updateCartBadge(false);
        if (state.isOpen) renderActiveDrawerView();
        showToast(extractProblemMessage(err?.payload) || err.message, true);
    }
}

async function flushPendingQuantityUpdates() {
    const entries = [...state.debounceTimers.entries()];
    const jobs = [];
    for (const [lineId, timerId] of entries) {
        window.clearTimeout(timerId);
        state.debounceTimers.delete(lineId);
        jobs.push(commitLineQuantity(lineId));
    }
    if (jobs.length > 0) {
        await Promise.allSettled(jobs);
    }
}

async function saveLineNote(lineId, newNote) {
    const line = state.items.find((x) => x.id === lineId);
    if (!line) return;

    if (state.mode === "staff") {
        line.specialInstructions = newNote.trim() || null;
        state.editingNoteLineId = null;
        persistStaffFallback();
        refreshQuote();
        return;
    }

    const optIds = line.isGiftCard
        ? { donenessOptionId: null, sideOptionId: null, addOnOptionIds: [] }
        : extractOptionPayload(line);

    try {
        const cartRes = await cartRequest(`/api/cart/items/${lineId}`, {
            method: "PUT",
            scopeKey: `line-${lineId}`,
            body: JSON.stringify({
                quantity: getEffectiveLineQty(line),
                note: newNote.trim() || null,
                ...optIds
            })
        });
        state.editingNoteLineId = null;
        applyServerCartResponse(cartRes);
        showToast(t("cart.noteSavedToast"));
    } catch (err) {
        if (err?.name === "AbortError") return;
        showToast(extractProblemMessage(err?.payload) || err.message, true);
    }
}

/* ==========================================================================
   Remove With 5 s Undo Toast & Clear Cart With Confirm
   ========================================================================== */
async function removeLineWithUndo(lineKeyOrId) {
    const line = state.items.find((x) => x.id === lineKeyOrId || x.lineKey === lineKeyOrId);
    if (!line) return;

    if (state.mode === "staff") {
        const removedCopy = { ...line };
        state.items = state.items.filter((x) => x.lineKey !== line.lineKey);
        persistStaffFallback();
        updateCartBadge(true);
        refreshQuote();
        renderActiveDrawerView();
        showToast(`${t("cart.removedToastPrefix")}${removedCopy.name || removedCopy.nameEn}`, false, {
            durationMs: UNDO_TOAST_MS,
            actionLabel: t("cart.undoAction"),
            onAction: () => {
                state.items.push(removedCopy);
                persistStaffFallback();
                updateCartBadge(true);
                refreshQuote();
                renderActiveDrawerView();
            }
        });
        return;
    }

    // Cancel any debounced qty timer on removed line
    const pendingTimer = state.debounceTimers.get(line.id);
    if (pendingTimer) {
        window.clearTimeout(pendingTimer);
        state.debounceTimers.delete(line.id);
    }
    const effectiveQty = getEffectiveLineQty(line);
    state.optimisticQuantities.delete(line.id);

    const optIds = line.isGiftCard
        ? { donenessOptionId: null, sideOptionId: null, addOnOptionIds: [] }
        : extractOptionPayload(line);

    const restoreSpec = {
        isGiftCard: Boolean(line.isGiftCard),
        menuItemId: line.menuItemId,
        quantity: effectiveQty,
        note: line.note || null,
        ...optIds,
        name: line.name
    };

    try {
        const cartRes = await cartRequest(`/api/cart/items/${line.id}`, {
            method: "DELETE",
            scopeKey: `line-${line.id}`
        });
        applyServerCartResponse(cartRes, { popBadge: true });
        announceLive(`${t("cart.ariaRemovedItem")}: ${restoreSpec.name}`);

        showToast(`${t("cart.removedToastPrefix")}${restoreSpec.name}`, false, {
            durationMs: UNDO_TOAST_MS,
            actionLabel: t("cart.undoAction"),
            onAction: async () => {
                try {
                    if (restoreSpec.isGiftCard) {
                        await cartRequest("/api/cart/gift-card", {
                            method: "POST",
                            body: JSON.stringify({
                                useDefaultAmount: true,
                                quantity: restoreSpec.quantity,
                                note: restoreSpec.note
                            })
                        });
                    } else {
                        await cartRequest("/api/cart/items", {
                            method: "POST",
                            body: JSON.stringify({
                                menuItemId: restoreSpec.menuItemId,
                                quantity: restoreSpec.quantity,
                                note: restoreSpec.note,
                                donenessOptionId: restoreSpec.donenessOptionId,
                                sideOptionId: restoreSpec.sideOptionId,
                                addOnOptionIds: restoreSpec.addOnOptionIds
                            })
                        });
                    }
                    await syncCartFromServer();
                    showToast(t("cart.restoredToast"));
                } catch (undoErr) {
                    showToast(extractProblemMessage(undoErr?.payload) || undoErr.message, true);
                }
            }
        });
    } catch (err) {
        if (err?.name === "AbortError") return;
        showToast(extractProblemMessage(err?.payload) || err.message, true);
    }
}

async function removeUnavailableLines() {
    const targets = state.items.filter((item) => getLineWarning(item)?.isUnavailable);
    if (targets.length === 0) return;
    for (const target of targets) {
        try {
            const cartRes = await cartRequest(`/api/cart/items/${target.id}`, { method: "DELETE" });
            applyServerCartResponse(cartRes);
        } catch (err) {
            showToast(extractProblemMessage(err?.payload) || err.message, true);
            break;
        }
    }
}

async function confirmClearCart() {
    state.clearConfirmOpen = false;
    state.editingNoteLineId = null;
    state.debounceTimers.forEach((timerId) => window.clearTimeout(timerId));
    state.debounceTimers.clear();
    state.optimisticQuantities.clear();

    if (state.mode === "staff") {
        state.items = [];
        state.serverCart = null;
        state.warnings = [];
        persistStaffFallback();
        updateCartBadge(true);
        state.view = "empty";
        renderActiveDrawerView();
        showToast(t("cart.clearedToast"));
        return;
    }

    try {
        const cartRes = await cartRequest("/api/cart", {
            method: "DELETE",
            scopeKey: "cart-clear"
        });
        applyServerCartResponse(cartRes, { popBadge: true });
        showToast(t("cart.clearedToast"));
    } catch (err) {
        if (err?.name === "AbortError") return;
        showToast(extractProblemMessage(err?.payload) || err.message, true);
    }
}

async function updateCartOptions(nextOrderType, nextTipPercent) {
    const resolvedOrderType = nextOrderType === "Pickup" ? "Pickup" : "Delivery";
    const resolvedTip = [0, 10, 15].includes(Number(nextTipPercent)) ? Number(nextTipPercent) : 0;

    state.orderType = resolvedOrderType;
    state.tipPercent = resolvedTip;
    if (!state.checkoutDraft.paymentTouched) {
        state.checkoutDraft.paymentMethod = resolvedOrderType === "Pickup" ? "PayAtPickup" : "CardOnDelivery";
    }

    if (state.mode === "staff") {
        persistStaffFallback();
        refreshQuote();
        renderActiveDrawerView();
        return;
    }

    // Patch pill UI immediately for crisp response, then reconcile authoritative CartResponse
    patchBagStaticControls();

    try {
        const cartRes = await cartRequest("/api/cart/options", {
            method: "PUT",
            scopeKey: "cart-options",
            body: JSON.stringify({
                orderType: resolvedOrderType,
                tipPercent: resolvedTip
            })
        });
        applyServerCartResponse(cartRes);
    } catch (err) {
        if (err?.name === "AbortError") return;
        showToast(extractProblemMessage(err?.payload) || err.message, true);
        await syncCartFromServer();
    }
}

/* ==========================================================================
   Drawer DOM Shell, Focus Trap, Lenis Control, Open/Close
   ========================================================================== */
function ensureDrawerDom() {
    if (domRefs && domRefs.drawer?.isConnected) return domRefs;

    const backdrop = document.createElement("div");
    backdrop.id = "brasa-cart-backdrop";
    backdrop.className = "cart-backdrop";

    const drawer = document.createElement("aside");
    drawer.id = "brasa-cart-drawer";
    drawer.className = "cart-drawer";
    drawer.setAttribute("role", "dialog");
    drawer.setAttribute("aria-modal", "true");
    drawer.setAttribute("aria-labelledby", "brasa-cart-title");

    drawer.innerHTML = `
        <div class="cart-drawer-header">
            <div class="cart-header-text">
                <div class="section-kicker cart-kicker" data-cart-kicker></div>
                <h2 id="brasa-cart-title" class="display-heading cart-title" data-cart-title></h2>
            </div>
            <button type="button" class="cart-close-btn" data-cart-close>&times;</button>
        </div>

        <div class="cart-step-bar" data-cart-stepbar hidden>
            <div class="cart-step-pill" data-step-pill="1">
                <span class="cart-step-dot" data-step-dot="1">1</span>
                <span data-step-label="1"></span>
            </div>
            <span class="cart-step-sep" aria-hidden="true"></span>
            <div class="cart-step-pill" data-step-pill="2">
                <span class="cart-step-dot" data-step-dot="2">2</span>
                <span data-step-label="2"></span>
            </div>
        </div>

        <div id="brasa-cart-live" class="sr-only" aria-live="polite" aria-atomic="true"></div>

        <div class="cart-drawer-body" data-cart-body>
            <section class="cart-view" data-cart-view="empty" hidden></section>

            <section class="cart-view" data-cart-view="bag" hidden>
                <div class="cart-alert-box warn" data-bag-warnings hidden role="status"></div>

                <div class="cart-segmented" role="group" data-bag-ordertype>
                    <button type="button" class="cart-seg-btn" data-order-type="Delivery"></button>
                    <button type="button" class="cart-seg-btn" data-order-type="Pickup"></button>
                </div>

                <div class="cart-eta-bar" data-bag-eta></div>

                <div class="delivery-progress-card" data-bag-progress hidden>
                    <div class="delivery-progress-text" data-bag-progress-text></div>
                    <div class="delivery-progress-track">
                        <div class="delivery-progress-fill" data-bag-progress-fill></div>
                    </div>
                </div>

                <div class="cart-lines" data-bag-lines></div>

                <div class="cart-upsell-section" data-bag-upsells hidden>
                    <div class="cart-section-label" data-bag-upsells-title></div>
                    <div class="cart-upsell-row" data-bag-upsell-chips></div>
                </div>

                <div data-bag-tip-block>
                    <div class="cart-section-label" data-bag-tip-label></div>
                    <div class="tip-chips-row" data-bag-tip-row>
                        <button type="button" class="tip-chip" data-tip-pct="0"></button>
                        <button type="button" class="tip-chip" data-tip-pct="10">10%</button>
                        <button type="button" class="tip-chip" data-tip-pct="15">15%</button>
                        <span class="tip-preview-amount" data-bag-tip-preview></span>
                    </div>
                </div>

                <div class="cart-totals-box" data-bag-totals>
                    <div class="cart-total-row">
                        <span data-tot-sub-lbl></span>
                        <span data-tot-sub-val></span>
                    </div>
                    <div class="cart-total-row" data-tot-fee-row>
                        <span data-tot-fee-lbl></span>
                        <span data-tot-fee-val></span>
                    </div>
                    <div class="cart-total-row">
                        <span data-tot-tip-lbl></span>
                        <span data-tot-tip-val></span>
                    </div>
                    <div class="cart-total-row grand">
                        <span data-tot-grand-lbl></span>
                        <span data-tot-grand-val></span>
                    </div>
                </div>

                <div class="cart-bag-actions" data-bag-actions></div>
            </section>

            <section class="cart-view" data-cart-view="checkout" hidden></section>
            <section class="cart-view" data-cart-view="tracking" hidden></section>
        </div>
    `;

    document.body.appendChild(backdrop);
    document.body.appendChild(drawer);

    domRefs = {
        backdrop,
        drawer,
        kicker: drawer.querySelector("[data-cart-kicker]"),
        title: drawer.querySelector("[data-cart-title]"),
        closeBtn: drawer.querySelector("[data-cart-close]"),
        stepBar: drawer.querySelector("[data-cart-stepbar]"),
        step1Pill: drawer.querySelector('[data-step-pill="1"]'),
        step2Pill: drawer.querySelector('[data-step-pill="2"]'),
        step1Dot: drawer.querySelector('[data-step-dot="1"]'),
        step2Dot: drawer.querySelector('[data-step-dot="2"]'),
        step1Label: drawer.querySelector('[data-step-label="1"]'),
        step2Label: drawer.querySelector('[data-step-label="2"]'),
        body: drawer.querySelector("[data-cart-body]"),
        views: {
            empty: drawer.querySelector('[data-cart-view="empty"]'),
            bag: drawer.querySelector('[data-cart-view="bag"]'),
            checkout: drawer.querySelector('[data-cart-view="checkout"]'),
            tracking: drawer.querySelector('[data-cart-view="tracking"]')
        },
        bagWarnings: drawer.querySelector("[data-bag-warnings]"),
        orderTypeGroup: drawer.querySelector("[data-bag-ordertype]"),
        btnDelivery: drawer.querySelector('[data-order-type="Delivery"]'),
        btnPickup: drawer.querySelector('[data-order-type="Pickup"]'),
        bagEta: drawer.querySelector("[data-bag-eta]"),
        bagProgress: drawer.querySelector("[data-bag-progress]"),
        bagProgressText: drawer.querySelector("[data-bag-progress-text]"),
        bagProgressFill: drawer.querySelector("[data-bag-progress-fill]"),
        bagLines: drawer.querySelector("[data-bag-lines]"),
        bagUpsells: drawer.querySelector("[data-bag-upsells]"),
        bagUpsellsTitle: drawer.querySelector("[data-bag-upsells-title]"),
        bagUpsellChips: drawer.querySelector("[data-bag-upsell-chips]"),
        bagTipLabel: drawer.querySelector("[data-bag-tip-label]"),
        bagTipRow: drawer.querySelector("[data-bag-tip-row]"),
        bagTipPreview: drawer.querySelector("[data-bag-tip-preview]"),
        totSubLbl: drawer.querySelector("[data-tot-sub-lbl]"),
        totSubVal: drawer.querySelector("[data-tot-sub-val]"),
        totFeeRow: drawer.querySelector("[data-tot-fee-row]"),
        totFeeLbl: drawer.querySelector("[data-tot-fee-lbl]"),
        totFeeVal: drawer.querySelector("[data-tot-fee-val]"),
        totTipLbl: drawer.querySelector("[data-tot-tip-lbl]"),
        totTipVal: drawer.querySelector("[data-tot-tip-val]"),
        totGrandLbl: drawer.querySelector("[data-tot-grand-lbl]"),
        totGrandVal: drawer.querySelector("[data-tot-grand-val]"),
        bagActions: drawer.querySelector("[data-bag-actions]")
    };

    backdrop.addEventListener("click", closeCartDrawer);
    domRefs.closeBtn.addEventListener("click", closeCartDrawer);

    domRefs.btnDelivery.addEventListener("click", () => updateCartOptions("Delivery", state.tipPercent));
    domRefs.btnPickup.addEventListener("click", () => updateCartOptions("Pickup", state.tipPercent));

    domRefs.bagTipRow.querySelectorAll("[data-tip-pct]").forEach((btn) => {
        btn.addEventListener("click", () => updateCartOptions(state.orderType, Number(btn.dataset.tipPct)));
    });

    drawer.addEventListener("keydown", (e) => {
        if (e.key !== "Tab" || !state.isOpen) return;
        if (window.BrasaOverlays && !window.BrasaOverlays.isTopmost("cart")) return;
        const focusables = [...drawer.querySelectorAll(
            'a[href]:not([hidden]), button:not([disabled]):not([hidden]), input:not([disabled]):not([type="hidden"]):not([hidden]), select:not([disabled]):not([hidden]), textarea:not([disabled]):not([hidden]), [tabindex]:not([tabindex="-1"]):not([hidden])'
        )].filter((el) => el.offsetParent !== null || el === document.activeElement);

        if (focusables.length === 0) return;
        const first = focusables[0];
        const last = focusables[focusables.length - 1];

        if (e.shiftKey && document.activeElement === first) {
            e.preventDefault();
            last.focus();
        } else if (!e.shiftKey && document.activeElement === last) {
            e.preventDefault();
            first.focus();
        }
    });

    return domRefs;
}

export function isCartDrawerOpen() {
    return state.isOpen;
}

export async function openCart(options = {}) {
    return openCartDrawer(options);
}

export async function openCartDrawer(options = {}) {
    const refs = ensureDrawerDom();
    if (cartCloseTimer) {
        window.clearTimeout(cartCloseTimer);
        cartCloseTimer = 0;
    }
    state.returnFocusEl = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    state.isOpen = true;
    state.clearConfirmOpen = false;
    state.checkoutError = "";

    if (options.view) {
        state.view = options.view;
    } else if (state.activeOrderNumber) {
        state.view = "tracking";
    } else if (state.items.length === 0) {
        state.view = "empty";
    } else if (state.view !== "checkout") {
        state.view = "bag";
    }

    refs.drawer.classList.add("is-animating");
    refs.backdrop.classList.add("open");
    refs.drawer.classList.add("open");
    window.BrasaOverlays?.open("cart", {
        element: refs.drawer,
        lockScroll: true,
        onEscape: () => {
            if (state.editingNoteLineId !== null) {
                state.editingNoteLineId = null;
                reconcileBagLines();
                return;
            }
            if (state.clearConfirmOpen) {
                state.clearConfirmOpen = false;
                patchBagStaticControls();
                return;
            }
            closeCartDrawer();
        }
    });
    if (!window.BrasaOverlays) {
        window.BrasaLenis?.stop?.();
    }

    renderActiveDrawerView();

    window.setTimeout(() => {
        refs.drawer.classList.remove("is-animating");
        if (!window.BrasaOverlays || window.BrasaOverlays.isTopmost("cart")) {
            refs.closeBtn?.focus?.();
        }
    }, 300);

    if (state.view === "tracking" && state.activeOrderNumber) {
        await startTrackingPoll(state.activeOrderNumber);
    } else {
        ensureUpsellPoolLoaded();
        if (!isStaffRole()) {
            await syncCartFromServer();
        } else if (state.items.length > 0) {
            await refreshQuote();
        }
    }
}

export function closeCartDrawer() {
    state.isOpen = false;
    state.editingNoteLineId = null;
    state.clearConfirmOpen = false;

    try {
        if (domRefs) {
            domRefs.drawer.classList.add("is-animating");
            domRefs.backdrop.classList.remove("open");
            domRefs.drawer.classList.remove("open");
        }
    } finally {
        window.BrasaOverlays?.close("cart");
        if (document.hidden && state.activeOrderNumber) {
            stopTrackingPoll();
        }
        if (cartCloseTimer) window.clearTimeout(cartCloseTimer);
        cartCloseTimer = window.setTimeout(() => {
            cartCloseTimer = 0;
            domRefs?.drawer?.classList.remove("is-animating");
            if (!window.BrasaOverlays && !document.querySelector(".brasa-modal-backdrop.open, .acc-backdrop.open, .acc-drawer.open, .search-backdrop.open")) {
                window.BrasaLenis?.start?.();
            }
            if (state.returnFocusEl && state.returnFocusEl.isConnected && !window.BrasaOverlays?.hasAnyBlockingOpen?.()) {
                state.returnFocusEl.focus();
            }
            state.returnFocusEl = null;
        }, 280);
    }
}

/* ==========================================================================
   Keyed Reconciliation for Bag Lines & Patching Static Controls (No innerHTML Rebuild)
   ========================================================================== */
function renderCartDietBadgesHtml(line) {
    if (!line || line.isGiftCard) return "";
    const meta = line.menuItemId ? state.itemMetaMap.get(Number(line.menuItemId)) : null;
    const diet = getEffectiveDietState(meta || line, line.dietTags);
    const badges = [];
    if (diet.isVegetarian) {
        badges.push(`<span class="cart-diet-badge is-veg">${DIET_SVG_ICONS.veg}<span>${esc(t("menu.veg"))}</span></span>`);
    }
    if (diet.isSpicy) {
        badges.push(`<span class="cart-diet-badge is-spicy">${DIET_SVG_ICONS.spicy}<span>${esc(t("menu.spicy"))}</span></span>`);
    }
    if (diet.isGlutenFree) {
        badges.push(`<span class="cart-diet-badge is-gf">${DIET_SVG_ICONS.gf}<span>${esc(t("menu.gf"))}</span></span>`);
    }
    return badges.join("");
}

function computeLineStructSignature(line, warningInfo, editingNote) {
    const lang = getLang();
    const optsSig = (line.options || []).map((o) => `${o.id}:${localizeOptionName(o, lang)}`).join("|");
    const meta = line.menuItemId ? state.itemMetaMap.get(Number(line.menuItemId)) : null;
    const dietsSig = line.isGiftCard ? "" : getEffectiveDietState(meta || line, line.dietTags).dietTags.join(",");
    return [
        lang,
        localizeCartItemName(line),
        line.imageUrl || "",
        line.isGiftCard ? "GC" : "D",
        dietsSig,
        line.note || "",
        optsSig,
        warningInfo ? warningInfo.text : "",
        editingNote ? "EDIT" : "VIEW"
    ].join("::");
}

function createOrSyncLineCard(line, existingEntry) {
    const warningInfo = getLineWarning(line);
    const editingNote = state.editingNoteLineId === line.id;
    const structHash = computeLineStructSignature(line, warningInfo, editingNote);
    const effectiveQty = getEffectiveLineQty(line);
    const isPending = state.optimisticQuantities.has(line.id) || state.inFlightLineUpdates.has(line.id);
    const symbol = activeCurrencySymbol();
    const displayLineTotal = state.mode === "staff"
        ? (line.formattedLineTotal || formatServerMoney(line.lineTotal, symbol))
        : formatServerMoney(line.lineTotal, symbol);

    if (existingEntry && existingEntry.structHash === structHash) {
        const el = existingEntry.el;
        el.classList.toggle("is-pending", isPending);
        el.classList.toggle("is-unavailable", Boolean(warningInfo?.isUnavailable));

        const qtySpan = el.querySelector("[data-qty-val]");
        if (qtySpan && qtySpan.textContent !== String(effectiveQty)) {
            qtySpan.textContent = String(effectiveQty);
        }

        const decBtn = el.querySelector("[data-qty-dec]");
        if (decBtn) decBtn.disabled = effectiveQty <= 1;

        const incBtn = el.querySelector("[data-qty-inc]");
        if (incBtn) incBtn.disabled = effectiveQty >= MAX_LINE_QTY;

        const totalEl = el.querySelector("[data-line-total]");
        if (totalEl && totalEl.textContent !== displayLineTotal) {
            totalEl.textContent = displayLineTotal;
        }
        return existingEntry;
    }

    const article = existingEntry?.el || document.createElement("article");
    article.className = `cart-line-item${isPending ? " is-pending" : ""}${warningInfo?.isUnavailable ? " is-unavailable" : ""}`;
    article.dataset.lineId = String(line.lineKey);

    const resolvedUrl = line.isGiftCard ? "" : resolveDishImageUrl(
        (line.menuItemId ? state.itemMetaMap.get(Number(line.menuItemId)) : null) || line
    );
    const displayName = localizeCartItemName(line);

    const mediaHtml = line.isGiftCard
        ? `<div class="cart-giftcard-emblem" aria-hidden="true">
               <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">
                   <rect x="2" y="5" width="20" height="14" rx="2.5" />
                   <line x1="2" y1="10" x2="22" y2="10" />
                   <path d="M7 15h4" />
               </svg>
               <span>${esc(t("cart.giftCardBadge"))}</span>
           </div>`
        : resolvedUrl
            ? `<img class="cart-line-thumb" src="${esc(resolvedUrl)}" alt="${esc(displayName)}" loading="lazy" />
               <div class="cart-line-placeholder" hidden><span class="cart-line-placeholder-title">${esc(displayName)}</span></div>`
            : `<div class="cart-line-placeholder" aria-hidden="true">
                   <span class="cart-line-placeholder-title">${esc(displayName)}</span>
               </div>`;

    const chips = (line.options || []).map((opt) => `<span class="cart-line-chip">${esc(localizeOptionName(opt, getLang()))}</span>`).join("");
    const dietBadgesHtml = renderCartDietBadgesHtml(line);

    const noteAreaHtml = editingNote
        ? `<form class="cart-note-form" data-line-note-form="${line.id}">
               <input type="text"
                      name="note"
                      class="cart-input"
                      maxlength="300"
                      value="${esc(line.note || "")}"
                      placeholder="${esc(t("cart.notePlaceholder"))}" />
               <div class="cart-note-form-actions">
                   <button type="button" class="cart-btn-sm" data-note-cancel>${esc(t("cart.noteCancelBtn"))}</button>
                   <button type="submit" class="cart-btn-sm primary" data-note-save>${esc(t("cart.noteSaveBtn"))}</button>
               </div>
           </form>`
        : `<div class="cart-line-note-row">
               ${line.note ? `<span class="cart-line-note-text">"${esc(line.note)}"</span>` : ""}
               <button type="button" class="cart-note-toggle" data-note-edit="${line.id}">
                   <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                       <path d="M12 20h9" />
                       <path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4Z" />
                   </svg>
                   <span>${esc(line.note ? t("cart.noteEditBtn") : t("cart.noteAddBtn"))}</span>
               </button>
           </div>`;

    article.innerHTML = `
        <div class="cart-line-media">${mediaHtml}</div>
        <div class="cart-line-content">
            <div class="cart-line-top">
                <div class="cart-line-title">${esc(displayName)}</div>
                <strong class="cart-line-price" data-line-total>${esc(displayLineTotal)}</strong>
            </div>
            ${warningInfo?.isUnavailable ? `<span class="cart-unavailable-badge">${esc(t("cart.unavailableBadge"))}</span>` : ""}
            ${warningInfo ? `<div class="cart-line-warning-msg">${esc(warningInfo.text)}</div>` : ""}
            ${dietBadgesHtml ? `<div class="cart-line-badges">${dietBadgesHtml}</div>` : ""}
            ${chips ? `<div class="cart-line-chips">${chips}</div>` : ""}
            ${noteAreaHtml}
            <div class="cart-line-controls">
                <div class="qty-stepper">
                    <button type="button" class="qty-btn" data-qty-dec aria-label="${esc(t("common.decreaseQty"))}" ${effectiveQty <= 1 ? "disabled" : ""}>−</button>
                    <span class="qty-val" data-qty-val>${esc(effectiveQty)}</span>
                    <button type="button" class="qty-btn" data-qty-inc aria-label="${esc(t("common.increaseQty"))}" ${effectiveQty >= MAX_LINE_QTY ? "disabled" : ""}>+</button>
                </div>
                <button type="button" class="cart-remove-btn" data-remove-btn>
                    <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                        <path d="M3 6h18" />
                        <path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6" />
                        <path d="M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />
                    </svg>
                    <span>${esc(t("cart.removeItem"))}</span>
                </button>
            </div>
        </div>
    `;

    article.querySelector(".cart-line-thumb")?.addEventListener("error", (ev) => {
        const img = ev.currentTarget;
        img.hidden = true;
        const ph = img.parentElement?.querySelector(".cart-line-placeholder");
        if (ph) ph.hidden = false;
    }, { once: true });

    article.querySelector("[data-qty-dec]")?.addEventListener("click", () => queueLineQuantityDelta(line.id ?? line.lineKey, -1));
    article.querySelector("[data-qty-inc]")?.addEventListener("click", () => queueLineQuantityDelta(line.id ?? line.lineKey, 1));
    article.querySelector("[data-remove-btn]")?.addEventListener("click", () => removeLineWithUndo(line.id ?? line.lineKey));

    article.querySelector("[data-note-edit]")?.addEventListener("click", () => {
        state.editingNoteLineId = line.id;
        reconcileBagLines();
        article.querySelector("input[name='note']")?.focus();
    });

    article.querySelector("[data-note-cancel]")?.addEventListener("click", () => {
        state.editingNoteLineId = null;
        reconcileBagLines();
    });

    const noteForm = article.querySelector("[data-line-note-form]");
    noteForm?.addEventListener("submit", (e) => {
        e.preventDefault();
        saveLineNote(line.id, noteForm.note.value);
    });

    if (editingNote) {
        noteForm?.addEventListener("keydown", (e) => {
            if (e.key === "Escape") {
                e.stopPropagation();
                state.editingNoteLineId = null;
                reconcileBagLines();
            }
        });
    }

    return { el: article, structHash };
}

function reconcileBagLines() {
    if (!domRefs) return;
    const host = domRefs.bagLines;
    const desiredKeys = new Set(state.items.map((x) => String(x.lineKey)));

    // Remove stale line cards
    for (const [key, entry] of lineElementMap.entries()) {
        if (!desiredKeys.has(key)) {
            entry.el.remove();
            lineElementMap.delete(key);
        }
    }

    // Reconcile or insert keyed line cards in exact order without full innerHTML wipe
    let cursorNode = host.firstElementChild;
    for (const line of state.items) {
        const key = String(line.lineKey);
        const existing = lineElementMap.get(key);
        const nextEntry = createOrSyncLineCard(line, existing);
        lineElementMap.set(key, nextEntry);

        if (nextEntry.el !== cursorNode) {
            host.insertBefore(nextEntry.el, cursorNode);
        } else {
            cursorNode = cursorNode.nextElementSibling;
        }
    }
}

function patchSingleLineRow(lineId) {
    const line = state.items.find((x) => x.id === lineId);
    if (!line || !domRefs) return;
    const entry = lineElementMap.get(String(line.lineKey));
    if (entry) {
        createOrSyncLineCard(line, entry);
    }
}

function patchBagUpsells() {
    if (!domRefs) return;
    const inCartIds = new Set(state.items.filter((x) => !x.isGiftCard).map((x) => Number(x.menuItemId)));
    const prioritySlugs = ["cooler", "tiramisu", "oldf", "choco", "spritz", "fruit", "martini"];
    const picked = [];

    for (const slug of prioritySlugs) {
        const match = state.upsellPool.find((x) => x.slug === slug && !inCartIds.has(Number(x.id)));
        if (match) picked.push(match);
    }
    for (const item of state.upsellPool) {
        if (picked.length >= 5) break;
        if (!inCartIds.has(Number(item.id)) && !picked.some((p) => p.id === item.id)) {
            picked.push(item);
        }
    }

    const hasGiftCard = state.items.some((x) => x.isGiftCard);
    if (picked.length === 0 && hasGiftCard) {
        domRefs.bagUpsells.setAttribute("hidden", "");
        return;
    }

    domRefs.bagUpsells.removeAttribute("hidden");
    domRefs.bagUpsellsTitle.textContent = t("cart.upsellTitle");

    const sig = `${getLang()}|${picked.map((p) => p.id).join(",")}|${hasGiftCard ? "1" : "0"}`;
    if (domRefs.bagUpsellChips.dataset.sig === sig) return;
    domRefs.bagUpsellChips.dataset.sig = sig;

    domRefs.bagUpsellChips.innerHTML = `
        ${picked.map((up) => `
            <button type="button" class="upsell-chip" data-upsell-add="${up.id}">
                + ${esc(localizeCartItemName(up))} (${esc(up.formattedPrice)})
            </button>
        `).join("")}
        ${!hasGiftCard ? `
            <button type="button" class="upsell-chip" data-upsell-gc>
                + ${esc(t("cart.giftCardTitle"))} (${esc(state.giftCardPriceText)})
            </button>
        ` : ""}
    `;

    domRefs.bagUpsellChips.querySelectorAll("[data-upsell-add]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const up = picked.find((x) => x.id === Number(btn.dataset.upsellAdd));
            if (!up) return;
            addToCart({
                menuItemId: up.id,
                quantity: 1,
                note: null,
                donenessOptionId: null,
                sideOptionId: null,
                addOnOptionIds: [],
                imageUrl: resolveDishImageUrl(up)
            }, btn);
        });
    });

    domRefs.bagUpsellChips.querySelector("[data-upsell-gc]")?.addEventListener("click", (e) => {
        addGiftCardToCart(e.currentTarget);
    });
}

function patchBagStaticControls() {
    if (!domRefs) return;
    const sc = state.serverCart;
    const sym = activeCurrencySymbol();
    const isDelivery = state.orderType === "Delivery";

    // Warnings banner
    if (state.warnings.length > 0) {
        const hasUnavailable = state.items.some((i) => getLineWarning(i)?.isUnavailable);
        domRefs.bagWarnings.removeAttribute("hidden");
        domRefs.bagWarnings.innerHTML = `
            <div>${state.warnings.map((w) => `<div>${esc(w)}</div>`).join("")}</div>
            ${hasUnavailable ? `
                <div class="cart-alert-actions">
                    <button type="button" class="cart-btn-sm danger" data-remove-unavail>
                        ${esc(t("cart.removeUnavailableBtn"))}
                    </button>
                </div>
            ` : ""}
        `;
        domRefs.bagWarnings.querySelector("[data-remove-unavail]")?.addEventListener("click", removeUnavailableLines);
    } else {
        domRefs.bagWarnings.setAttribute("hidden", "");
    }

    // Delivery / Pickup segmented buttons
    domRefs.orderTypeGroup.setAttribute("aria-label", t("cart.orderTypeLabel"));
    domRefs.btnDelivery.textContent = t("cart.delivery");
    domRefs.btnDelivery.classList.toggle("active", isDelivery);
    domRefs.btnPickup.textContent = t("cart.pickup");
    domRefs.btnPickup.classList.toggle("active", !isDelivery);

    // ETA line
    const etaMinutes = Number(sc?.etaMinutes || 0);
    if (etaMinutes > 0) {
        domRefs.bagEta.innerHTML = `
            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <circle cx="12" cy="12" r="9" />
                <polyline points="12 7 12 12 15.5 14" />
            </svg>
            <span>${esc(t("cart.etaPrefix"))}<strong>${esc(etaMinutes)}</strong>${esc(t("cart.etaSuffix"))}</span>
        `;
    } else {
        domRefs.bagEta.textContent = "";
    }

    // Free delivery scaleX progress bar (transform scaleX, never width)
    if (isDelivery && sc) {
        domRefs.bagProgress.removeAttribute("hidden");
        const meetsMin = Boolean(sc.meetsMinimum);
        domRefs.bagProgress.classList.toggle("below-min", !meetsMin);
        const remaining = Number(sc.freeDeliveryRemaining ?? 0);
        const ratio = Math.max(0, Math.min(100, Number(sc.freeDeliveryProgressPercent ?? 0))) / 100;

        if (!meetsMin) {
            domRefs.bagProgressText.textContent = `${t("cart.deliveryMinWarning")}${formatServerMoney(sc.minimumDelivery, sym)}`;
        } else if (remaining <= 0) {
            domRefs.bagProgressText.textContent = t("cart.freeDeliveryUnlocked");
        } else {
            domRefs.bagProgressText.textContent = `${t("cart.freeDeliveryRemainingPrefix")}${formatServerMoney(remaining, sym)}${t("cart.freeDeliveryRemainingSuffix")}`;
        }

        domRefs.bagProgressFill.style.transform = `scaleX(${ratio.toFixed(3)})`;
    } else {
        domRefs.bagProgress.setAttribute("hidden", "");
    }

    // Tip selector
    domRefs.bagTipLabel.textContent = t("cart.tipLabel");
    domRefs.bagTipRow.querySelectorAll("[data-tip-pct]").forEach((btn) => {
        const pct = Number(btn.dataset.tipPct);
        if (pct === 0) btn.textContent = t("cart.tipNone");
        btn.classList.toggle("active", state.tipPercent === pct);
    });
    const tipFormatted = sc ? formatServerMoney(sc.tipAmount, sym) : formatServerMoney(0, sym);
    domRefs.bagTipPreview.textContent = tipFormatted;

    // Server-computed Totals
    domRefs.totSubLbl.textContent = t("cart.subtotal");
    domRefs.totSubVal.textContent = sc ? formatServerMoney(sc.subtotal, sym) : formatServerMoney(0, sym);
    domRefs.totFeeRow.style.display = isDelivery ? "flex" : "none";
    domRefs.totFeeLbl.textContent = t("cart.deliveryFee");
    domRefs.totFeeVal.textContent = sc
        ? (Number(sc.deliveryFee || 0) === 0 ? t("cart.free") : formatServerMoney(sc.deliveryFee, sym))
        : "...";
    domRefs.totTipLbl.textContent = `${t("cart.tip")} (${state.tipPercent}%)`;
    domRefs.totTipVal.textContent = tipFormatted;
    domRefs.totGrandLbl.textContent = t("cart.total");
    domRefs.totGrandVal.textContent = sc ? formatServerMoney(sc.total, sym) : formatServerMoney(0, sym);

    // Actions + Inline Clear Confirmation
    if (state.clearConfirmOpen) {
        domRefs.bagActions.innerHTML = `
            <div class="cart-clear-confirm" role="alertdialog">
                <span>${esc(t("cart.clearConfirmPrompt"))}</span>
                <div style="display:flex;gap:0.4rem;">
                    <button type="button" class="cart-btn-sm" data-clear-no>${esc(t("cart.clearConfirmNo"))}</button>
                    <button type="button" class="cart-btn-sm danger" data-clear-yes>${esc(t("cart.clearConfirmYes"))}</button>
                </div>
            </div>
        `;
        domRefs.bagActions.querySelector("[data-clear-no]")?.addEventListener("click", () => {
            state.clearConfirmOpen = false;
            patchBagStaticControls();
        });
        domRefs.bagActions.querySelector("[data-clear-yes]")?.addEventListener("click", confirmClearCart);
    } else {
        domRefs.bagActions.innerHTML = `
            <div class="cart-actions-row">
                <button type="button" class="btn btn-fire" style="flex:1;" data-go-checkout>
                    ${esc(t("cart.proceedCheckoutBtn"))} · ${esc(sc ? formatServerMoney(sc.total, sym) : "")}
                </button>
                <button type="button" class="cart-remove-btn" data-ask-clear>
                    ${esc(t("cart.clearBag"))}
                </button>
            </div>
        `;
        domRefs.bagActions.querySelector("[data-ask-clear]")?.addEventListener("click", () => {
            state.clearConfirmOpen = true;
            patchBagStaticControls();
        });
        domRefs.bagActions.querySelector("[data-go-checkout]")?.addEventListener("click", async () => {
            await flushPendingQuantityUpdates();
            enterCheckoutStep(1);
        });
    }
}

/* ==========================================================================
   Empty State & 2-Step Checkout Flow
   ========================================================================== */
function renderEmptyView() {
    if (!domRefs) return;
    const savedTrack = readTrackLaterOrder();
    domRefs.views.empty.innerHTML = `
        <div class="cart-empty-state">
            <div class="cart-empty-illus" aria-hidden="true">
                <svg width="42" height="42" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round">
                    <path d="M6 2 3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4Z" />
                    <line x1="3" y1="6" x2="21" y2="6" />
                    <path d="M16 10a4 4 0 0 1-8 0" />
                </svg>
            </div>
            <h3 class="display-heading cart-empty-title">${esc(t("cart.emptyTitle"))}</h3>
            <p class="cart-empty-body">${esc(t("cart.emptyBody"))}</p>
            <div class="cart-empty-actions">
                <button type="button" class="btn btn-fire btn-sm" data-empty-browse>${esc(t("cart.browseMenu"))}</button>
                <button type="button" class="btn btn-outline-light btn-sm" data-empty-giftcard>
                    + ${esc(t("cart.giftCardTitle"))} (${esc(state.giftCardPriceText)})
                </button>
            </div>
            ${savedTrack ? `
                <button type="button" class="cart-btn-sm" data-resume-track="${esc(savedTrack)}">
                    ${esc(t("cart.resumeTrackingBtn"))}${esc(savedTrack)}
                </button>
            ` : ""}
        </div>
    `;

    domRefs.views.empty.querySelector("[data-empty-browse]")?.addEventListener("click", () => {
        closeCartDrawer();
        const menuEl = document.getElementById("menu");
        if (window.BrasaLenis && menuEl) {
            window.setTimeout(() => window.BrasaLenis.scrollTo(menuEl, { offset: -72 }), 120);
        } else {
            menuEl?.scrollIntoView({ behavior: "smooth", block: "start" });
        }
    });

    domRefs.views.empty.querySelector("[data-empty-giftcard]")?.addEventListener("click", (e) => {
        addGiftCardToCart(e.currentTarget);
    });

    domRefs.views.empty.querySelector("[data-resume-track]")?.addEventListener("click", async (e) => {
        const orderNum = e.currentTarget.dataset.resumeTrack;
        if (!orderNum) return;
        state.activeOrderNumber = orderNum;
        state.view = "tracking";
        renderActiveDrawerView();
        await startTrackingPoll(orderNum);
    });
}

function syncDraftDefaultsFromProfile() {
    const user = getCurrentUser();
    const profile = getCurrentProfile();
    const addresses = Array.isArray(profile?.addresses) ? profile.addresses : [];

    if (!state.checkoutDraft.customerName) {
        state.checkoutDraft.customerName = profile?.fullName || user?.fullName || "";
    }
    if (!state.checkoutDraft.customerPhone) {
        state.checkoutDraft.customerPhone = profile?.phone || "";
    }
    if (!state.checkoutDraft.customerEmail) {
        state.checkoutDraft.customerEmail = profile?.email || user?.email || "";
    }
    if (!state.checkoutDraft.selectedAddressId && addresses.length > 0) {
        const def = addresses.find((a) => a.isDefault) || addresses[0];
        if (def) state.checkoutDraft.selectedAddressId = String(def.id);
    }
}

function enterCheckoutStep(stepNum) {
    state.checkoutStep = stepNum === 2 ? 2 : 1;
    state.view = "checkout";
    state.checkoutError = "";
    state.checkoutFieldErrors = {};
    syncDraftDefaultsFromProfile();
    renderActiveDrawerView();
}

function paymentLabelFor(method) {
    if (method === "CashOnDelivery") return t("cart.payCashOnDelivery");
    if (method === "PayAtPickup") return t("cart.payAtPickup");
    return t("cart.payCardOnDelivery");
}

function renderCheckoutView() {
    if (!domRefs) return;
    const host = domRefs.views.checkout;
    syncDraftDefaultsFromProfile();

    const user = getCurrentUser();
    const profile = getCurrentProfile();
    const addresses = Array.isArray(profile?.addresses) ? profile.addresses : [];
    const sc = state.serverCart;
    const sym = activeCurrencySymbol();
    const isDelivery = state.orderType === "Delivery";
    const draft = state.checkoutDraft;

    // Step 2: Confirm screen
    if (state.checkoutStep === 2) {
        const chosenAddr = isDelivery
            ? (user && !draft.useCustomAddress
                ? addresses.find((a) => String(a.id) === String(draft.selectedAddressId))
                : null)
            : null;
        const addressDisplay = !isDelivery
            ? t("cart.confirmPickupLocation")
            : chosenAddr
                ? `${chosenAddr.label}: ${chosenAddr.line1}${chosenAddr.line2 ? `, ${chosenAddr.line2}` : ""}`
                : draft.deliveryAddress;

        host.innerHTML = `
            <div class="cart-confirm-card">
                <h3 class="display-heading cart-confirm-heading">${esc(t("cart.confirmHeading"))}</h3>
                <div class="cart-confirm-kv">
                    <span>${esc(t("cart.confirmFulfillment"))}</span>
                    <strong>${esc(isDelivery ? t("cart.delivery") : t("cart.pickup"))}${sc?.etaMinutes ? ` · ~${esc(sc.etaMinutes)} ${esc(t("menu.prepTime"))}` : ""}</strong>
                </div>
                <div class="cart-confirm-kv">
                    <span>${esc(t("cart.confirmRecipient"))}</span>
                    <strong>${esc(draft.customerName)} · ${esc(draft.customerPhone)}</strong>
                </div>
                ${draft.customerEmail ? `
                    <div class="cart-confirm-kv">
                        <span>${esc(t("contact.emailLabel"))}</span>
                        <strong>${esc(draft.customerEmail)}</strong>
                    </div>
                ` : ""}
                <div class="cart-confirm-kv">
                    <span>${esc(t("cart.confirmAddress"))}</span>
                    <strong>${esc(addressDisplay)}</strong>
                </div>
                <div class="cart-confirm-kv">
                    <span>${esc(t("cart.confirmPayment"))}</span>
                    <strong>${esc(paymentLabelFor(draft.paymentMethod))}</strong>
                </div>
                ${draft.notes ? `
                    <div class="cart-confirm-kv">
                        <span>${esc(t("cart.notesLabel"))}</span>
                        <strong>${esc(draft.notes)}</strong>
                    </div>
                ` : ""}
            </div>

            <div class="cart-totals-box">
                <div class="cart-section-label" style="margin-bottom:0.2rem;">${esc(t("cart.confirmItemsHeading"))}</div>
                ${state.items.map((it) => `
                    <div class="cart-total-row">
                        <span>${esc(it.quantity)}x ${esc(localizeCartItemName(it))}</span>
                        <span>${esc(state.mode === "staff" ? (it.formattedLineTotal || formatServerMoney(it.lineTotal, sym)) : formatServerMoney(it.lineTotal, sym))}</span>
                    </div>
                `).join("")}
                ${sc ? `
                    <div class="cart-total-row" style="margin-top:0.25rem;padding-top:0.4rem;border-top:1px solid var(--border-dark);">
                        <span>${esc(t("cart.subtotal"))}</span>
                        <span>${esc(formatServerMoney(sc.subtotal, sym))}</span>
                    </div>
                    ${isDelivery ? `
                        <div class="cart-total-row">
                            <span>${esc(t("cart.deliveryFee"))}</span>
                            <span>${esc(Number(sc.deliveryFee || 0) === 0 ? t("cart.free") : formatServerMoney(sc.deliveryFee, sym))}</span>
                        </div>
                    ` : ""}
                    <div class="cart-total-row">
                        <span>${esc(t("cart.tip"))} (${state.tipPercent}%)</span>
                        <span>${esc(formatServerMoney(sc.tipAmount, sym))}</span>
                    </div>
                    <div class="cart-total-row grand">
                        <span>${esc(t("cart.total"))}</span>
                        <span>${esc(formatServerMoney(sc.total, sym))}</span>
                    </div>
                ` : ""}
            </div>

            ${state.checkoutError ? `<div class="cart-alert-box" role="alert">${esc(state.checkoutError)}</div>` : ""}

            <div class="cart-actions-row">
                <button type="button" class="btn btn-outline-light btn-sm" data-back-step1 ${state.isSubmitting ? "disabled" : ""}>
                    ${esc(t("cart.editDetails"))}
                </button>
                <button type="button" class="btn btn-fire" style="flex:1;" data-submit-order ${state.isSubmitting ? "disabled" : ""}>
                    ${esc(state.isSubmitting ? t("cart.placingOrder") : t("cart.placeOrder"))}
                </button>
            </div>
        `;

        host.querySelector("[data-back-step1]")?.addEventListener("click", () => {
            state.checkoutStep = 1;
            state.checkoutError = "";
            renderActiveDrawerView();
        });
        host.querySelector("[data-submit-order]")?.addEventListener("click", submitFinalOrder);
        return;
    }

    // Step 1: Details screen
    const fe = state.checkoutFieldErrors || {};
    const usingSavedPicker = isDelivery && Boolean(user && user.role === "Customer");
    const payMethods = [
        { id: "CardOnDelivery", label: t("cart.payCardOnDelivery") },
        { id: "CashOnDelivery", label: t("cart.payCashOnDelivery") },
        { id: "PayAtPickup", label: t("cart.payAtPickup") }
    ];

    host.innerHTML = `
        ${!user ? `
            <div class="cart-guest-hint">
                <span>${esc(t("cart.guestSignInHint"))}</span>
                <button type="button" class="cart-btn-sm primary" data-checkout-signin>${esc(t("cart.signInBtn"))}</button>
            </div>
        ` : ""}

        <form class="cart-form" data-checkout-step1-form novalidate>
            <label class="cart-field">
                <span>${esc(t("cart.nameLabel"))}</span>
                <input type="text" name="customerName" class="cart-input ${fe.customerName ? "is-invalid" : ""}"
                       value="${esc(draft.customerName)}" maxlength="120" required
                       placeholder="${esc(t("cart.namePlaceholder"))}" />
                ${fe.customerName ? `<span class="cart-field-error">${esc(fe.customerName)}</span>` : ""}
            </label>

            <label class="cart-field">
                <span>${esc(t("cart.phoneLabel"))}</span>
                <input type="tel" name="customerPhone" class="cart-input ${fe.customerPhone ? "is-invalid" : ""}"
                       value="${esc(draft.customerPhone)}" maxlength="40" required
                       placeholder="${esc(t("cart.phonePlaceholder"))}" />
                ${fe.customerPhone ? `<span class="cart-field-error">${esc(fe.customerPhone)}</span>` : ""}
            </label>

            <label class="cart-field">
                <span>${esc(t("cart.emailLabel"))}</span>
                <input type="email" name="customerEmail" class="cart-input ${fe.customerEmail ? "is-invalid" : ""}"
                       value="${esc(draft.customerEmail)}" maxlength="160"
                       placeholder="${esc(t("cart.emailPlaceholder"))}" />
                ${fe.customerEmail ? `<span class="cart-field-error">${esc(fe.customerEmail)}</span>` : ""}
            </label>

            ${usingSavedPicker ? `
                <div class="cart-field">
                    <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;flex-wrap:wrap;">
                        <span>${esc(t("cart.pickAddressLabel"))}</span>
                        <button type="button" class="cart-note-toggle" data-toggle-add-addr>
                            ${esc(t("cart.addNewAddressBtn"))}
                        </button>
                    </div>

                    ${addresses.length > 0 ? `
                        <div class="cart-addr-list">
                            ${addresses.map((addr) => {
                                const active = !draft.useCustomAddress && String(addr.id) === String(draft.selectedAddressId);
                                return `
                                    <label class="cart-addr-card ${active ? "active" : ""}">
                                        <input type="radio" name="savedAddressChoice" value="${addr.id}" ${active ? "checked" : ""} />
                                        <span style="min-width:0;">
                                            <strong style="display:block;color:var(--light);">${esc(addr.label)}</strong>
                                            <span style="color:var(--light-muted);">${esc(addr.line1)}${addr.line2 ? `, ${esc(addr.line2)}` : ""}</span>
                                        </span>
                                    </label>
                                `;
                            }).join("")}
                            <label class="cart-addr-card ${draft.useCustomAddress ? "active" : ""}">
                                <input type="radio" name="savedAddressChoice" value="custom" ${draft.useCustomAddress ? "checked" : ""} />
                                <span>${esc(t("cart.useCustomAddressBtn"))}</span>
                            </label>
                        </div>
                    ` : ""}
                </div>

                ${state.addAddressOpen ? `
                    <div class="cart-add-addr-panel" data-inline-add-addr>
                        <input type="text" class="cart-input" data-new-addr-label maxlength="60" placeholder="${esc(t("cart.addrLabelPlaceholder"))}" />
                        <input type="text" class="cart-input" data-new-addr-line1 maxlength="200" placeholder="${esc(t("cart.addrLine1Placeholder"))}" />
                        <input type="text" class="cart-input" data-new-addr-line2 maxlength="120" placeholder="${esc(t("cart.addrLine2Placeholder"))}" />
                        <input type="text" class="cart-input" data-new-addr-instr maxlength="240" placeholder="${esc(t("cart.addrInstructionsPlaceholder"))}" />
                        ${state.addAddressError ? `<span class="cart-field-error">${esc(state.addAddressError)}</span>` : ""}
                        <div style="display:flex;justify-content:flex-end;gap:0.45rem;">
                            <button type="button" class="cart-btn-sm" data-cancel-new-addr>${esc(t("cart.noteCancelBtn"))}</button>
                            <button type="button" class="cart-btn-sm primary" data-save-new-addr ${state.addAddressSaving ? "disabled" : ""}>
                                ${esc(state.addAddressSaving ? t("cart.savingAddressBtn") : t("cart.saveAddressBtn"))}
                            </button>
                        </div>
                    </div>
                ` : ""}
            ` : ""}

            ${isDelivery && (!usingSavedPicker || addresses.length === 0 || draft.useCustomAddress) ? `
                <label class="cart-field">
                    <span>${esc(t("cart.addressLabel"))}</span>
                    <input type="text" name="deliveryAddress" class="cart-input ${fe.deliveryAddress ? "is-invalid" : ""}"
                           value="${esc(draft.deliveryAddress)}" maxlength="300" required
                           placeholder="${esc(t("cart.addressPlaceholder"))}" />
                    ${fe.deliveryAddress ? `<span class="cart-field-error">${esc(fe.deliveryAddress)}</span>` : ""}
                </label>
            ` : ""}

            <div class="cart-field">
                <span>${esc(t("cart.paymentMethodLabel"))}</span>
                <div class="cart-pay-grid" role="radiogroup">
                    ${payMethods.map((pm) => `
                        <button type="button" class="cart-pay-card ${draft.paymentMethod === pm.id ? "active" : ""}"
                                data-pay-opt="${pm.id}" aria-checked="${draft.paymentMethod === pm.id ? "true" : "false"}" role="radio">
                            <span>${esc(pm.label)}</span>
                        </button>
                    `).join("")}
                </div>
            </div>

            <label class="cart-field">
                <span>${esc(t("cart.notesLabel"))}</span>
                <textarea name="notes" rows="2" class="cart-input" maxlength="500"
                          placeholder="${esc(t("cart.notesPlaceholder"))}">${esc(draft.notes)}</textarea>
            </label>

            ${isDelivery && sc && !sc.meetsMinimum ? `
                <div class="cart-alert-box warn" role="status">
                    <div>${esc(t("cart.validationMinPrefix"))}${esc(formatServerMoney(sc.minimumDelivery, sym))}</div>
                    <div class="cart-alert-actions">
                        <button type="button" class="cart-btn-sm primary" data-switch-pickup>
                            ${esc(t("cart.pickup"))}
                        </button>
                    </div>
                </div>
            ` : ""}

            ${state.checkoutError ? `<div class="cart-alert-box" role="alert">${esc(state.checkoutError)}</div>` : ""}

            <div class="cart-actions-row">
                <button type="button" class="btn btn-outline-light btn-sm" data-back-bag>${esc(t("cart.backToBag"))}</button>
                <button type="submit" class="btn btn-fire" style="flex:1;" data-to-step2>
                    ${esc(t("cart.continueToConfirm"))}
                </button>
            </div>
        </form>
    `;

    host.querySelector("[data-checkout-signin]")?.addEventListener("click", () => {
        window.BrasaAccount?.openSignIn?.();
    });

    const form = host.querySelector("[data-checkout-step1-form]");
    const persistDraftInputs = () => {
        if (!form) return;
        draft.customerName = form.customerName?.value ?? draft.customerName;
        draft.customerPhone = form.customerPhone?.value ?? draft.customerPhone;
        draft.customerEmail = form.customerEmail?.value ?? draft.customerEmail;
        if (form.deliveryAddress) draft.deliveryAddress = form.deliveryAddress.value;
        draft.notes = form.notes?.value ?? draft.notes;
    };

    form?.querySelectorAll("input, textarea").forEach((inp) => {
        inp.addEventListener("input", persistDraftInputs);
    });

    host.querySelectorAll('input[name="savedAddressChoice"]').forEach((radio) => {
        radio.addEventListener("change", () => {
            persistDraftInputs();
            if (radio.value === "custom") {
                draft.useCustomAddress = true;
            } else {
                draft.useCustomAddress = false;
                draft.selectedAddressId = radio.value;
            }
            renderCheckoutView();
        });
    });

    host.querySelector("[data-toggle-add-addr]")?.addEventListener("click", () => {
        persistDraftInputs();
        state.addAddressOpen = !state.addAddressOpen;
        state.addAddressError = "";
        renderCheckoutView();
    });

    host.querySelector("[data-cancel-new-addr]")?.addEventListener("click", () => {
        state.addAddressOpen = false;
        state.addAddressError = "";
        renderCheckoutView();
    });

    host.querySelector("[data-save-new-addr]")?.addEventListener("click", async () => {
        persistDraftInputs();
        const label = (host.querySelector("[data-new-addr-label]")?.value || "").trim();
        const line1 = (host.querySelector("[data-new-addr-line1]")?.value || "").trim();
        const line2 = (host.querySelector("[data-new-addr-line2]")?.value || "").trim();
        const instructions = (host.querySelector("[data-new-addr-instr]")?.value || "").trim();

        if (!label || line1.length < 5) {
            state.addAddressError = t("cart.addrSaveValidation");
            renderCheckoutView();
            return;
        }

        state.addAddressSaving = true;
        state.addAddressError = "";
        renderCheckoutView();

        try {
            const created = await apiFetch("/api/me/addresses", {
                method: "POST",
                body: JSON.stringify({
                    label,
                    line1,
                    line2: line2 || null,
                    instructions: instructions || null,
                    isDefault: addresses.length === 0
                })
            });
            await window.BrasaAccount?.refreshProfile?.();
            if (created?.id) {
                draft.selectedAddressId = String(created.id);
                draft.useCustomAddress = false;
            }
            state.addAddressOpen = false;
            state.addAddressSaving = false;
            showToast(t("cart.addrSaveSuccess"));
            renderCheckoutView();
        } catch (err) {
            state.addAddressSaving = false;
            state.addAddressError = extractProblemMessage(err?.payload) || err.message;
            renderCheckoutView();
        }
    });

    host.querySelectorAll("[data-pay-opt]").forEach((btn) => {
        btn.addEventListener("click", () => {
            persistDraftInputs();
            draft.paymentMethod = btn.dataset.payOpt;
            draft.paymentTouched = true;
            renderCheckoutView();
        });
    });

    host.querySelector("[data-switch-pickup]")?.addEventListener("click", async () => {
        persistDraftInputs();
        await updateCartOptions("Pickup", state.tipPercent);
        renderCheckoutView();
    });

    host.querySelector("[data-back-bag]")?.addEventListener("click", () => {
        persistDraftInputs();
        state.view = "bag";
        state.checkoutStep = 1;
        state.checkoutError = "";
        renderActiveDrawerView();
    });

    form?.addEventListener("submit", (e) => {
        e.preventDefault();
        persistDraftInputs();

        const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        const errs = {};
        const name = draft.customerName.trim();
        const phone = draft.customerPhone.trim();
        const email = draft.customerEmail.trim();
        const needsInlineAddr = isDelivery && (!usingSavedPicker || addresses.length === 0 || draft.useCustomAddress);

        if (name.length < 2) errs.customerName = t("cart.validationName");
        if (phone.length < 5) errs.customerPhone = t("cart.validationPhone");
        if (email && !emailPattern.test(email)) errs.customerEmail = t("cart.validationEmail");
        if (needsInlineAddr && draft.deliveryAddress.trim().length < 5) {
            errs.deliveryAddress = t("cart.validationAddress");
        }

        state.checkoutFieldErrors = errs;
        state.checkoutError = "";
        if (Object.keys(errs).length > 0) {
            renderCheckoutView();
            const firstErrKey = Object.keys(errs)[0];
            host.querySelector(`[name="${firstErrKey}"]`)?.focus();
            return;
        }

        state.checkoutStep = 2;
        renderActiveDrawerView();
    });
}

async function submitFinalOrder() {
    if (state.isSubmitting) return;
    state.isSubmitting = true;
    state.checkoutError = "";
    renderCheckoutView();

    const user = getCurrentUser();
    const profile = getCurrentProfile();
    const addresses = Array.isArray(profile?.addresses) ? profile.addresses : [];
    const draft = state.checkoutDraft;
    const isDelivery = state.orderType === "Delivery";
    const useSaved = Boolean(isDelivery && user && user.role === "Customer" && !draft.useCustomAddress && addresses.length > 0 && draft.selectedAddressId);

    try {
        let orderNumber = "";
        if (state.mode === "staff") {
            const createdOrder = await apiFetch("/api/orders", {
                method: "POST",
                scopeKey: "checkout",
                body: JSON.stringify({
                    orderType: state.orderType,
                    customerName: draft.customerName.trim(),
                    customerPhone: draft.customerPhone.trim(),
                    customerEmail: draft.customerEmail.trim() || null,
                    deliveryAddress: isDelivery ? draft.deliveryAddress.trim() : null,
                    deliveryNotes: draft.notes.trim() || null,
                    tipPercent: state.tipPercent,
                    items: buildStaffQuotePayload().items
                })
            });
            orderNumber = createdOrder.orderNumber;
            state.lastCheckoutResult = {
                orderNumber: createdOrder.orderNumber,
                estimatedMinutes: createdOrder.estimatedMinutes,
                formattedTotal: createdOrder.formattedTotal,
                giftCardCodes: (createdOrder.giftCards || []).map((g) => g.code)
            };
            persistStaffFallback();
        } else {
            const res = await cartRequest("/api/cart/checkout", {
                method: "POST",
                scopeKey: "checkout",
                body: JSON.stringify({
                    orderType: state.orderType,
                    tipPercent: state.tipPercent,
                    customerName: draft.customerName.trim(),
                    phone: draft.customerPhone.trim(),
                    email: draft.customerEmail.trim() || null,
                    addressId: useSaved ? Number(draft.selectedAddressId) : null,
                    address: isDelivery && !useSaved ? draft.deliveryAddress.trim() : null,
                    notes: draft.notes.trim() || null,
                    paymentMethod: draft.paymentMethod
                })
            });
            orderNumber = res.orderNumber;
            state.lastCheckoutResult = res;
            clearCartToken();
        }

        state.items = [];
        state.serverCart = null;
        state.warnings = [];
        clearAllDebounceTimers();
        state.optimisticQuantities.clear();
        state.activeOrderNumber = orderNumber;
        if (!user) {
            saveTrackLaterOrder(orderNumber);
        }
        state.view = "tracking";
        state.checkoutStep = 1;
        state.isSubmitting = false;

        updateCartBadge(true);
        notifyCartListeners();
        showToast(t("cart.orderPlacedToast"));
        announceLive(`${t("tracking.orderPrefix")}${orderNumber}`);
        window.BrasaEvents?.emit("brasa:orderPlaced", { orderNumber });
        if (!window.BrasaEvents) {
            window.dispatchEvent(new CustomEvent("brasa:orderPlaced", { detail: { orderNumber } }));
        }

        renderActiveDrawerView();
        await startTrackingPoll(orderNumber);
    } catch (err) {
        state.isSubmitting = false;
        if (err?.name === "AbortError") return;
        state.checkoutError = extractProblemMessage(err?.payload) || err.message || t("common.errorGeneric");
        renderCheckoutView();
    } finally {
        state.isSubmitting = false;
    }
}

/* ==========================================================================
   Live Order Tracking (Poll GET /api/orders/track/{number} Every 2.2s)
   ========================================================================== */
function stopTrackingPoll() {
    if (trackingTimerId) {
        window.clearTimeout(trackingTimerId);
        trackingTimerId = null;
    }
}

function clearTrackingState(persistClear = true) {
    state.activeOrderNumber = null;
    state.trackingData = null;
    state.lastCheckoutResult = null;
    stopTrackingPoll();
    if (persistClear) {
        saveTrackLaterOrder("");
    }
}

async function startTrackingPoll(orderNumber) {
    if (!orderNumber) return;
    stopTrackingPoll();

    const tick = async () => {
        if (state.activeOrderNumber !== orderNumber) return;
        if (!state.isOpen && document.hidden) {
            stopTrackingPoll();
            return;
        }
        if (trackingPollInFlight) return;
        trackingPollInFlight = true;

        try {
            const data = await cartRequest(`/api/orders/track/${encodeURIComponent(orderNumber)}`, {
                scopeKey: "track"
            });
            trackingPollInFlight = false;
            if (state.activeOrderNumber !== orderNumber) return;
            state.trackingData = data;
            if (state.isOpen && state.view === "tracking") {
                renderTrackingView();
            }

            const status = data?.order?.status;
            if (status && TERMINAL_ORDER_STATUSES.has(status)) {
                stopTrackingPoll();
                return;
            }
        } catch (err) {
            trackingPollInFlight = false;
            if (err?.name === "AbortError") return;
        }

        if (state.activeOrderNumber === orderNumber && !(!state.isOpen && document.hidden)) {
            trackingTimerId = window.setTimeout(tick, TRACKING_POLL_MS);
        }
    };

    await tick();
}

function renderTrackingView() {
    if (!domRefs) return;
    const host = domRefs.views.tracking;
    const orderNum = state.activeOrderNumber || state.lastCheckoutResult?.orderNumber || "";
    const data = state.trackingData;
    const order = data?.order;
    const steps = Array.isArray(data?.steps) ? data.steps : [];
    const status = order?.status || state.lastCheckoutResult?.status || "";
    const isTerminal = TERMINAL_ORDER_STATUSES.has(status);
    const isCancelled = status === "Cancelled";
    const user = getCurrentUser();
    const isCustomer = Boolean(user && user.role === "Customer");

    const giftCards = order?.giftCards && order.giftCards.length > 0
        ? order.giftCards
        : (state.lastCheckoutResult?.giftCardCodes || []).map((code) => ({
            code,
            formattedInitialAmount: state.giftCardPriceText
        }));

    const etaMinutes = order?.estimatedMinutes || state.lastCheckoutResult?.estimatedMinutes || 0;
    const etaClock = formatShortClock(state.lastCheckoutResult?.etaUtc);

    host.innerHTML = `
        <div class="tracker-card">
            <div class="tracker-head">
                <div>
                    <div class="section-kicker" style="margin-bottom:0.18rem;">${esc(t("tracking.kicker"))}</div>
                    <h3 class="display-heading tracker-order-num">${esc(t("tracking.orderPrefix"))}${esc(orderNum)}</h3>
                </div>
                <span class="menu-badge ${isCancelled ? "" : "menu-badge-fire"}">
                    ${esc(isCancelled ? t("tracking.cancelledBanner") : isTerminal ? t("tracking.completedBanner") : t("tracking.livePulse"))}
                </span>
            </div>

            <div class="tracker-meta">
                ${order ? (
                    order.orderType === "Delivery" && order.deliveryAddress
                        ? `${esc(t("tracking.fulfillmentDelivery"))}: <strong>${esc(order.deliveryAddress)}</strong>`
                        : `${esc(t("tracking.fulfillmentPickup"))}`
                ) : esc(t("common.loading"))}
                ${etaMinutes ? ` · ${esc(t("tracking.etaLabel"))}: ~${esc(etaMinutes)} ${esc(t("menu.prepTime"))}` : ""}
                ${etaClock ? ` · ${esc(t("tracking.etaClockLabel"))}: <strong>${esc(etaClock)}</strong>` : ""}
            </div>

            <div class="tracker-steps" role="list">
                ${steps.map((step, idx) => `
                    <div class="tracker-step ${step.isCompleted ? "done" : ""} ${step.isCurrent ? "current" : ""}" role="listitem">
                        <div class="tracker-step-left">
                            <span class="tracker-dot" aria-hidden="true"></span>
                            <span style="font-weight:${step.isCurrent ? "700" : "500"};font-size:0.88rem;">
                                ${esc(idx + 1)}. ${esc(localizeTrackingStepLabel(step))}
                            </span>
                        </div>
                        ${step.completedAtUtc ? `<span class="tracker-step-time">${esc(formatShortClock(step.completedAtUtc))}</span>` : ""}
                    </div>
                `).join("")}
            </div>

            ${giftCards.length > 0 ? `
                <div class="giftcard-issued-box">
                    <strong style="font-size:0.84rem;">${esc(t("tracking.giftCardsTitle"))}</strong>
                    ${giftCards.map((gc) => `
                        <div class="giftcard-code-row">
                            <span class="giftcard-code-pill">${esc(gc.code)}</span>
                            <div style="display:flex;align-items:center;gap:0.45rem;">
                                ${gc.formattedInitialAmount ? `<span style="font-size:0.84rem;">${esc(gc.formattedInitialAmount)}</span>` : ""}
                                <button type="button" class="cart-btn-sm" data-copy-gc="${esc(gc.code)}">${esc(t("tracking.copyCodeBtn"))}</button>
                            </div>
                        </div>
                    `).join("")}
                </div>
            ` : ""}

            ${order ? `
                <div class="cart-totals-box">
                    <strong style="font-size:0.78rem;text-transform:uppercase;letter-spacing:0.08em;color:var(--light-muted);">
                        ${esc(t("tracking.itemsTitle"))}
                    </strong>
                    ${(order.items || []).map((line) => `
                        <div class="cart-total-row">
                            <span>${esc(line.quantity)}x ${esc(localizeCartItemName(line))}</span>
                            <span>${esc(line.formattedLineTotal)}</span>
                        </div>
                    `).join("")}
                    <div class="cart-total-row grand">
                        <span>${esc(t("cart.total"))}</span>
                        <span>${esc(order.formattedTotal)}</span>
                    </div>
                </div>
            ` : ""}

            <div class="tracker-actions">
                ${isCustomer ? `
                    <button type="button" class="btn btn-fire btn-sm" data-view-my-orders>
                        ${esc(t("tracking.viewInOrdersBtn"))}
                    </button>
                ` : `
                    <button type="button" class="btn btn-fire btn-sm" data-track-later>
                        ${esc(t("tracking.trackLaterBtn"))}
                    </button>
                `}
                <button type="button" class="btn btn-outline-light btn-sm" data-tracker-new>
                    ${esc(t("tracking.startNewOrder"))}
                </button>
            </div>
        </div>
    `;

    host.querySelectorAll("[data-copy-gc]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const code = btn.dataset.copyGc;
            if (!code) return;
            navigator.clipboard?.writeText?.(code);
            showToast(t("tracking.copiedCodeToast"));
        });
    });

    host.querySelector("[data-view-my-orders]")?.addEventListener("click", () => {
        closeCartDrawer();
        openAccount("orders");
    });

    host.querySelector("[data-track-later]")?.addEventListener("click", () => {
        saveTrackLaterOrder(orderNum);
        showToast(t("tracking.trackLaterSavedToast"));
        closeCartDrawer();
    });

    host.querySelector("[data-tracker-new]")?.addEventListener("click", () => {
        clearTrackingState(true);
        state.view = state.items.length === 0 ? "empty" : "bag";
        renderActiveDrawerView();
    });
}

/* ==========================================================================
   Main Drawer View Switcher
   ========================================================================== */
function renderActiveDrawerView() {
    const refs = ensureDrawerDom();
    refs.kicker.textContent = t("cart.kicker");
    refs.title.textContent = t("cart.title");
    refs.closeBtn.setAttribute("aria-label", t("cart.closeAria"));

    if (state.view === "checkout") {
        refs.stepBar.removeAttribute("hidden");
        refs.step1Label.textContent = t("cart.step1Title");
        refs.step2Label.textContent = t("cart.step2Title");
        refs.step1Pill.classList.toggle("active", state.checkoutStep === 1);
        refs.step1Pill.classList.toggle("done", state.checkoutStep === 2);
        refs.step1Dot.innerHTML = state.checkoutStep === 2 ? "&#10003;" : "1";
        refs.step2Pill.classList.toggle("active", state.checkoutStep === 2);
    } else {
        refs.stepBar.setAttribute("hidden", "");
    }

    Object.entries(refs.views).forEach(([key, section]) => {
        section.toggleAttribute("hidden", key !== state.view);
    });

    if (state.view === "empty") {
        renderEmptyView();
    } else if (state.view === "bag") {
        reconcileBagLines();
        patchBagUpsells();
        patchBagStaticControls();
    } else if (state.view === "checkout") {
        renderCheckoutView();
    } else if (state.view === "tracking") {
        renderTrackingView();
    }
}

/* ==========================================================================
   Staff Fallback Mode (Admin/SuperAdmin cannot own customer cart on /api/cart)
   ========================================================================== */
function persistStaffFallback() {
    if (state.mode !== "staff") return;
    try {
        localStorage.setItem(STAFF_FALLBACK_KEY, JSON.stringify({
            items: state.items,
            orderType: state.orderType,
            tipPercent: state.tipPercent
        }));
    } catch {
        // Storage unavailable
    }
}

function buildStaffQuotePayload() {
    return {
        orderType: state.orderType,
        tipPercent: state.tipPercent,
        items: state.items.map((item) => ({
            menuItemId: item.isGiftCard ? null : item.menuItemId,
            isGiftCard: Boolean(item.isGiftCard),
            quantity: Number(item.quantity || 1),
            selectedOptionIds: item.isGiftCard ? [] : (item.selectedOptionIds || []),
            specialInstructions: item.specialInstructions || null
        }))
    };
}

function addStaffFallbackItem(payload, sourceElement, imgUrl) {
    state.mode = "staff";
    const key = `staff:${payload.menuItemId}|${(payload.selectedOptionIds || []).join(",")}|${payload.note || ""}`;
    const existing = state.items.find((x) => x.lineKey === key);
    if (existing) {
        existing.quantity = Math.min(MAX_LINE_QTY, existing.quantity + payload.quantity);
    } else {
        state.items.push({
            id: Date.now() + Math.floor(Math.random() * 1000),
            lineKey: key,
            menuItemId: payload.menuItemId,
            name: getLang() === "az" ? payload.nameAz : payload.nameEn,
            nameEn: payload.nameEn,
            nameAz: payload.nameAz,
            imageUrl: imgUrl,
            quantity: payload.quantity,
            selectedOptionIds: payload.selectedOptionIds || [],
            options: [],
            note: payload.note || "",
            specialInstructions: payload.note || null,
            isGiftCard: false
        });
    }
    state.view = "bag";
    persistStaffFallback();
    updateCartBadge(true);
    if (sourceElement) flyToCart(sourceElement, imgUrl);
    showToast(t("cart.addedToast"), false, { actionLabel: t("cart.viewCartAction"), onAction: () => openCart() });
    return refreshQuote();
}

function addStaffGiftCard(sourceElement, recipientDetails) {
    state.mode = "staff";
    state.items.push({
        id: Date.now(),
        lineKey: `staff:gc:${Date.now()}`,
        menuItemId: null,
        name: t("cart.giftCardTitle"),
        nameEn: "BRASA Digital Gift Card",
        nameAz: "BRASA Rəqəmsal Hədiyyə Kartı",
        imageUrl: "",
        quantity: 1,
        selectedOptionIds: [],
        options: [],
        note: recipientDetails?.note || "",
        specialInstructions: recipientDetails?.note || null,
        isGiftCard: true
    });
    state.view = "bag";
    persistStaffFallback();
    updateCartBadge(true);
    if (sourceElement) flyToCart(sourceElement);
    showToast(t("cart.giftCardAddedToast"), false, { actionLabel: t("cart.viewCartAction"), onAction: () => openCart() });
    return refreshQuote();
}

function updateStaffQuantity(lineKey, delta) {
    const line = state.items.find((x) => x.lineKey === lineKey);
    if (!line) return;
    line.quantity = Math.max(1, Math.min(MAX_LINE_QTY, Number(line.quantity) + delta));
    persistStaffFallback();
    updateCartBadge(true);
    refreshQuote();
}

export async function refreshQuote() {
    if (!isStaffRole()) return syncCartFromServer();
    if (state.items.length === 0) {
        state.serverCart = null;
        if (state.isOpen) renderActiveDrawerView();
        return null;
    }

    try {
        const quote = await apiFetch("/api/orders/quote", {
            method: "POST",
            body: JSON.stringify(buildStaffQuotePayload())
        });
        state.serverCart = {
            subtotal: quote.subtotal,
            deliveryFee: quote.deliveryFee,
            freeDeliveryRemaining: quote.freeDeliveryRemaining,
            freeDeliveryProgressPercent: quote.freeDeliveryProgressPercent,
            tipPercent: quote.tipPercent,
            tipAmount: quote.tip,
            total: quote.total,
            currencySymbol: quote.language === "Az" ? "₼" : "$",
            orderType: quote.orderType,
            meetsMinimum: quote.meetsDeliveryMinimum,
            minimumDelivery: quote.deliveryMinimum,
            etaMinutes: quote.estimatedMinutes
        };
        (quote.lines || []).forEach((qLine, idx) => {
            if (state.items[idx]) {
                state.items[idx].name = qLine.name;
                state.items[idx].lineTotal = qLine.lineTotal;
                state.items[idx].formattedLineTotal = qLine.formattedLineTotal;
                state.items[idx].options = qLine.options || [];
            }
        });
        if (state.isOpen) renderActiveDrawerView();
        return quote;
    } catch (err) {
        showToast(err.message || t("cart.quoteError"), true);
        return null;
    }
}

async function fetchGiftCardConfig() {
    try {
        const cfg = await apiFetch("/api/giftcards/options");
        if (cfg?.formattedAmount) {
            state.giftCardPriceText = cfg.formattedAmount;
            document.querySelectorAll("[data-add-giftcard]").forEach((btn) => {
                btn.textContent = `${t("cta.giftCardPrefix")} (${cfg.formattedAmount})`;
            });
        }
    } catch {
        // Fallback label already initialized
    }
}

/* ==========================================================================
   Init & Event Wiring
   ========================================================================== */
export async function initCart() {
    if (state.initialized) return;
    state.initialized = true;

    prevAuthUserId = getCurrentUser()?.id ?? null;

    const savedTrack = readTrackLaterOrder();
    if (savedTrack) {
        state.activeOrderNumber = savedTrack;
    }

    ensureDrawerDom();
    updateCartBadge(false);
    fetchGiftCardConfig();
    ensureUpsellPoolLoaded();

    document.querySelectorAll("[data-open-cart]").forEach((btn) => {
        btn.addEventListener("click", (e) => {
            e.preventDefault();
            openCartDrawer();
        });
    });

    document.querySelectorAll("[data-add-giftcard]").forEach((btn) => {
        btn.addEventListener("click", async (e) => {
            e.preventDefault();
            await addGiftCardToCart(btn);
            openCartDrawer();
        });
    });

    document.addEventListener("keydown", (e) => {
        if (window.BrasaOverlays) return;
        if (e.key !== "Escape" || !state.isOpen) return;
        const higherModalOpen = Boolean(document.querySelector(".brasa-modal-backdrop.open, .acc-backdrop.open, .search-backdrop.open"));
        if (higherModalOpen) return;
        if (state.editingNoteLineId !== null) {
            state.editingNoteLineId = null;
            reconcileBagLines();
            return;
        }
        if (state.clearConfirmOpen) {
            state.clearConfirmOpen = false;
            patchBagStaticControls();
            return;
        }
        closeCartDrawer();
    });

    document.addEventListener("visibilitychange", () => {
        if (!state.activeOrderNumber) return;
        const status = state.trackingData?.order?.status;
        if (!state.isOpen && document.hidden) {
            stopTrackingPoll();
        } else if (!document.hidden && (!status || !TERMINAL_ORDER_STATUSES.has(status))) {
            startTrackingPoll(state.activeOrderNumber);
        }
    });

    window.addEventListener("brasa:lang", () => {
        fetchGiftCardConfig();
        ensureUpsellPoolLoaded();
        if (state.activeOrderNumber && state.view === "tracking") {
            startTrackingPoll(state.activeOrderNumber);
        } else {
            syncCartFromServer();
        }
    });

    onAuthChange((user) => {
        const nextUserId = user?.id ?? null;
        const signedOut = Boolean(prevAuthUserId && !nextUserId);
        prevAuthUserId = nextUserId;

        clearAllDebounceTimers();
        state.optimisticQuantities.clear();
        state.inFlightLineUpdates.clear();
        state.checkoutDraft.selectedAddressId = "";
        state.checkoutDraft.useCustomAddress = false;

        if (signedOut) {
            state.mode = "server";
            state.items = [];
            state.serverCart = null;
            state.warnings = [];
            state.view = "empty";
            state.checkoutStep = 1;
            state.checkoutDraft.customerName = "";
            state.checkoutDraft.customerPhone = "";
            state.checkoutDraft.customerEmail = "";
            state.checkoutDraft.deliveryAddress = "";
            state.checkoutDraft.notes = "";
            clearTrackingState(true);
            updateCartBadge(false);
            notifyCartListeners();
        } else {
            syncDraftDefaultsFromProfile();
        }

        // Single sync ensures either merged Customer cart or clean newly minted guest X-Cart-Token
        syncCartFromServer();
    });

    window.BrasaCart = {
        initCart,
        addToCart,
        addMenuItemToCart,
        addGiftCardToCart,
        openCart,
        openCartDrawer,
        closeCartDrawer,
        refreshCart,
        refreshQuote,
        syncCartFromServer,
        onCartChange,
        applyServerCartResponse,
        setUpsellCandidates,
        showToast,
        flyToCart,
        getCartToken,
        clearCartToken,
        hasGuestCartItems,
        isCartDrawerOpen
    };

    await whenAccountReady();
    await syncCartFromServer();
    if (state.activeOrderNumber) {
        startTrackingPoll(state.activeOrderNumber);
    }
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", () => {
        initCart();
    });
} else {
    initCart();
}
