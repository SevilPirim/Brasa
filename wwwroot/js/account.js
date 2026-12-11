// File: wwwroot/js/account.js
import { MENU_ITEMS_BY_ID, localizeMenuItem } from "./menu-data.js";

const RT_STORAGE_KEY = "brasa.rt";
const RT_SESSION_KEY = "brasa.rt.session";
const CART_TOKEN_KEY = "brasa.cart";
const LEGACY_CART_TOKEN_KEY = "brasa.cartToken";
const SILENT_REFRESH_LEAD_MS = 60_000;
const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

const state = {
    initialized: false,
    accessToken: null,
    expiresUtcMs: 0,
    rememberMe: true,
    user: null,
    profile: null,
    ownReviewIds: new Set(),
    ownReplyIds: new Set(),

    // Overlay UI state
    menuOpen: false,
    authModalOpen: false,
    authTab: "signin", // "signin" | "register"
    demoOpen: false,
    pendingAccountTab: null,
    authReturnFocusEl: null,

    drawerOpen: false,
    activeTab: "profile", // "profile" | "reservations" | "orders" | "reviews"
    drawerReturnFocusEl: null,

    // Per-tab data & states
    profileTab: {
        loading: false,
        error: null,
        editingAddressId: null,
        showAddressForm: false
    },
    reservationsTab: {
        filter: "upcoming", // "upcoming" | "past" | "cancelled"
        loading: false,
        error: null,
        items: [],
        cancelDialogCode: null,
        cancelIsPrivate: false,
        cancelError: null,
        cancelling: false
    },
    ordersTab: {
        loading: false,
        error: null,
        items: [],
        reorderWarnings: [],
        expandedOrderTracking: {}
    },
    reviewsTab: {
        loading: false,
        error: null,
        items: [],
        formOpen: false,
        editingReviewId: null,
        formRating: 5
    }
};

const authListeners = new Set();
let silentRefreshTimer = null;
let ordersLivePollTimer = null;
let refreshInFlight = null;
let sessionEpoch = 0;
let tabAbortController = null;
let authSubmitInFlight = false;
let authCloseTimer = 0;
let drawerCloseTimer = 0;
let accountInitPromise = null;

export function whenAccountReady() {
    return accountInitPromise || Promise.resolve();
}

function app() {
    return window.BrasaApp;
}

function getLang() {
    if (window.BrasaApp?.getLang) return window.BrasaApp.getLang();
    const bodyLang = String(document.body?.dataset?.lang || "").toLowerCase();
    return bodyLang === "az" || bodyLang === "ru" ? bodyLang : "en";
}

function t(path) {
    return window.BrasaApp?.t ? window.BrasaApp.t(path) : path;
}

function esc(value) {
    if (window.BrasaApp?.escapeHtml) return window.BrasaApp.escapeHtml(value);
    return String(value ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

function formatMoney(amount) {
    if (window.BrasaApp?.formatMoney) return window.BrasaApp.formatMoney(amount);
    const num = Number(amount || 0).toFixed(2);
    return getLang() === "az" ? `${num} ₼` : `$${num}`;
}

function showToast(msg, isError = false) {
    if (typeof window.BrasaCart?.showToast === "function") {
        window.BrasaCart.showToast(msg, isError);
    }
}

function isDevelopmentMode() {
    return document.body?.dataset?.dev === "true"
        || window.location.hostname === "localhost"
        || window.location.hostname === "127.0.0.1";
}

function formatLocaleDate(input, includeTime = false) {
    if (window.BrasaApp?.formatDate) {
        return window.BrasaApp.formatDate(input, includeTime);
    }
    return input ? String(input) : "";
}

function getStoredRefreshToken() {
    try {
        const localToken = localStorage.getItem(RT_STORAGE_KEY);
        if (localToken) {
            state.rememberMe = true;
            return localToken;
        }
        const sessToken = sessionStorage.getItem(RT_SESSION_KEY);
        if (sessToken) {
            state.rememberMe = false;
            return sessToken;
        }
        return "";
    } catch {
        return "";
    }
}

function persistRefreshToken(token, rememberMe) {
    state.rememberMe = Boolean(rememberMe);
    try {
        if (!token) {
            localStorage.removeItem(RT_STORAGE_KEY);
            sessionStorage.removeItem(RT_SESSION_KEY);
            return;
        }
        if (state.rememberMe) {
            localStorage.setItem(RT_STORAGE_KEY, token);
            sessionStorage.removeItem(RT_SESSION_KEY);
        } else {
            sessionStorage.setItem(RT_SESSION_KEY, token);
            localStorage.removeItem(RT_STORAGE_KEY);
        }
    } catch {
        // Storage blocked
    }
}

function readGuestCartToken() {
    try {
        const current = localStorage.getItem(CART_TOKEN_KEY);
        if (current) return current;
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

function saveGuestCartToken(token) {
    if (!token) return;
    try {
        localStorage.setItem(CART_TOKEN_KEY, token);
        localStorage.removeItem(LEGACY_CART_TOKEN_KEY);
    } catch {
        // Storage blocked
    }
}

function clearGuestCartToken() {
    try {
        localStorage.removeItem(CART_TOKEN_KEY);
        localStorage.removeItem(LEGACY_CART_TOKEN_KEY);
    } catch {
        // Storage blocked
    }
}

function extractApiError(payload) {
    if (!payload || typeof payload === "string") {
        return typeof payload === "string" && payload.trim() ? payload.trim() : t("common.errorGeneric");
    }
    if (payload.errors && typeof payload.errors === "object") {
        const list = Object.values(payload.errors).flat().filter(Boolean);
        if (list.length > 0) return list.join(" ");
    }
    return payload.detail || payload.title || t("common.errorGeneric");
}

function extractLockoutMinutes(payload) {
    if (payload && typeof payload === "object") {
        if (typeof payload.remainingMinutes === "number" && payload.remainingMinutes > 0) {
            return Math.ceil(payload.remainingMinutes);
        }
        if (typeof payload.lockoutMinutes === "number" && payload.lockoutMinutes > 0) {
            return Math.ceil(payload.lockoutMinutes);
        }
        const detail = String(payload.detail || "");
        const match = detail.match(/(\d+)\s*(?:minute|minutes|min|dəqiqə)/i);
        if (match) {
            return Number(match[1]);
        }
    }
    return 15;
}

function localizedUrlFor(url) {
    const lang = window.BrasaApp?.getApiLang
        ? window.BrasaApp.getApiLang()
        : (getLang() === "az" ? "az" : "en");
    if (!url || url.includes("lang=")) return url;
    const sep = url.includes("?") ? "&" : "?";
    return `${url}${sep}lang=${encodeURIComponent(lang)}`;
}

function clearSilentRefreshTimer() {
    if (silentRefreshTimer) {
        window.clearTimeout(silentRefreshTimer);
        silentRefreshTimer = null;
    }
}

function scheduleSilentRefresh() {
    clearSilentRefreshTimer();
    if (!state.accessToken || !state.expiresUtcMs || !getStoredRefreshToken()) return;
    const delay = Math.max(1500, state.expiresUtcMs - Date.now() - SILENT_REFRESH_LEAD_MS);
    silentRefreshTimer = window.setTimeout(() => {
        refreshSession({ openModalOnFailure: false }).catch(() => {});
    }, delay);
}

function notifyAuthListeners() {
    const snapshot = getUser();
    const profileSnapshot = state.profile ? { ...state.profile } : null;
    authListeners.forEach((cb) => {
        try {
            cb(snapshot);
        } catch (err) {
            console.warn("onAuthChange listener failed:", err);
        }
    });
    window.BrasaEvents?.emit("brasa:auth", { user: snapshot, profile: profileSnapshot });
    if (!window.BrasaEvents) {
        window.dispatchEvent(new CustomEvent("brasa:auth", { detail: { user: snapshot, profile: profileSnapshot } }));
    }
}

function applyAuthPayload(authRes, rememberMe = state.rememberMe) {
    sessionEpoch += 1;
    state.accessToken = authRes.accessToken;
    const parsedExp = Date.parse(authRes.expiresUtc);
    state.expiresUtcMs = Number.isNaN(parsedExp) ? Date.now() + 14 * 60_000 : parsedExp;
    state.user = authRes.user || null;
    if (authRes.refreshToken) {
        persistRefreshToken(authRes.refreshToken, rememberMe);
    }
    scheduleSilentRefresh();
}

function clearAuthSession({ openLogin = false, expiredToast = false } = {}) {
    sessionEpoch += 1;
    clearSilentRefreshTimer();
    clearOrdersLivePoll();
    if (tabAbortController) {
        tabAbortController.abort();
        tabAbortController = null;
    }
    state.accessToken = null;
    state.expiresUtcMs = 0;
    state.user = null;
    state.profile = null;
    state.ownReviewIds = new Set();
    state.ownReplyIds = new Set();
    state.reservationsTab.items = [];
    state.ordersTab.items = [];
    state.reviewsTab.items = [];
    state.menuOpen = false;
    persistRefreshToken("", true);

    renderNavbarAccountState();
    if (state.drawerOpen) {
        closeAccountDrawer();
    }
    notifyAuthListeners();

    if (expiredToast) {
        showToast(t("account.sessionExpiredToast"), true);
    }
    if (openLogin) {
        openSignInModal("signin");
    }
}

async function refreshSession({ openModalOnFailure = false, suppressNotify = false } = {}) {
    if (refreshInFlight) return refreshInFlight;

    const rt = getStoredRefreshToken();
    if (!rt) {
        if (state.accessToken) {
            clearAuthSession({ openLogin: openModalOnFailure, expiredToast: openModalOnFailure });
        }
        return null;
    }

    const requestEpoch = sessionEpoch;
    refreshInFlight = (async () => {
        try {
            const response = await fetch(localizedUrlFor("/api/auth/refresh"), {
                method: "POST",
                headers: {
                    "Accept": "application/json",
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({ refreshToken: rt })
            });

            const contentType = response.headers.get("content-type") || "";
            const payload = contentType.includes("json") ? await response.json() : await response.text();
            if (!response.ok || !payload?.accessToken) {
                throw new Error(extractApiError(payload));
            }

            // Discard stale refresh if user explicitly logged out or started a new login while refresh was in flight
            if (requestEpoch !== sessionEpoch) {
                return null;
            }

            applyAuthPayload(payload, state.rememberMe);
            renderNavbarAccountState();
            if (!suppressNotify) {
                notifyAuthListeners();
            }
            return payload;
        } catch (err) {
            if (requestEpoch === sessionEpoch) {
                clearAuthSession({ openLogin: openModalOnFailure, expiredToast: openModalOnFailure });
            }
            throw err;
        } finally {
            refreshInFlight = null;
        }
    })();

    return refreshInFlight;
}

export async function apiFetch(url, opts = {}) {
    const finalUrl = localizedUrlFor(url);
    const isAuthMutation = url.startsWith("/api/auth/login")
        || url.startsWith("/api/auth/register")
        || url.startsWith("/api/auth/refresh");

    const buildHeaders = () => {
        const headers = new Headers(opts.headers || {});
        if (!headers.has("Accept")) {
            headers.set("Accept", "application/json");
        }
        if (opts.body && !(opts.body instanceof FormData) && !headers.has("Content-Type")) {
            headers.set("Content-Type", "application/json");
        }
        if (state.accessToken && !opts.skipAuth && !isAuthMutation) {
            headers.set("Authorization", `Bearer ${state.accessToken}`);
        }
        const guestCartToken = readGuestCartToken();
        if (guestCartToken && (!state.accessToken || url.startsWith("/api/auth/login") || url.startsWith("/api/auth/register"))) {
            headers.set("X-Cart-Token", guestCartToken);
        }
        return headers;
    };

    let response = await fetch(finalUrl, {
        ...opts,
        headers: buildHeaders()
    });

    const respCartToken = response.headers.get("X-Cart-Token");
    if (respCartToken && !state.accessToken) {
        saveGuestCartToken(respCartToken);
    }

    if (response.status === 401 && !opts._retried && !opts.skipAuth && !isAuthMutation && getStoredRefreshToken()) {
        try {
            await refreshSession({ openModalOnFailure: true });
            response = await fetch(finalUrl, {
                ...opts,
                _retried: true,
                headers: buildHeaders()
            });
        } catch (refreshErr) {
            const err = new Error(t("account.sessionExpiredToast"));
            err.status = 401;
            err.cause = refreshErr;
            throw err;
        }
    }

    if (opts.rawResponse) {
        if (!response.ok) {
            const text = await response.text();
            let parsed = text;
            try {
                parsed = JSON.parse(text);
            } catch {
                // Keep plain text
            }
            const err = new Error(extractApiError(parsed));
            err.status = response.status;
            err.payload = parsed;
            throw err;
        }
        return response;
    }

    const contentType = response.headers.get("content-type") || "";
    const payload = contentType.includes("json") ? await response.json() : await response.text();

    if (!response.ok) {
        const err = new Error(extractApiError(payload));
        err.status = response.status;
        err.payload = payload;
        err.errorCode = payload?.errorCode || null;
        if (response.status === 423) {
            err.lockoutMinutes = extractLockoutMinutes(payload);
        }
        throw err;
    }

    return payload;
}

export function getUser() {
    return state.user ? { ...state.user } : null;
}

export function onAuthChange(cb) {
    if (typeof cb !== "function") return () => {};
    authListeners.add(cb);
    return () => authListeners.delete(cb);
}

export function openAccount(tab = "profile") {
    const validTab = ["profile", "reservations", "orders", "reviews"].includes(tab) ? tab : "profile";
    if (!state.user) {
        state.pendingAccountTab = validTab;
        openSignInModal("signin");
        return;
    }
    openAccountDrawer(validTab);
}

// Wire unified apiFetch before other modules kick off DOMContentLoaded requests
window.BrasaAccountApiFetch = apiFetch;
if (window.BrasaApp) {
    window.BrasaApp.apiFetch = apiFetch;
}

/* ==========================================================================
   Focus Trap, Scroll Lock & DOM Safety Helpers
   ========================================================================== */
function getFocusableElements(container) {
    if (!container) return [];
    return [...container.querySelectorAll(
        'a[href]:not([hidden]), button:not([disabled]):not([hidden]), input:not([disabled]):not([type="hidden"]):not([hidden]), select:not([disabled]):not([hidden]), textarea:not([disabled]):not([hidden]), [tabindex]:not([tabindex="-1"]):not([hidden])'
    )].filter((el) => el.offsetParent !== null || el === document.activeElement);
}

function handleModalFocusTrap(overlayId, container, e) {
    if (e.key !== "Tab") return;
    if (window.BrasaOverlays && !window.BrasaOverlays.isTopmost(overlayId)) return;
    const focusables = getFocusableElements(container);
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
}

function lockBodyScroll(ownerId = "account") {
    if (window.BrasaOverlays) return;
    window.BrasaLenis?.stop?.();
    const docEl = document.documentElement;
    if (docEl.dataset.accScrollLocked === "1") return;
    const sbWidth = Math.max(0, window.innerWidth - docEl.clientWidth);
    docEl.dataset.accPrevPaddingRight = document.body.style.paddingRight || "";
    docEl.dataset.accScrollLocked = ownerId;
    if (sbWidth > 0) {
        document.body.style.paddingRight = `${sbWidth}px`;
    }
    docEl.style.overflow = "hidden";
}

function unlockBodyScrollIfClear() {
    if (window.BrasaOverlays) return;
    if (document.querySelector(".acc-backdrop.open, .acc-drawer.open, .brasa-modal-backdrop.open, .cart-drawer.open, .search-backdrop.open")) {
        return;
    }
    const docEl = document.documentElement;
    if (docEl.dataset.accScrollLocked) {
        docEl.style.overflow = "";
        document.body.style.paddingRight = docEl.dataset.accPrevPaddingRight || "";
        delete docEl.dataset.accScrollLocked;
        delete docEl.dataset.accPrevPaddingRight;
    }
    window.BrasaLenis?.start?.();
}

function triggerShake(el) {
    if (!el) return;
    el.classList.remove("acc-shake");
    window.requestAnimationFrame(() => {
        window.requestAnimationFrame(() => {
            el.classList.add("acc-shake");
        });
    });
}

function getInitials(fullName, email) {
    const parts = String(fullName || "").trim().split(/\s+/).filter(Boolean);
    if (parts.length >= 2) {
        return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
    }
    if (parts.length === 1 && parts[0].length >= 2) {
        return parts[0].slice(0, 2).toUpperCase();
    }
    return String(email || "BR").slice(0, 2).toUpperCase();
}

/* ==========================================================================
   Navbar User Avatar & Menu State
   ========================================================================== */
function renderNavbarAccountState() {
    const trigger = document.querySelector("[data-account-trigger]");
    const icon = document.querySelector("[data-account-icon]");
    const avatar = document.querySelector("[data-account-avatar]");
    const label = document.querySelector("[data-account-btn-label]");
    const menu = document.querySelector("[data-account-menu]");
    const menuName = document.querySelector("[data-account-menu-name]");
    const menuEmail = document.querySelector("[data-account-menu-email]");
    const adminLink = document.querySelector("[data-account-admin-link]");

    if (!trigger) return;

    const user = state.user;
    if (!user) {
        trigger.classList.remove("is-auth");
        trigger.setAttribute("aria-expanded", "false");
        icon?.removeAttribute("hidden");
        avatar?.setAttribute("hidden", "");
        if (label) {
            label.textContent = t("account.signInBtn");
            label.setAttribute("data-i18n", "account.signInBtn");
        }
        closeNavMenu();
        adminLink?.setAttribute("hidden", "");
        return;
    }

    const initials = getInitials(user.fullName, user.email);
    const firstName = String(user.fullName || user.email || "").trim().split(/\s+/)[0] || initials;

    trigger.classList.add("is-auth");
    icon?.setAttribute("hidden", "");
    if (avatar) {
        avatar.textContent = initials;
        avatar.removeAttribute("hidden");
    }
    if (label) {
        label.textContent = firstName;
        label.removeAttribute("data-i18n");
    }
    if (menuName) menuName.textContent = user.fullName || user.email;
    if (menuEmail) menuEmail.textContent = user.email;

    if (adminLink) {
        const isSuperAdmin = user.role === "SuperAdmin";
        const isAdmin = user.role === "Admin" || isSuperAdmin;
        if (isAdmin) {
            adminLink.href = isSuperAdmin ? "/swagger" : "/admin";
            adminLink.textContent = isSuperAdmin ? t("account.openSwagger") : t("account.openAdmin");
            adminLink.removeAttribute("hidden");
        } else {
            adminLink.setAttribute("hidden", "");
        }
    }

    if (menu) {
        menu.setAttribute("aria-label", t("account.menuAria"));
    }
}

function toggleNavMenu() {
    if (!state.user) {
        openSignInModal("signin");
        return;
    }
    if (state.menuOpen) {
        closeNavMenu();
    } else {
        openNavMenu();
    }
}

function openNavMenu() {
    const trigger = document.querySelector("[data-account-trigger]");
    const menu = document.querySelector("[data-account-menu]");
    if (!menu || !trigger || !state.user) return;
    state.menuOpen = true;
    menu.removeAttribute("hidden");
    trigger.setAttribute("aria-expanded", "true");
    requestAnimationFrame(() => {
        menu.classList.add("open");
    });
}

function closeNavMenu() {
    const trigger = document.querySelector("[data-account-trigger]");
    const menu = document.querySelector("[data-account-menu]");
    if (!menu) return;
    state.menuOpen = false;
    menu.classList.remove("open");
    trigger?.setAttribute("aria-expanded", "false");
    window.setTimeout(() => {
        if (!state.menuOpen) {
            menu.setAttribute("hidden", "");
        }
    }, 180);
}

/* ==========================================================================
   Sign In / Register Modal & Bottom Sheet
   ========================================================================== */
function ensureAuthModalDom() {
    if (document.getElementById("brasa-auth-backdrop")) return;

    const backdrop = document.createElement("div");
    backdrop.id = "brasa-auth-backdrop";
    backdrop.className = "acc-backdrop";
    backdrop.innerHTML = `
        <div class="acc-auth-dialog" role="dialog" aria-modal="true" aria-labelledby="brasa-auth-title" data-auth-dialog></div>
    `;

    document.body.appendChild(backdrop);

    backdrop.addEventListener("click", (e) => {
        if (e.target === backdrop) {
            closeSignInModal();
        }
    });

    backdrop.addEventListener("keydown", (e) => {
        if (!state.authModalOpen) return;
        const dialog = backdrop.querySelector("[data-auth-dialog]");
        handleModalFocusTrap("auth", dialog, e);
    });
}

function evaluatePasswordRules(password) {
    const val = String(password || "");
    return {
        len: val.length >= 8,
        upper: /[A-Z]/.test(val),
        lower: /[a-z]/.test(val),
        digit: /\d/.test(val)
    };
}

function renderAuthModalContent() {
    const dialog = document.querySelector("[data-auth-dialog]");
    if (!dialog) return;

    const isRegister = state.authTab === "register";
    const showDev = isDevelopmentMode();

    dialog.innerHTML = `
        <div class="acc-auth-head">
            <div>
                <div class="section-kicker" style="margin-bottom:0.2rem;">${esc(t("account.authKicker"))}</div>
                <h2 id="brasa-auth-title" class="display-heading" style="font-size:1.55rem;">
                    ${esc(isRegister ? t("account.registerTitle") : t("account.signInTitle"))}
                </h2>
            </div>
            <button type="button" class="acc-close-btn" data-auth-close aria-label="${esc(t("account.closeAuthAria"))}">&times;</button>
        </div>

        <div class="acc-auth-tabs" role="tablist">
            <button type="button" class="acc-seg-btn ${!isRegister ? "active" : ""}" role="tab" aria-selected="${!isRegister}" data-auth-tab="signin">
                ${esc(t("account.tabSignIn"))}
            </button>
            <button type="button" class="acc-seg-btn ${isRegister ? "active" : ""}" role="tab" aria-selected="${isRegister}" data-auth-tab="register">
                ${esc(t("account.tabRegister"))}
            </button>
        </div>

        <form class="acc-form" data-auth-form novalidate>
            ${isRegister ? `
                <label class="acc-field">
                    <span class="acc-field-label">${esc(t("account.fullNameLabel"))}</span>
                    <input type="text" id="auth-fullname" name="fullName" class="acc-input" autocomplete="name" required minlength="2" maxlength="120"
                           placeholder="${esc(t("account.fullNamePlaceholder"))}" />
                </label>
            ` : ""}

            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.emailLabel"))}</span>
                <input type="email" id="auth-email" name="email" class="acc-input" autocomplete="email" required maxlength="160"
                       placeholder="${esc(t("account.emailPlaceholder"))}" />
            </label>

            ${isRegister ? `
                <label class="acc-field">
                    <span class="acc-field-label">${esc(t("account.phoneLabel"))}</span>
                    <input type="tel" id="auth-phone" name="phone" class="acc-input" autocomplete="tel" maxlength="32"
                           placeholder="${esc(t("account.phoneOptionalPlaceholder"))}" />
                </label>
            ` : ""}

            <div class="acc-field">
                <label for="auth-password" class="acc-field-label">${esc(t("account.passwordLabel"))}</label>
                <div class="acc-pw-wrap">
                    <input type="password" id="auth-password" name="password" class="acc-input"
                           autocomplete="${isRegister ? "new-password" : "current-password"}" required maxlength="128" />
                    <button type="button" class="acc-pw-toggle" data-pw-toggle aria-label="${esc(t("account.passwordShowAria"))}">
                        ${esc(t("account.passwordShow"))}
                    </button>
                </div>
            </div>

            ${isRegister ? `
                <div class="acc-pw-rules" data-pw-rules aria-live="polite">
                    <div style="font-weight:700;color:var(--light);font-size:0.76rem;margin-bottom:0.1rem;">${esc(t("account.pwHintTitle"))}</div>
                    <div class="acc-pw-rule" data-rule="len"><span class="acc-pw-dot" aria-hidden="true"></span><span>${esc(t("account.pwRuleLen"))}</span></div>
                    <div class="acc-pw-rule" data-rule="upper"><span class="acc-pw-dot" aria-hidden="true"></span><span>${esc(t("account.pwRuleUpper"))}</span></div>
                    <div class="acc-pw-rule" data-rule="lower"><span class="acc-pw-dot" aria-hidden="true"></span><span>${esc(t("account.pwRuleLower"))}</span></div>
                    <div class="acc-pw-rule" data-rule="digit"><span class="acc-pw-dot" aria-hidden="true"></span><span>${esc(t("account.pwRuleDigit"))}</span></div>
                </div>

                <label class="acc-check-row">
                    <input type="checkbox" name="marketingOptIn" />
                    <span>${esc(t("account.marketingOptInLabel"))}</span>
                </label>
            ` : ""}

            <div class="acc-auth-meta-row">
                <label class="acc-check-row">
                    <input type="checkbox" name="rememberMe" ${state.rememberMe ? "checked" : ""} />
                    <span>${esc(t("account.rememberMe"))}</span>
                </label>
                <button type="button" class="acc-link-btn" data-continue-guest>${esc(t("account.continueGuest"))}</button>
            </div>

            <div class="acc-alert err" data-auth-error hidden role="alert"></div>

            <button type="submit" class="btn btn-fire" style="width:100%;" data-auth-submit>
                ${esc(isRegister ? t("account.submitRegister") : t("account.submitSignIn"))}
            </button>
        </form>

        ${!isRegister && showDev ? `
            <div class="acc-demo-box">
                <div style="display:flex;align-items:center;justify-content:space-between;">
                    <button type="button" class="acc-link-btn" data-toggle-demo aria-expanded="${state.demoOpen}">
                        ${esc(t("account.demoToggle"))}
                    </button>
                </div>
                <div data-demo-panel ${state.demoOpen ? "" : "hidden"}>
                    <div style="font-size:0.76rem;color:var(--light-muted);margin-bottom:0.45rem;">${esc(t("account.demoHint"))}</div>
                    <div class="acc-demo-grid">
                        <button type="button" class="acc-demo-pill" data-demo-email="aysel@brasa.test" data-demo-pw="Customer#2025">
                            <strong>Aysel Hasanova</strong>
                            <span>aysel@brasa.test</span>
                        </button>
                        <button type="button" class="acc-demo-pill" data-demo-email="murad@brasa.test" data-demo-pw="Customer#2025">
                            <strong>Murad Aliyev</strong>
                            <span>murad@brasa.test</span>
                        </button>
                    </div>
                </div>
            </div>
        ` : ""}
    `;

    bindAuthModalEvents(dialog);
}

function bindAuthModalEvents(dialog) {
    dialog.querySelector("[data-auth-close]")?.addEventListener("click", closeSignInModal);
    dialog.querySelector("[data-continue-guest]")?.addEventListener("click", closeSignInModal);

    dialog.querySelectorAll("[data-auth-tab]").forEach((btn) => {
        btn.addEventListener("click", () => {
            state.authTab = btn.dataset.authTab === "register" ? "register" : "signin";
            renderAuthModalContent();
            dialog.querySelector("input")?.focus();
        });
    });

    const pwInput = dialog.querySelector("#auth-password");
    const pwToggle = dialog.querySelector("[data-pw-toggle]");
    pwToggle?.addEventListener("click", () => {
        if (!pwInput) return;
        const showing = pwInput.type === "text";
        pwInput.type = showing ? "password" : "text";
        pwToggle.textContent = showing ? t("account.passwordShow") : t("account.passwordHide");
        pwToggle.setAttribute("aria-label", showing ? t("account.passwordShowAria") : t("account.passwordHideAria"));
    });

    const rulesBox = dialog.querySelector("[data-pw-rules]");
    if (pwInput && rulesBox) {
        const updateRules = () => {
            const r = evaluatePasswordRules(pwInput.value);
            Object.entries(r).forEach(([key, ok]) => {
                rulesBox.querySelector(`[data-rule="${key}"]`)?.classList.toggle("ok", ok);
            });
        };
        pwInput.addEventListener("input", updateRules);
    }

    dialog.querySelector("[data-toggle-demo]")?.addEventListener("click", (e) => {
        state.demoOpen = !state.demoOpen;
        const panel = dialog.querySelector("[data-demo-panel]");
        if (panel) panel.toggleAttribute("hidden", !state.demoOpen);
        e.currentTarget.setAttribute("aria-expanded", String(state.demoOpen));
    });

    dialog.querySelectorAll("[data-demo-email]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const emailInput = dialog.querySelector("#auth-email");
            const passInput = dialog.querySelector("#auth-password");
            if (emailInput) emailInput.value = btn.dataset.demoEmail || "";
            if (passInput) passInput.value = btn.dataset.demoPw || "";
            emailInput?.focus();
        });
    });

    const form = dialog.querySelector("[data-auth-form]");
    form?.addEventListener("submit", async (e) => {
        e.preventDefault();
        if (authSubmitInFlight) return;
        const errBox = dialog.querySelector("[data-auth-error]");
        const submitBtn = dialog.querySelector("[data-auth-submit]");
        const isRegister = state.authTab === "register";

        const showInlineErr = (message, isLock = false) => {
            if (!errBox) return;
            errBox.className = `acc-alert ${isLock ? "lock" : "err"}`;
            errBox.textContent = message;
            errBox.removeAttribute("hidden");
            triggerShake(dialog);
            showToast(message, true);
        };

        errBox?.setAttribute("hidden", "");

        const email = (form.email?.value || "").trim();
        const password = form.password?.value || "";
        const fullName = (form.fullName?.value || "").trim();
        const phone = (form.phone?.value || "").trim();
        const marketingOptIn = Boolean(form.marketingOptIn?.checked);
        const rememberMe = Boolean(form.rememberMe?.checked);

        if (isRegister && fullName.length < 2) {
            showInlineErr(t("account.errNameRequired"));
            return;
        }
        if (!EMAIL_REGEX.test(email)) {
            showInlineErr(t("account.errEmailInvalid"));
            return;
        }
        if (!password) {
            showInlineErr(t("account.errPasswordRequired"));
            return;
        }
        if (isRegister) {
            const rules = evaluatePasswordRules(password);
            if (!rules.len || !rules.upper || !rules.lower || !rules.digit) {
                showInlineErr(t("account.errPasswordWeak"));
                return;
            }
        }

        const hadGuestCart = Boolean(readGuestCartToken()) && (window.BrasaCart?.hasGuestCartItems?.() || false);

        authSubmitInFlight = true;
        if (submitBtn) {
            submitBtn.disabled = true;
            submitBtn.textContent = isRegister ? t("account.submitRegistering") : t("account.submitSigningIn");
        }

        try {
            const endpoint = isRegister ? "/api/auth/register" : "/api/auth/login";
            const body = isRegister
                ? {
                    fullName,
                    email,
                    password,
                    phone: phone || null,
                    language: getLang() === "az" ? "Az" : "En",
                    marketingOptIn
                }
                : { email, password };

            const authRes = await apiFetch(endpoint, {
                method: "POST",
                body: JSON.stringify(body)
            });

            if (authRes?.user?.role === "Customer") {
                clearGuestCartToken();
            }
            applyAuthPayload(authRes, rememberMe);
            await preloadAuthenticatedData();

            closeSignInModal();
            renderNavbarAccountState();
            notifyAuthListeners();

            await window.BrasaCart?.syncCartFromServer?.();
            if (hadGuestCart && authRes.user?.role === "Customer") {
                showToast(t("account.cartMergedToast"));
            } else {
                showToast(isRegister ? t("account.registeredToast") : t("account.signedInToast"));
            }

            if (state.pendingAccountTab) {
                const targetTab = state.pendingAccountTab;
                state.pendingAccountTab = null;
                openAccountDrawer(targetTab);
            }
        } catch (err) {
            if (err?.status === 423) {
                const mins = err.lockoutMinutes || 15;
                showInlineErr(`${t("account.errLockoutPrefix")}${mins}${t("account.errLockoutSuffix")}`, true);
            } else {
                showInlineErr(err?.message || t("common.errorGeneric"), false);
            }
        } finally {
            authSubmitInFlight = false;
            if (submitBtn?.isConnected) {
                submitBtn.disabled = false;
                submitBtn.textContent = isRegister ? t("account.submitRegister") : t("account.submitSignIn");
            }
        }
    });
}

function openSignInModal(tab = "signin") {
    ensureAuthModalDom();
    closeNavMenu();
    if (authCloseTimer) {
        window.clearTimeout(authCloseTimer);
        authCloseTimer = 0;
    }
    state.authTab = tab === "register" ? "register" : "signin";
    state.authReturnFocusEl = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    state.authModalOpen = true;

    const backdrop = document.getElementById("brasa-auth-backdrop");
    const dialog = backdrop?.querySelector("[data-auth-dialog]");
    renderAuthModalContent();
    dialog?.classList.add("is-animating");
    backdrop?.classList.add("open");
    window.BrasaOverlays?.open("auth", {
        element: backdrop,
        lockScroll: true,
        onEscape: closeSignInModal
    });
    lockBodyScroll("auth");

    window.setTimeout(() => {
        dialog?.classList.remove("is-animating");
        dialog?.querySelector("input:not([type='hidden'])")?.focus();
    }, 280);
}

function closeSignInModal() {
    const backdrop = document.getElementById("brasa-auth-backdrop");
    state.authModalOpen = false;
    state.pendingAccountTab = null;

    try {
        if (backdrop) {
            const dialog = backdrop.querySelector("[data-auth-dialog]");
            dialog?.classList.add("is-animating");
            backdrop.classList.remove("open");
        }
    } finally {
        window.BrasaOverlays?.close("auth");
        if (authCloseTimer) window.clearTimeout(authCloseTimer);
        authCloseTimer = window.setTimeout(() => {
            authCloseTimer = 0;
            backdrop?.querySelector("[data-auth-dialog]")?.classList.remove("is-animating");
            unlockBodyScrollIfClear();
            if (state.authReturnFocusEl?.isConnected) {
                state.authReturnFocusEl.focus();
            }
            state.authReturnFocusEl = null;
        }, 260);
    }
}

/* ==========================================================================
   Preload Customer Profile + Ownership Sets (for Public Reviews Reply Controls)
   ========================================================================== */
async function preloadAuthenticatedData() {
    if (!state.user) return;

    try {
        const me = await apiFetch("/api/auth/me");
        if (me && state.user) {
            state.user = {
                ...state.user,
                id: me.id ?? state.user.id,
                email: me.email || state.user.email,
                fullName: me.fullName || state.user.fullName,
                role: me.role || state.user.role,
                language: me.language || state.user.language
            };
        }
    } catch {
        // Ignore transient /me failures during initial hydrate
    }

    if (state.user.role !== "Customer") {
        state.profile = {
            userId: state.user.id,
            email: state.user.email,
            fullName: state.user.fullName,
            language: state.user.language,
            addresses: []
        };
        state.ownReviewIds = new Set();
        state.ownReplyIds = new Set();
        return;
    }

    try {
        const [profileRes, myReviewsRes, myRepliesRes] = await Promise.allSettled([
            apiFetch("/api/me/profile"),
            apiFetch("/api/me/reviews"),
            apiFetch("/api/me/replies")
        ]);

        if (profileRes.status === "fulfilled" && profileRes.value) {
            state.profile = profileRes.value;
            if (state.user) {
                state.user.fullName = profileRes.value.fullName || state.user.fullName;
            }
        }
        if (myReviewsRes.status === "fulfilled" && Array.isArray(myReviewsRes.value)) {
            state.reviewsTab.items = myReviewsRes.value;
            state.ownReviewIds = new Set(myReviewsRes.value.map((r) => r.id));
            const replyIds = new Set();
            myReviewsRes.value.forEach((r) => {
                (r.replies || []).forEach((rep) => {
                    if (rep.authorUserId === state.user?.id) replyIds.add(rep.id);
                });
            });
            state.ownReplyIds = replyIds;
        }
        if (myRepliesRes.status === "fulfilled" && Array.isArray(myRepliesRes.value)) {
            myRepliesRes.value.forEach((rep) => state.ownReplyIds.add(rep.id));
        }
    } catch {
        // Silent; drawer handles individual tab retry states
    }
}

/* ==========================================================================
   My Account Full-Height Drawer
   ========================================================================== */
function ensureAccountDrawerDom() {
    if (document.getElementById("brasa-acc-drawer")) return;

    const backdrop = document.createElement("div");
    backdrop.id = "brasa-acc-backdrop";
    backdrop.className = "acc-drawer-backdrop";

    const drawer = document.createElement("aside");
    drawer.id = "brasa-acc-drawer";
    drawer.className = "acc-drawer";
    drawer.setAttribute("role", "dialog");
    drawer.setAttribute("aria-modal", "true");
    drawer.setAttribute("aria-labelledby", "brasa-acc-drawer-title");

    drawer.innerHTML = `
        <div class="acc-drawer-head">
            <div>
                <div class="section-kicker" style="margin-bottom:0.2rem;" data-acc-kicker></div>
                <h2 id="brasa-acc-drawer-title" class="display-heading" style="font-size:1.55rem;" data-acc-title></h2>
            </div>
            <div class="acc-drawer-head-actions">
                <div class="lang-switch acc-lang-pill" role="group" aria-label="${esc(t("nav.ariaLang"))}">
                    <button type="button" class="lang-btn" data-acc-set-lang="az">AZ</button>
                    <button type="button" class="lang-btn" data-acc-set-lang="en">EN</button>
                    <button type="button" class="lang-btn" data-acc-set-lang="ru">RU</button>
                </div>
                <button type="button" class="acc-close-btn" data-acc-close>&times;</button>
            </div>
        </div>
        <div class="acc-drawer-tabs" role="tablist" data-acc-tabs></div>
        <div class="acc-drawer-body" data-acc-body></div>
    `;

    document.body.appendChild(backdrop);
    document.body.appendChild(drawer);

    backdrop.addEventListener("click", closeAccountDrawer);
    drawer.querySelector("[data-acc-close]")?.addEventListener("click", closeAccountDrawer);
    drawer.querySelectorAll("[data-acc-set-lang]").forEach((btn) => {
        btn.addEventListener("click", () => {
            window.BrasaApp?.setLang?.(btn.dataset.accSetLang);
        });
    });
    drawer.addEventListener("keydown", (e) => {
        if (!state.drawerOpen) return;
        handleModalFocusTrap("account", drawer, e);
    });
}

async function openAccountDrawer(tab = "profile") {
    if (!state.user) {
        openSignInModal("signin");
        return;
    }

    ensureAccountDrawerDom();
    closeNavMenu();
    if (drawerCloseTimer) {
        window.clearTimeout(drawerCloseTimer);
        drawerCloseTimer = 0;
    }
    state.activeTab = ["profile", "reservations", "orders", "reviews"].includes(tab) ? tab : "profile";
    state.drawerReturnFocusEl = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    state.drawerOpen = true;

    const backdrop = document.getElementById("brasa-acc-backdrop");
    const drawer = document.getElementById("brasa-acc-drawer");

    renderAccountDrawerShell();
    drawer?.classList.add("is-animating");
    backdrop?.classList.add("open");
    drawer?.classList.add("open");
    window.BrasaOverlays?.open("account", {
        element: drawer,
        lockScroll: true,
        onEscape: () => {
            if (state.reservationsTab.cancelDialogCode) {
                state.reservationsTab.cancelDialogCode = null;
                state.reservationsTab.cancelError = null;
                renderActiveTabBody();
                return;
            }
            closeAccountDrawer();
        }
    });
    lockBodyScroll("account");

    window.setTimeout(() => {
        drawer?.classList.remove("is-animating");
        drawer?.querySelector("[data-acc-close]")?.focus();
    }, 320);

    await loadActiveAccountTab();
}

function clearOrdersLivePoll() {
    if (ordersLivePollTimer) {
        window.clearTimeout(ordersLivePollTimer);
        ordersLivePollTimer = null;
    }
}

function closeAccountDrawer() {
    const backdrop = document.getElementById("brasa-acc-backdrop");
    const drawer = document.getElementById("brasa-acc-drawer");

    clearOrdersLivePoll();
    if (tabAbortController) {
        tabAbortController.abort();
        tabAbortController = null;
    }
    state.drawerOpen = false;
    state.reservationsTab.cancelDialogCode = null;

    try {
        if (drawer) {
            drawer.classList.add("is-animating");
            backdrop?.classList.remove("open");
            drawer.classList.remove("open");
        }
    } finally {
        window.BrasaOverlays?.close("account");
        if (drawerCloseTimer) window.clearTimeout(drawerCloseTimer);
        drawerCloseTimer = window.setTimeout(() => {
            drawerCloseTimer = 0;
            drawer?.classList.remove("is-animating");
            unlockBodyScrollIfClear();
            if (state.drawerReturnFocusEl?.isConnected) {
                state.drawerReturnFocusEl.focus();
            }
            state.drawerReturnFocusEl = null;
        }, 300);
    }
}

function renderSkeletonList(count = 3) {
    return Array.from({ length: count }, () => `
        <div class="acc-skeleton-card" aria-hidden="true">
            <div class="acc-skeleton-line" style="width:45%;"></div>
            <div class="acc-skeleton-line" style="width:85%;"></div>
            <div class="acc-skeleton-line" style="width:65%;"></div>
        </div>
    `).join("");
}

function renderErrorCard(message, retryAttr) {
    return `
        <div class="acc-card">
            <div class="acc-alert err">${esc(message || t("common.errorGeneric"))}</div>
            <div class="acc-btn-row">
                <button type="button" class="acc-btn-sm primary" ${retryAttr}>${esc(t("account.retryBtn"))}</button>
            </div>
        </div>
    `;
}

function renderAccountDrawerShell() {
    const drawer = document.getElementById("brasa-acc-drawer");
    if (!drawer) return;

    drawer.querySelector("[data-acc-kicker]").textContent = t("account.drawerKicker");
    drawer.querySelector("[data-acc-title]").textContent = t("account.drawerTitle");
    drawer.querySelector("[data-acc-close]")?.setAttribute("aria-label", t("account.closeDrawerAria"));
    const curLang = getLang();
    drawer.querySelectorAll("[data-acc-set-lang]").forEach((btn) => {
        btn.classList.toggle("active", btn.dataset.accSetLang === curLang);
    });

    const tabsEl = drawer.querySelector("[data-acc-tabs]");
    if (tabsEl) {
        const tabs = [
            { id: "profile", label: t("account.menuProfile") },
            { id: "reservations", label: t("account.menuReservations") },
            { id: "orders", label: t("account.menuOrders") },
            { id: "reviews", label: t("account.menuReviews") }
        ];
        tabsEl.innerHTML = tabs.map((tab) => `
            <button type="button"
                    class="acc-tab-btn ${state.activeTab === tab.id ? "active" : ""}"
                    role="tab"
                    aria-selected="${state.activeTab === tab.id}"
                    data-drawer-tab="${tab.id}">
                ${esc(tab.label)}
            </button>
        `).join("");

        tabsEl.querySelectorAll("[data-drawer-tab]").forEach((btn) => {
            btn.addEventListener("click", () => {
                state.activeTab = btn.dataset.drawerTab;
                renderAccountDrawerShell();
                loadActiveAccountTab();
            });
        });
    }

    renderActiveTabBody();
}

async function loadActiveAccountTab() {
    clearOrdersLivePoll();
    if (tabAbortController) {
        tabAbortController.abort();
    }
    tabAbortController = new AbortController();
    if (!state.user) return;
    if (state.user.role !== "Customer") {
        renderActiveTabBody();
        return;
    }

    if (state.activeTab === "profile") {
        await loadProfileTabData();
    } else if (state.activeTab === "reservations") {
        await loadReservationsTabData();
    } else if (state.activeTab === "orders") {
        await loadOrdersTabData();
    } else if (state.activeTab === "reviews") {
        await loadReviewsTabData();
    }
}

function renderActiveTabBody() {
    const body = document.querySelector("[data-acc-body]");
    if (!body) return;

    if (state.user && state.user.role !== "Customer") {
        const isSuper = state.user.role === "SuperAdmin";
        body.innerHTML = `
            <div class="acc-card">
                <span class="acc-badge fire" style="justify-self:start;">${esc(state.user.role)}</span>
                <h3 class="acc-card-title">${esc(t("account.staffNoticeTitle"))}</h3>
                <p style="margin:0;color:var(--light-muted);font-size:0.9rem;line-height:1.5;">
                    ${esc(t("account.staffNoticeBody"))}
                </p>
                <div class="acc-btn-row">
                    <a href="${isSuper ? "/swagger" : "/admin"}" class="acc-btn-sm primary" style="text-decoration:none;">
                        ${esc(isSuper ? t("account.openSwagger") : t("account.openAdmin"))}
                    </a>
                    <button type="button" class="acc-btn-sm danger" data-drawer-signout>${esc(t("account.signOut"))}</button>
                </div>
            </div>
        `;
        body.querySelector("[data-drawer-signout]")?.addEventListener("click", signOut);
        return;
    }

    if (state.activeTab === "profile") {
        renderProfileTab(body);
    } else if (state.activeTab === "reservations") {
        renderReservationsTab(body);
    } else if (state.activeTab === "orders") {
        renderOrdersTab(body);
    } else if (state.activeTab === "reviews") {
        renderReviewsTab(body);
    }
}

/* ==========================================================================
   Tab 1: Profile + Addresses + Change Password
   ========================================================================== */
async function loadProfileTabData() {
    state.profileTab.loading = true;
    state.profileTab.error = null;
    renderActiveTabBody();

    try {
        const profile = await apiFetch("/api/me/profile");
        state.profile = profile;
        if (state.user) {
            state.user.fullName = profile.fullName || state.user.fullName;
            state.user.language = profile.language || state.user.language;
        }
        renderNavbarAccountState();
    } catch (err) {
        state.profileTab.error = err.message || t("common.errorGeneric");
    } finally {
        state.profileTab.loading = false;
        renderActiveTabBody();
    }
}

function renderProfileTab(body) {
    if (state.profileTab.loading && !state.profile) {
        body.innerHTML = renderSkeletonList(3);
        return;
    }
    if (state.profileTab.error) {
        body.innerHTML = renderErrorCard(state.profileTab.error, "data-retry-profile");
        body.querySelector("[data-retry-profile]")?.addEventListener("click", loadProfileTabData);
        return;
    }

    const p = state.profile || {};
    const addresses = Array.isArray(p.addresses) ? p.addresses : [];
    const editingAddr = state.profileTab.editingAddressId
        ? addresses.find((a) => a.id === state.profileTab.editingAddressId)
        : null;
    const prefLangAz = p.language === "Az";

    body.innerHTML = `
        <form class="acc-card" data-profile-form novalidate>
            <div class="acc-card-head">
                <h3 class="acc-card-title">${esc(t("account.profileHeading"))}</h3>
                <span class="acc-badge">${esc(p.email || "")}</span>
            </div>

            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.fullNameLabel"))}</span>
                <input type="text" name="fullName" class="acc-input" required minlength="2" maxlength="120" value="${esc(p.fullName || "")}" />
            </label>

            <div class="acc-meta-grid">
                <label class="acc-field">
                    <span class="acc-field-label">${esc(t("account.phoneLabel"))}</span>
                    <input type="tel" name="phone" class="acc-input" maxlength="32" value="${esc(p.phone || "")}" placeholder="${esc(t("account.phoneOptionalPlaceholder"))}" />
                </label>

                <label class="acc-field">
                    <span class="acc-field-label">${esc(t("account.prefLanguageLabel"))}</span>
                    <select name="language" class="acc-input">
                        <option value="En" ${!prefLangAz ? "selected" : ""}>English (USD $)</option>
                        <option value="Az" ${prefLangAz ? "selected" : ""}>Azərbaycanca (AZN ₼)</option>
                    </select>
                </label>
            </div>

            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.notesLabel"))}</span>
                <textarea name="notes" rows="2" class="acc-input" maxlength="500" placeholder="${esc(t("account.notesPlaceholder"))}">${esc(p.notes || "")}</textarea>
            </label>

            <label class="acc-check-row">
                <input type="checkbox" name="marketingOptIn" ${p.marketingOptIn ? "checked" : ""} />
                <span>${esc(t("account.marketingOptInLabel"))}</span>
            </label>

            <div class="acc-alert err" data-profile-err hidden></div>

            <div class="acc-btn-row">
                <button type="submit" class="acc-btn-sm primary" data-profile-save>${esc(t("account.saveBtn"))}</button>
            </div>
        </form>

        <div class="acc-card">
            <div class="acc-card-head">
                <h3 class="acc-card-title">${esc(t("account.addressesHeading"))}</h3>
                <button type="button" class="acc-btn-sm" data-toggle-add-address>${esc(t("account.addAddressBtn"))}</button>
            </div>

            ${state.profileTab.showAddressForm || editingAddr ? `
                <form class="acc-form" data-address-form novalidate>
                    <input type="hidden" name="addressId" value="${editingAddr ? editingAddr.id : ""}" />
                    <label class="acc-field">
                        <span class="acc-field-label">${esc(t("account.addrLabel"))}</span>
                        <input type="text" name="label" class="acc-input" required maxlength="60" value="${esc(editingAddr?.label || "")}" />
                    </label>
                    <label class="acc-field">
                        <span class="acc-field-label">${esc(t("account.addrLine1"))}</span>
                        <input type="text" name="line1" class="acc-input" required maxlength="200" value="${esc(editingAddr?.line1 || "")}" />
                    </label>
                    <label class="acc-field">
                        <span class="acc-field-label">${esc(t("account.addrLine2"))}</span>
                        <input type="text" name="line2" class="acc-input" maxlength="200" value="${esc(editingAddr?.line2 || "")}" />
                    </label>
                    <label class="acc-field">
                        <span class="acc-field-label">${esc(t("account.addrInstructions"))}</span>
                        <input type="text" name="instructions" class="acc-input" maxlength="300" value="${esc(editingAddr?.instructions || "")}" />
                    </label>
                    <label class="acc-check-row">
                        <input type="checkbox" name="isDefault" ${editingAddr?.isDefault || addresses.length === 0 ? "checked" : ""} />
                        <span>${esc(t("account.addrIsDefault"))}</span>
                    </label>
                    <div class="acc-alert err" data-address-err hidden></div>
                    <div class="acc-btn-row">
                        <button type="submit" class="acc-btn-sm primary" data-address-save>${esc(t("account.saveBtn"))}</button>
                        <button type="button" class="acc-btn-sm" data-cancel-address>${esc(t("account.cancelBtn"))}</button>
                    </div>
                </form>
            ` : ""}

            ${addresses.length === 0 && !state.profileTab.showAddressForm ? `
                <div style="color:var(--light-muted);font-size:0.86rem;">${esc(t("account.addressEmpty"))}</div>
            ` : addresses.map((addr) => `
                <div class="acc-card" style="background:var(--ink2);padding:0.8rem;">
                    <div class="acc-card-head">
                        <strong>${esc(addr.label)}</strong>
                        ${addr.isDefault ? `<span class="acc-badge fire">${esc(t("account.defaultBadge"))}</span>` : ""}
                    </div>
                    <div style="font-size:0.85rem;color:var(--light);">${esc(addr.line1)}${addr.line2 ? `, ${esc(addr.line2)}` : ""}</div>
                    ${addr.instructions ? `<div style="font-size:0.78rem;color:var(--light-muted);">${esc(addr.instructions)}</div>` : ""}
                    <div class="acc-btn-row">
                        ${!addr.isDefault ? `<button type="button" class="acc-btn-sm" data-default-addr="${addr.id}">${esc(t("account.setDefaultBtn"))}</button>` : ""}
                        <button type="button" class="acc-btn-sm" data-edit-addr="${addr.id}">${esc(t("account.editAddressBtn"))}</button>
                        <button type="button" class="acc-btn-sm danger" data-delete-addr="${addr.id}">${esc(t("account.deleteAddressBtn"))}</button>
                    </div>
                </div>
            `).join("")}
        </div>

        <form class="acc-card" data-password-form novalidate>
            <h3 class="acc-card-title">${esc(t("account.passwordHeading"))}</h3>
            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.currentPwLabel"))}</span>
                <input type="password" name="currentPassword" class="acc-input" autocomplete="current-password" required />
            </label>
            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.newPwLabel"))}</span>
                <input type="password" name="newPassword" class="acc-input" autocomplete="new-password" required minlength="8" />
            </label>
            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.confirmPwLabel"))}</span>
                <input type="password" name="confirmNewPassword" class="acc-input" autocomplete="new-password" required minlength="8" />
            </label>
            <div class="acc-alert err" data-pw-err hidden></div>
            <div class="acc-btn-row">
                <button type="submit" class="acc-btn-sm" data-pw-submit>${esc(t("account.changePwBtn"))}</button>
            </div>
        </form>
    `;

    // Profile Save
    const profileForm = body.querySelector("[data-profile-form]");
    profileForm?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const errEl = profileForm.querySelector("[data-profile-err]");
        const btn = profileForm.querySelector("[data-profile-save]");
        errEl?.setAttribute("hidden", "");

        const fullName = profileForm.fullName.value.trim();
        if (fullName.length < 2) {
            if (errEl) {
                errEl.textContent = t("account.errNameRequired");
                errEl.removeAttribute("hidden");
            }
            return;
        }

        const nextLangEnum = profileForm.language.value === "Az" ? "Az" : "En";
        if (btn) {
            btn.disabled = true;
            btn.textContent = t("account.savingBtn");
        }

        try {
            const updated = await apiFetch("/api/me/profile", {
                method: "PUT",
                body: JSON.stringify({
                    fullName,
                    phone: profileForm.phone.value.trim() || null,
                    language: nextLangEnum,
                    marketingOptIn: Boolean(profileForm.marketingOptIn.checked),
                    notes: profileForm.notes.value.trim() || null
                })
            });
            state.profile = updated;
            if (state.user) {
                state.user.fullName = updated.fullName;
                state.user.language = updated.language;
            }
            renderNavbarAccountState();
            notifyAuthListeners();
            showToast(t("account.profileSaved"));

            const nextShortLang = nextLangEnum.toLowerCase();
            if (nextShortLang !== getLang() && typeof window.BrasaApp?.setLang === "function") {
                await window.BrasaApp.setLang(nextShortLang);
            } else {
                renderActiveTabBody();
            }
        } catch (err) {
            if (errEl) {
                errEl.textContent = err.message || t("common.errorGeneric");
                errEl.removeAttribute("hidden");
            }
        } finally {
            if (btn?.isConnected) {
                btn.disabled = false;
                btn.textContent = t("account.saveBtn");
            }
        }
    });

    // Addresses Events
    body.querySelector("[data-toggle-add-address]")?.addEventListener("click", () => {
        state.profileTab.editingAddressId = null;
        state.profileTab.showAddressForm = !state.profileTab.showAddressForm;
        renderActiveTabBody();
    });

    body.querySelector("[data-cancel-address]")?.addEventListener("click", () => {
        state.profileTab.editingAddressId = null;
        state.profileTab.showAddressForm = false;
        renderActiveTabBody();
    });

    body.querySelectorAll("[data-edit-addr]").forEach((btn) => {
        btn.addEventListener("click", () => {
            state.profileTab.editingAddressId = Number(btn.dataset.editAddr);
            state.profileTab.showAddressForm = true;
            renderActiveTabBody();
        });
    });

    body.querySelectorAll("[data-default-addr]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const id = Number(btn.dataset.defaultAddr);
            const target = (state.profile?.addresses || []).find((a) => a.id === id);
            if (!target) return;
            btn.disabled = true;
            try {
                await apiFetch(`/api/me/addresses/${id}`, {
                    method: "PUT",
                    body: JSON.stringify({
                        label: target.label,
                        line1: target.line1,
                        line2: target.line2,
                        instructions: target.instructions,
                        latitude: target.latitude,
                        longitude: target.longitude,
                        isDefault: true
                    })
                });
                await loadProfileTabData();
                showToast(t("account.addrSaved"));
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
                btn.disabled = false;
            }
        });
    });

    body.querySelectorAll("[data-delete-addr]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const id = Number(btn.dataset.deleteAddr);
            btn.disabled = true;
            try {
                await apiFetch(`/api/me/addresses/${id}`, { method: "DELETE" });
                await loadProfileTabData();
                showToast(t("account.addrDeleted"));
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
                btn.disabled = false;
            }
        });
    });

    const addrForm = body.querySelector("[data-address-form]");
    addrForm?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const errEl = addrForm.querySelector("[data-address-err]");
        const saveBtn = addrForm.querySelector("[data-address-save]");
        errEl?.setAttribute("hidden", "");

        const label = addrForm.label.value.trim();
        const line1 = addrForm.line1.value.trim();
        if (!label || !line1) {
            if (errEl) {
                errEl.textContent = t("account.addrValidation");
                errEl.removeAttribute("hidden");
            }
            return;
        }

        const addrId = addrForm.addressId.value ? Number(addrForm.addressId.value) : null;
        if (saveBtn) saveBtn.disabled = true;

        try {
            const endpoint = addrId ? `/api/me/addresses/${addrId}` : "/api/me/addresses";
            await apiFetch(endpoint, {
                method: addrId ? "PUT" : "POST",
                body: JSON.stringify({
                    label,
                    line1,
                    line2: addrForm.line2.value.trim() || null,
                    instructions: addrForm.instructions.value.trim() || null,
                    isDefault: Boolean(addrForm.isDefault.checked)
                })
            });
            state.profileTab.editingAddressId = null;
            state.profileTab.showAddressForm = false;
            await loadProfileTabData();
            notifyAuthListeners();
            showToast(t("account.addrSaved"));
        } catch (err) {
            if (errEl) {
                errEl.textContent = err.message || t("common.errorGeneric");
                errEl.removeAttribute("hidden");
            }
        } finally {
            if (saveBtn?.isConnected) saveBtn.disabled = false;
        }
    });

    // Change Password
    const pwForm = body.querySelector("[data-password-form]");
    pwForm?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const errEl = pwForm.querySelector("[data-pw-err]");
        const btn = pwForm.querySelector("[data-pw-submit]");
        errEl?.setAttribute("hidden", "");

        const currentPassword = pwForm.currentPassword.value;
        const newPassword = pwForm.newPassword.value;
        const confirmNewPassword = pwForm.confirmNewPassword.value;
        const rules = evaluatePasswordRules(newPassword);

        if (!currentPassword) {
            if (errEl) {
                errEl.textContent = t("account.errPasswordRequired");
                errEl.removeAttribute("hidden");
            }
            return;
        }
        if (!rules.len || !rules.upper || !rules.lower || !rules.digit) {
            if (errEl) {
                errEl.textContent = t("account.errPasswordWeak");
                errEl.removeAttribute("hidden");
            }
            return;
        }
        if (newPassword !== confirmNewPassword) {
            if (errEl) {
                errEl.textContent = t("account.pwMismatch");
                errEl.removeAttribute("hidden");
            }
            return;
        }

        if (btn) btn.disabled = true;
        try {
            await apiFetch("/api/auth/change-password", {
                method: "POST",
                body: JSON.stringify({ currentPassword, newPassword, confirmNewPassword })
            });
            showToast(t("account.pwChangedToast"));
            clearAuthSession({ openLogin: true, expiredToast: false });
        } catch (err) {
            if (errEl) {
                errEl.textContent = err.message || t("common.errorGeneric");
                errEl.removeAttribute("hidden");
            }
        } finally {
            if (btn?.isConnected) btn.disabled = false;
        }
    });
}

/* ==========================================================================
   Tab 2: Reservations (Filter + Cancel with Reason + .ics Download)
   ========================================================================== */
async function loadReservationsTabData() {
    state.reservationsTab.loading = true;
    state.reservationsTab.error = null;
    renderActiveTabBody();

    try {
        const filter = state.reservationsTab.filter || "upcoming";
        const items = await apiFetch(`/api/me/reservations?filter=${encodeURIComponent(filter)}`);
        state.reservationsTab.items = Array.isArray(items) ? items : [];
    } catch (err) {
        state.reservationsTab.error = err.message || t("common.errorGeneric");
    } finally {
        state.reservationsTab.loading = false;
        renderActiveTabBody();
    }
}

function reservationBadgeClass(status) {
    if (status === "Confirmed") return "fire";
    if (status === "Completed") return "ok";
    if (status === "Cancelled" || status === "NoShow") return "err";
    return "";
}

function renderReservationsTab(body) {
    const filter = state.reservationsTab.filter;
    const filtersHtml = `
        <div class="acc-subfilter-row">
            ${[
                { id: "upcoming", label: t("account.resFilterUpcoming") },
                { id: "past", label: t("account.resFilterPast") },
                { id: "cancelled", label: t("account.resFilterCancelled") }
            ].map((f) => `
                <button type="button" class="acc-filter-pill ${filter === f.id ? "active" : ""}" data-res-filter="${f.id}">
                    ${esc(f.label)}
                </button>
            `).join("")}
        </div>
    `;

    let listHtml = "";
    if (state.reservationsTab.loading) {
        listHtml = renderSkeletonList(3);
    } else if (state.reservationsTab.error) {
        listHtml = renderErrorCard(state.reservationsTab.error, "data-retry-res");
    } else if (state.reservationsTab.items.length === 0) {
        listHtml = `
            <div class="acc-empty-box">
                <p>${esc(t("account.resEmpty"))}</p>
                <a href="#reserve" class="btn btn-fire btn-sm" data-acc-empty-reserve>${esc(t("account.resEmptyCta"))}</a>
            </div>
        `;
    } else {
        listHtml = state.reservationsTab.items.map((item) => {
            const r = item.reservation || {};
            const statusText = t(`account.resStatuses.${r.status}`) || r.status;
            const areaLabel = t(`reserve.areas.${r.area}`) || r.area;
            const isDialogOpen = state.reservationsTab.cancelDialogCode === r.code;

            return `
                <div class="acc-card" data-my-res-code="${esc(r.code)}">
                    <div class="acc-card-head">
                        <div>
                            <div style="font-size:0.74rem;letter-spacing:0.1em;color:var(--fire);font-weight:700;">${esc(r.code)}</div>
                            <h3 class="acc-card-title">${esc(formatLocaleDate(r.date))} · ${esc(r.formattedTimeSlot)}</h3>
                        </div>
                        <span class="acc-badge ${reservationBadgeClass(r.status)}">${esc(statusText)}</span>
                    </div>

                    <div class="acc-meta-grid">
                        <div class="acc-meta-item">
                            <span class="acc-meta-label">${esc(t("reserve.guestsLabel"))}</span>
                            <span>${esc(r.guests)} ${esc(t("account.resGuestsSuffix"))}</span>
                        </div>
                        <div class="acc-meta-item">
                            <span class="acc-meta-label">${esc(t("account.resTableLabel"))}</span>
                            <span>${esc(areaLabel)}${r.tableCode ? ` · ${esc(r.tableCode)}` : ""}</span>
                        </div>
                    </div>

                    <div class="acc-btn-row">
                        ${r.isPrivateDining ? `<span class="acc-badge warn">${esc(t("account.resPrivateBadge"))}</span>` : ""}
                        ${r.isCounterTasting ? `<span class="acc-badge fire">${esc(t("account.resCounterBadge"))}</span>` : ""}
                        ${r.occasion ? `<span class="acc-badge">${esc(r.occasion)}</span>` : ""}
                    </div>

                    ${r.cancelReason ? `
                        <div style="font-size:0.82rem;color:var(--light-muted);">${esc(r.cancelReason)}</div>
                    ` : ""}

                    ${r.status === "Confirmed" ? `
                        <div class="acc-btn-row">
                            <button type="button" class="acc-btn-sm" data-download-ics="${esc(r.code)}">
                                ${esc(t("account.resAddIcsBtn"))}
                            </button>
                            <button type="button" class="acc-btn-sm danger" data-open-res-cancel="${esc(r.code)}" data-private="${r.isPrivateDining ? "1" : "0"}">
                                ${esc(t("account.resCancelBtn"))}
                            </button>
                            ${!item.canCancel ? `<span style="font-size:0.76rem;color:var(--light-muted);">${esc(t("account.resCancelWindowClosed"))}</span>` : ""}
                        </div>
                    ` : ""}

                    ${isDialogOpen ? `
                        <form class="acc-submodal" data-res-cancel-form="${esc(r.code)}" novalidate>
                            <strong style="font-size:0.9rem;">${esc(t("account.resCancelDialogTitle"))} (${esc(r.code)})</strong>
                            <p style="margin:0;font-size:0.8rem;color:var(--light-muted);line-height:1.4;">
                                ${esc(state.reservationsTab.cancelIsPrivate
                                    ? t("account.resCancelPolicyHintPrivate")
                                    : t("account.resCancelPolicyHintStandard"))}
                            </p>
                            <label class="acc-field">
                                <span class="acc-field-label">${esc(t("account.resCancelReasonLabel"))}</span>
                                <input type="text" name="reason" class="acc-input" maxlength="400"
                                       placeholder="${esc(t("account.resCancelReasonPlaceholder"))}" />
                            </label>
                            ${state.reservationsTab.cancelError ? `
                                <div class="acc-alert err">${esc(state.reservationsTab.cancelError)}</div>
                            ` : ""}
                            <div class="acc-btn-row">
                                <button type="submit" class="acc-btn-sm danger" ${state.reservationsTab.cancelling ? "disabled" : ""}>
                                    ${esc(t("account.resCancelConfirmBtn"))}
                                </button>
                                <button type="button" class="acc-btn-sm" data-close-res-cancel>
                                    ${esc(t("account.cancelBtn"))}
                                </button>
                            </div>
                        </form>
                    ` : ""}
                </div>
            `;
        }).join("");
    }

    body.innerHTML = filtersHtml + listHtml;

    body.querySelectorAll("[data-res-filter]").forEach((btn) => {
        btn.addEventListener("click", () => {
            state.reservationsTab.filter = btn.dataset.resFilter;
            state.reservationsTab.cancelDialogCode = null;
            loadReservationsTabData();
        });
    });

    body.querySelector("[data-retry-res]")?.addEventListener("click", loadReservationsTabData);
    body.querySelector("[data-acc-empty-reserve]")?.addEventListener("click", closeAccountDrawer);

    body.querySelectorAll("[data-download-ics]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const code = btn.dataset.downloadIcs;
            btn.disabled = true;
            try {
                const resp = await apiFetch(`/api/me/reservations/${encodeURIComponent(code)}/ics`, {
                    rawResponse: true,
                    headers: { Accept: "text/calendar" }
                });
                const blob = await resp.blob();
                const url = URL.createObjectURL(blob);
                const anchor = document.createElement("a");
                anchor.href = url;
                anchor.download = `BRASA-${code}.ics`;
                document.body.appendChild(anchor);
                anchor.click();
                anchor.remove();
                URL.revokeObjectURL(url);
                showToast(t("account.resIcsToast"));
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
            } finally {
                btn.disabled = false;
            }
        });
    });

    body.querySelectorAll("[data-open-res-cancel]").forEach((btn) => {
        btn.addEventListener("click", () => {
            state.reservationsTab.cancelDialogCode = btn.dataset.openResCancel;
            state.reservationsTab.cancelIsPrivate = btn.dataset.private === "1";
            state.reservationsTab.cancelError = null;
            renderActiveTabBody();
        });
    });

    body.querySelector("[data-close-res-cancel]")?.addEventListener("click", () => {
        state.reservationsTab.cancelDialogCode = null;
        state.reservationsTab.cancelError = null;
        renderActiveTabBody();
    });

    body.querySelector("[data-res-cancel-form]")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const form = e.currentTarget;
        const code = form.dataset.resCancelForm;
        state.reservationsTab.cancelling = true;
        state.reservationsTab.cancelError = null;
        renderActiveTabBody();

        try {
            await apiFetch(`/api/me/reservations/${encodeURIComponent(code)}/cancel`, {
                method: "POST",
                body: JSON.stringify({ reason: form.reason?.value?.trim() || null })
            });
            state.reservationsTab.cancelDialogCode = null;
            showToast(t("account.resCancelledToast"));
            await loadReservationsTabData();
        } catch (err) {
            state.reservationsTab.cancelError = err.message || t("common.errorGeneric");
            showToast(state.reservationsTab.cancelError, true);
        } finally {
            state.reservationsTab.cancelling = false;
            renderActiveTabBody();
        }
    });
}

/* ==========================================================================
   Tab 3: Orders (List + Tracking Steps + Reorder + Cancel while Received)
   ========================================================================== */
async function loadOrdersTabData(silent = false) {
    clearOrdersLivePoll();
    if (!silent) {
        state.ordersTab.loading = true;
        state.ordersTab.error = null;
        renderActiveTabBody();
    }

    try {
        const paged = await apiFetch("/api/me/orders?page=1&pageSize=20");
        const orders = Array.isArray(paged?.items) ? paged.items : [];
        state.ordersTab.items = orders;

        const trackResults = await Promise.allSettled(
            orders.slice(0, 8).map((ord) => apiFetch(`/api/me/orders/${encodeURIComponent(ord.orderNumber)}`))
        );
        const map = {};
        trackResults.forEach((res) => {
            if (res.status === "fulfilled" && res.value?.order?.orderNumber) {
                map[res.value.order.orderNumber] = res.value.steps || [];
            }
        });
        state.ordersTab.expandedOrderTracking = map;

        const hasLiveOrder = orders.some(
            (ord) => ord.status !== "Delivered" && ord.status !== "ReadyForPickup" && ord.status !== "Cancelled"
        );
        if (hasLiveOrder && state.drawerOpen && state.activeTab === "orders") {
            ordersLivePollTimer = window.setTimeout(() => {
                if (state.drawerOpen && state.activeTab === "orders") {
                    loadOrdersTabData(true);
                }
            }, 3000);
        }
    } catch (err) {
        if (!silent) {
            state.ordersTab.error = err.message || t("common.errorGeneric");
        }
    } finally {
        state.ordersTab.loading = false;
        renderActiveTabBody();
    }
}

function orderBadgeClass(status) {
    if (status === "Delivered" || status === "ReadyForPickup") return "ok";
    if (status === "Cancelled") return "err";
    return "fire";
}

function renderOrdersTab(body) {
    if (state.ordersTab.loading) {
        body.innerHTML = renderSkeletonList(3);
        return;
    }
    if (state.ordersTab.error) {
        body.innerHTML = renderErrorCard(state.ordersTab.error, "data-retry-orders");
        body.querySelector("[data-retry-orders]")?.addEventListener("click", loadOrdersTabData);
        return;
    }

    const warningsHtml = state.ordersTab.reorderWarnings.length > 0 ? `
        <div class="acc-warning-box" role="status">
            <strong>${esc(t("account.ordSkippedHeading"))}</strong>
            ${state.ordersTab.reorderWarnings.map((w) => `<div>• ${esc(w)}</div>`).join("")}
        </div>
    ` : "";

    if (state.ordersTab.items.length === 0) {
        body.innerHTML = warningsHtml + `
            <div class="acc-empty-box">
                <p>${esc(t("account.ordEmpty"))}</p>
                <a href="#menu" class="btn btn-fire btn-sm" data-acc-empty-menu>${esc(t("account.ordEmptyCta"))}</a>
            </div>
        `;
        body.querySelector("[data-acc-empty-menu]")?.addEventListener("click", closeAccountDrawer);
        return;
    }

    body.innerHTML = warningsHtml + state.ordersTab.items.map((ord) => {
        const statusText = t(`account.ordStatuses.${ord.status}`) || ord.status;
        const steps = state.ordersTab.expandedOrderTracking[ord.orderNumber] || [];
        const lineCount = (ord.items || []).reduce((sum, l) => sum + Number(l.quantity || 0), 0);

        return `
            <div class="acc-card" data-my-order-num="${esc(ord.orderNumber)}">
                <div class="acc-card-head">
                    <div>
                        <div style="font-size:0.74rem;letter-spacing:0.1em;color:var(--fire);font-weight:700;">${esc(ord.orderNumber)}</div>
                        <h3 class="acc-card-title">${esc(formatLocaleDate(ord.createdAtUtc, true))}</h3>
                    </div>
                    <span class="acc-badge ${orderBadgeClass(ord.status)}">${esc(statusText)}</span>
                </div>

                <div style="display:grid;gap:0.22rem;font-size:0.84rem;color:var(--light-muted);">
                    ${(ord.items || []).map((line) => {
                        const meta = line.menuItemId ? MENU_ITEMS_BY_ID.get(Number(line.menuItemId)) : null;
                        const locName = localizeMenuItem(meta ? { ...meta, ...line } : line, getLang()).name || line.name;
                        return `
                        <div style="display:flex;justify-content:space-between;gap:0.5rem;">
                            <span>${esc(line.quantity)}× ${esc(locName)}</span>
                            <span style="color:var(--light);">${esc(line.formattedLineTotal)}</span>
                        </div>
                    `;
                    }).join("")}
                </div>

                ${steps.length > 0 ? `
                    <div class="acc-order-steps" aria-label="${esc(t("account.ordTrackingTitle"))}">
                        ${steps.map((st) => {
                            const stLabel = getLang() === "ru" && st.status
                                ? (t(`account.ordStatuses.${st.status}`) !== `account.ordStatuses.${st.status}` ? t(`account.ordStatuses.${st.status}`) : st.label)
                                : st.label;
                            return `
                            <span class="acc-order-step ${st.isCompleted ? "done" : ""} ${st.isCurrent ? "current" : ""}">
                                <span class="acc-order-step-dot" aria-hidden="true"></span>
                                <span>${esc(stLabel)}</span>
                            </span>
                        `;
                        }).join("")}
                    </div>
                ` : ""}

                <div class="acc-card-head" style="border-top:1px solid var(--border-dark);padding-top:0.65rem;">
                    <span style="font-size:0.84rem;color:var(--light-muted);">
                        ${esc(lineCount)} ${esc(t("account.ordItemsCountSuffix"))} · <strong style="color:var(--light);">${esc(ord.formattedTotal)}</strong>
                    </span>
                    <div class="acc-btn-row">
                        <button type="button" class="acc-btn-sm primary" data-reorder="${esc(ord.orderNumber)}">
                            ${esc(t("account.ordReorderBtn"))}
                        </button>
                        ${ord.status === "Received" ? `
                            <button type="button" class="acc-btn-sm danger" data-cancel-order="${esc(ord.orderNumber)}">
                                ${esc(t("account.ordCancelBtn"))}
                            </button>
                        ` : ""}
                    </div>
                </div>
            </div>
        `;
    }).join("");

    body.querySelectorAll("[data-reorder]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const ordNum = btn.dataset.reorder;
            btn.disabled = true;
            btn.textContent = t("account.ordReorderingBtn");
            state.ordersTab.reorderWarnings = [];

            try {
                const cartRes = await apiFetch(`/api/me/orders/${encodeURIComponent(ordNum)}/reorder`, {
                    method: "POST"
                });
                const warnings = Array.isArray(cartRes?.warnings) ? cartRes.warnings.filter(Boolean) : [];
                state.ordersTab.reorderWarnings = warnings;
                window.BrasaCart?.applyServerCartResponse?.(cartRes, { clearActiveOrder: true });

                if (warnings.length > 0) {
                    renderActiveTabBody();
                    showToast(warnings[0], false);
                } else {
                    showToast(t("account.ordReorderDoneToast"));
                }

                closeAccountDrawer();
                window.BrasaCart?.openCartDrawer?.();
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
            } finally {
                if (btn.isConnected) {
                    btn.disabled = false;
                    btn.textContent = t("account.ordReorderBtn");
                }
            }
        });
    });

    body.querySelectorAll("[data-cancel-order]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const ordNum = btn.dataset.cancelOrder;
            btn.disabled = true;
            try {
                await apiFetch(`/api/me/orders/${encodeURIComponent(ordNum)}/cancel`, {
                    method: "POST",
                    body: JSON.stringify({ reason: "Customer cancelled in portal" })
                });
                showToast(t("account.ordCancelledToast"));
                await loadOrdersTabData();
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
                btn.disabled = false;
            }
        });
    });
}

/* ==========================================================================
   Tab 4: My Reviews (Write, Edit -> Pending, Delete, View Replies, Delete Any Reply Under Own Review)
   ========================================================================== */
async function loadReviewsTabData() {
    state.reviewsTab.loading = true;
    state.reviewsTab.error = null;
    renderActiveTabBody();

    try {
        const list = await apiFetch("/api/me/reviews");
        state.reviewsTab.items = Array.isArray(list) ? list : [];
        state.ownReviewIds = new Set(state.reviewsTab.items.map((r) => r.id));
    } catch (err) {
        state.reviewsTab.error = err.message || t("common.errorGeneric");
    } finally {
        state.reviewsTab.loading = false;
        renderActiveTabBody();
    }
}

function reviewBadgeClass(status) {
    if (status === "Approved") return "ok";
    if (status === "Pending") return "warn";
    if (status === "Rejected") return "err";
    return "";
}

function renderReviewsTab(body) {
    if (state.reviewsTab.loading) {
        body.innerHTML = renderSkeletonList(3);
        return;
    }
    if (state.reviewsTab.error) {
        body.innerHTML = renderErrorCard(state.reviewsTab.error, "data-retry-reviews");
        body.querySelector("[data-retry-reviews]")?.addEventListener("click", loadReviewsTabData);
        return;
    }

    const editingRev = state.reviewsTab.editingReviewId
        ? state.reviewsTab.items.find((r) => r.id === state.reviewsTab.editingReviewId)
        : null;

    const todayIso = new Date().toISOString().slice(0, 10);
    const activeRating = editingRev ? state.reviewsTab.formRating : state.reviewsTab.formRating;

    const headerActionHtml = `
        <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;">
            <span style="font-size:0.84rem;color:var(--light-muted);">${esc(t("reviews.formNote"))}</span>
            <button type="button" class="acc-btn-sm primary" data-toggle-review-form>
                ${esc(state.reviewsTab.formOpen ? t("account.cancelBtn") : t("account.revWriteBtn"))}
            </button>
        </div>
    `;

    const formHtml = state.reviewsTab.formOpen ? `
        <form class="acc-card" data-my-review-form novalidate>
            <h3 class="acc-card-title">${esc(editingRev ? t("account.revFormEditTitle") : t("account.revFormCreateTitle"))}</h3>
            <div>
                <div class="acc-field-label" style="margin-bottom:0.35rem;">${esc(t("account.revRatingLabel"))}</div>
                <div class="acc-star-row" data-acc-star-picker>
                    ${[1, 2, 3, 4, 5].map((star) => `
                        <button type="button" class="acc-star-btn ${star <= activeRating ? "active" : ""}" data-acc-star="${star}" aria-label="${star}">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                                <path d="M12 2.5l2.9 5.9 6.5.9-4.7 4.6 1.1 6.5L12 17.3l-5.8 3.1 1.1-6.5L2.6 9.3l6.5-.9L12 2.5z" />
                            </svg>
                        </button>
                    `).join("")}
                </div>
            </div>

            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.revVisitDateLabel"))}</span>
                <input type="date" name="visitDate" class="acc-input" max="${todayIso}" value="${esc(editingRev?.visitDate || todayIso)}" />
            </label>

            <label class="acc-field">
                <span class="acc-field-label">${esc(t("account.revCommentLabel"))}</span>
                <textarea name="comment" rows="3" class="acc-input" required minlength="10" maxlength="1000"
                          placeholder="${esc(t("account.revCommentPlaceholder"))}">${esc(editingRev?.comment || "")}</textarea>
            </label>

            <div class="acc-alert err" data-my-rev-err hidden></div>
            <div class="acc-btn-row">
                <button type="submit" class="acc-btn-sm primary" data-my-rev-submit>
                    ${esc(editingRev ? t("account.revUpdateBtn") : t("account.revSubmitBtn"))}
                </button>
                <button type="button" class="acc-btn-sm" data-cancel-review-form>${esc(t("account.cancelBtn"))}</button>
            </div>
        </form>
    ` : "";

    const listHtml = state.reviewsTab.items.length === 0 ? `
        <div class="acc-empty-box">
            <p>${esc(t("account.revEmpty"))}</p>
            ${!state.reviewsTab.formOpen ? `
                <button type="button" class="btn btn-fire btn-sm" data-empty-write-review>${esc(t("account.revWriteBtn"))}</button>
            ` : ""}
        </div>
    ` : state.reviewsTab.items.map((rev) => {
        const statusLabel = t(`account.revStatuses.${rev.status}`) || rev.status;
        const replies = Array.isArray(rev.replies) ? rev.replies : [];
        return `
            <div class="acc-card" data-my-review-id="${rev.id}">
                <div class="acc-card-head">
                    <div>
                        <strong>${"★".repeat(Math.max(1, Math.min(5, rev.rating)))}</strong>
                        <span style="font-size:0.8rem;color:var(--light-muted);margin-left:0.4rem;">${esc(formatLocaleDate(rev.visitDate))}</span>
                    </div>
                    <span class="acc-badge ${reviewBadgeClass(rev.status)}">${esc(statusLabel)}</span>
                </div>

                <p style="margin:0;font-size:0.9rem;line-height:1.48;">${esc(rev.comment)}</p>

                ${rev.adminNote ? `
                    <div style="font-size:0.8rem;color:var(--fire);">${esc(t("account.revAdminNotePrefix"))}${esc(rev.adminNote)}</div>
                ` : ""}

                <div class="acc-btn-row">
                    <button type="button" class="acc-btn-sm" data-edit-my-rev="${rev.id}">${esc(t("account.revEditBtn"))}</button>
                    <button type="button" class="acc-btn-sm danger" data-delete-my-rev="${rev.id}">${esc(t("account.revDeleteBtn"))}</button>
                </div>

                <div class="acc-replies-box">
                    <div style="font-size:0.74rem;letter-spacing:0.08em;text-transform:uppercase;color:var(--light-muted);font-weight:700;">
                        ${esc(t("account.revRepliesHeading"))} (${replies.length})
                    </div>
                    ${replies.length === 0 ? `
                        <div style="font-size:0.8rem;color:var(--light-muted);">${esc(t("account.revNoReplies"))}</div>
                    ` : replies.map((rep) => `
                        <div class="acc-reply-item ${rep.isOfficial ? "official" : ""}" data-my-reply-id="${rep.id}">
                            <div class="acc-card-head">
                                <span style="font-size:0.8rem;font-weight:700;display:inline-flex;align-items:center;gap:0.4rem;flex-wrap:wrap;">
                                    <span>${esc(rep.authorName)}</span>
                                    ${rep.isOfficial ? `<span class="acc-badge fire">${esc(t("reviews.officialBadge"))}</span>` : ""}
                                    ${rep.status === "Pending" ? `<span class="acc-badge warn">${esc(t("account.revPendingReplyTag"))}</span>` : ""}
                                    ${rep.status === "Rejected" ? `<span class="acc-badge err">${esc(t("account.revRejectedReplyTag"))}</span>` : ""}
                                </span>
                                <button type="button" class="acc-btn-sm danger" style="padding:0.22rem 0.58rem;font-size:0.72rem;" data-delete-reply-under-mine="${rep.id}">
                                    ${esc(t("reviews.deleteReplyBtn"))}
                                </button>
                            </div>
                            <div style="font-size:0.84rem;color:var(--light);">${esc(rep.body)}</div>
                        </div>
                    `).join("")}
                </div>
            </div>
        `;
    }).join("");

    body.innerHTML = headerActionHtml + formHtml + listHtml;

    const openWriteForm = () => {
        state.reviewsTab.editingReviewId = null;
        state.reviewsTab.formRating = 5;
        state.reviewsTab.formOpen = true;
        renderActiveTabBody();
    };

    body.querySelector("[data-retry-reviews]")?.addEventListener("click", loadReviewsTabData);
    body.querySelector("[data-empty-write-review]")?.addEventListener("click", openWriteForm);
    body.querySelector("[data-toggle-review-form]")?.addEventListener("click", () => {
        if (state.reviewsTab.formOpen) {
            state.reviewsTab.formOpen = false;
            state.reviewsTab.editingReviewId = null;
            renderActiveTabBody();
        } else {
            openWriteForm();
        }
    });
    body.querySelector("[data-cancel-review-form]")?.addEventListener("click", () => {
        state.reviewsTab.formOpen = false;
        state.reviewsTab.editingReviewId = null;
        renderActiveTabBody();
    });

    body.querySelectorAll("[data-acc-star]").forEach((btn) => {
        btn.addEventListener("click", () => {
            state.reviewsTab.formRating = Number(btn.dataset.accStar || 5);
            body.querySelectorAll("[data-acc-star]").forEach((b) => {
                b.classList.toggle("active", Number(b.dataset.accStar) <= state.reviewsTab.formRating);
            });
        });
    });

    body.querySelectorAll("[data-edit-my-rev]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const id = Number(btn.dataset.editMyRev);
            const match = state.reviewsTab.items.find((r) => r.id === id);
            if (!match) return;
            state.reviewsTab.editingReviewId = id;
            state.reviewsTab.formRating = Number(match.rating || 5);
            state.reviewsTab.formOpen = true;
            renderActiveTabBody();
        });
    });

    body.querySelectorAll("[data-delete-my-rev]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const id = Number(btn.dataset.deleteMyRev);
            btn.disabled = true;
            try {
                await apiFetch(`/api/me/reviews/${id}`, { method: "DELETE" });
                showToast(t("account.revDeletedToast"));
                await loadReviewsTabData();
                window.BrasaApp?.reloadReviews?.();
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
                btn.disabled = false;
            }
        });
    });

    body.querySelectorAll("[data-delete-reply-under-mine]").forEach((btn) => {
        btn.addEventListener("click", async () => {
            const replyId = Number(btn.dataset.deleteReplyUnderMine);
            btn.disabled = true;
            try {
                await apiFetch(`/api/reviews/replies/${replyId}`, { method: "DELETE" });
                state.ownReplyIds.delete(replyId);
                showToast(t("reviews.replyDeleted"));
                await loadReviewsTabData();
                window.BrasaApp?.reloadReviews?.();
            } catch (err) {
                showToast(err.message || t("common.errorGeneric"), true);
                btn.disabled = false;
            }
        });
    });

    const revForm = body.querySelector("[data-my-review-form]");
    revForm?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const errEl = revForm.querySelector("[data-my-rev-err]");
        const submitBtn = revForm.querySelector("[data-my-rev-submit]");
        errEl?.setAttribute("hidden", "");

        const comment = (revForm.comment.value || "").trim();
        const visitDate = revForm.visitDate.value || null;
        if (comment.length < 10 || comment.length > 1000) {
            if (errEl) {
                errEl.textContent = t("account.revCommentValidation");
                errEl.removeAttribute("hidden");
            }
            return;
        }

        if (submitBtn) submitBtn.disabled = true;
        try {
            const editId = state.reviewsTab.editingReviewId;
            await apiFetch(editId ? `/api/me/reviews/${editId}` : "/api/me/reviews", {
                method: editId ? "PUT" : "POST",
                body: JSON.stringify({
                    rating: state.reviewsTab.formRating,
                    comment,
                    visitDate
                })
            });
            state.reviewsTab.formOpen = false;
            state.reviewsTab.editingReviewId = null;
            showToast(editId ? t("account.revUpdatedToast") : t("account.revSavedToast"));
            await loadReviewsTabData();
            window.BrasaApp?.reloadReviews?.();
        } catch (err) {
            if (errEl) {
                errEl.textContent = err.message || t("common.errorGeneric");
                errEl.removeAttribute("hidden");
            }
        } finally {
            if (submitBtn?.isConnected) submitBtn.disabled = false;
        }
    });
}

/* ==========================================================================
   Sign Out & Lifecycle Wiring
   ========================================================================== */
async function signOut() {
    const rt = getStoredRefreshToken();
    try {
        if (state.accessToken) {
            await apiFetch("/api/auth/logout", {
                method: "POST",
                body: JSON.stringify({ refreshToken: rt || null })
            });
        }
    } catch {
        // Proceed clearing client session even if server revoke call already invalidated token
    }

    clearAuthSession({ openLogin: false, expiredToast: false });
    showToast(t("account.signedOutToast"));
}

export function initAccount() {
    if (accountInitPromise) return accountInitPromise;
    accountInitPromise = initAccountInternal().catch((err) => {
        console.warn("Account init error:", err);
    });
    return accountInitPromise;
}

async function initAccountInternal() {
    if (state.initialized) return;
    state.initialized = true;

    window.BrasaAccount = {
        initAccount,
        getUser,
        onAuthChange,
        openAccount,
        apiFetch,
        openSignIn: () => openSignInModal("signin"),
        getProfile: () => state.profile,
        refreshProfile: async () => {
            if (!state.user || state.user.role !== "Customer") return null;
            await loadProfileTabData();
            return state.profile;
        },
        getOwnershipSets: () => ({
            reviewIds: state.ownReviewIds,
            replyIds: state.ownReplyIds
        }),
        registerCreatedReview: (review) => {
            if (review?.id) {
                state.ownReviewIds.add(review.id);
                state.reviewsTab.items = [review, ...state.reviewsTab.items.filter((r) => r.id !== review.id)];
                if (state.drawerOpen && state.activeTab === "reviews") {
                    renderActiveTabBody();
                }
            }
        },
        registerCreatedReply: (reply) => {
            if (reply?.id) state.ownReplyIds.add(reply.id);
        },
        unregisterReply: (replyId) => {
            state.ownReplyIds.delete(replyId);
        }
    };

    const trigger = document.querySelector("[data-account-trigger]");
    const menu = document.querySelector("[data-account-menu]");

    trigger?.addEventListener("click", (e) => {
        e.stopPropagation();
        toggleNavMenu();
    });

    menu?.querySelectorAll("[data-account-open]").forEach((btn) => {
        btn.addEventListener("click", () => {
            openAccount(btn.dataset.accountOpen || "profile");
        });
    });

    menu?.querySelector("[data-account-signout]")?.addEventListener("click", signOut);

    document.addEventListener("click", (e) => {
        if (state.menuOpen && !e.target.closest("[data-account-nav]")) {
            closeNavMenu();
        }
    });

    document.addEventListener("keydown", (e) => {
        if (e.key === "Escape" && state.menuOpen && !window.BrasaOverlays?.hasAnyBlockingOpen?.()) {
            closeNavMenu();
            trigger?.focus();
        }
    });

    document.addEventListener("visibilitychange", () => {
        if (document.hidden) {
            clearOrdersLivePoll();
        } else if (state.drawerOpen && state.activeTab === "orders" && state.user?.role === "Customer") {
            loadOrdersTabData(true);
        }
    });

    window.addEventListener("brasa:lang", () => {
        renderNavbarAccountState();
        if (state.authModalOpen) renderAuthModalContent();
        if (state.drawerOpen) {
            renderAccountDrawerShell();
            loadActiveAccountTab();
        }
    });

    window.addEventListener("brasa:orderPlaced", () => {
        if (state.drawerOpen && state.activeTab === "orders") {
            loadOrdersTabData();
        }
    });

    window.addEventListener("brasa:reservationChanged", () => {
        if (state.drawerOpen && state.activeTab === "reservations") {
            loadReservationsTabData();
        }
    });

    renderNavbarAccountState();

    // Restore session silently from refresh token if available
    if (getStoredRefreshToken()) {
        try {
            await refreshSession({ openModalOnFailure: false, suppressNotify: true });
            await preloadAuthenticatedData();
            notifyAuthListeners();
        } catch {
            // Invalid stored refresh token already cleared cleanly
        }
    }
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", () => {
        initAccount();
    });
} else {
    initAccount();
}
