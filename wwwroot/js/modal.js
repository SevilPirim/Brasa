// File: wwwroot/js/modal.js
import { addToCart, showToast } from "./cart.js";
import { DIET_SVG_ICONS, getEffectiveDietState, localizeMenuItem, localizeOptionName, resolveDishImageUrl } from "./menu-data.js";

const modalState = {
    isOpen: false,
    detail: null,
    selectedDonenessId: null,
    selectedSideId: null,
    selectedAddOnIds: new Set(),
    quantity: 1,
    specialInstructions: "",
    liveTotalText: "",
    quoteLoading: false
};

let modalInitialized = false;
let modalLoadSeq = 0;
let modalQuoteSeq = 0;
let modalReturnFocusEl = null;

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
    if (app()?.escapeHtml) return app().escapeHtml(value);
    return String(value ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

async function apiFetch(url, options) {
    return app().apiFetch(url, options);
}

export function isModalOpen() {
    return modalState.isOpen;
}

function ensureModalDom() {
    if (document.getElementById("brasa-item-modal-backdrop")) return;

    const backdrop = document.createElement("div");
    backdrop.id = "brasa-item-modal-backdrop";
    backdrop.className = "brasa-modal-backdrop";
    backdrop.innerHTML = `
        <div class="brasa-modal-dialog" role="dialog" aria-modal="true" aria-labelledby="brasa-modal-title">
            <div class="modal-hero-strip">
                <img src="" alt="" data-modal-img />
                <div class="modal-hero-placeholder" data-modal-placeholder hidden>
                    <span class="modal-hero-placeholder-kicker">BRASA</span>
                    <span class="modal-hero-placeholder-title" data-modal-placeholder-title></span>
                </div>
                <button type="button" class="modal-close-btn" data-modal-close>&times;</button>
            </div>
            <div class="modal-scroll-body" data-modal-body></div>
            <div class="modal-footer-bar" data-modal-footer></div>
        </div>
    `;

    document.body.appendChild(backdrop);

    const imgEl = backdrop.querySelector("[data-modal-img]");
    imgEl?.addEventListener("error", () => {
        if (!modalState.detail) return;
        imgEl.hidden = true;
        const ph = backdrop.querySelector("[data-modal-placeholder]");
        if (ph) ph.hidden = false;
    });

    backdrop.addEventListener("click", (e) => {
        if (e.target === backdrop) {
            closeItemModal();
        }
    });

    backdrop.querySelector("[data-modal-close]").addEventListener("click", closeItemModal);

    backdrop.addEventListener("keydown", (e) => {
        if (e.key !== "Tab" || !modalState.isOpen) return;
        if (window.BrasaOverlays && !window.BrasaOverlays.isTopmost("modal")) return;
        const dialog = backdrop.querySelector(".brasa-modal-dialog");
        if (!dialog) return;
        const focusables = [...dialog.querySelectorAll(
            'button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled]), a[href], [tabindex]:not([tabindex="-1"])'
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
}

export function closeItemModal() {
    modalState.isOpen = false;
    try {
        document.getElementById("brasa-item-modal-backdrop")?.classList.remove("open");
    } finally {
        window.BrasaOverlays?.close("modal");
        if (modalReturnFocusEl && modalReturnFocusEl.isConnected && !window.BrasaOverlays?.hasAnyBlockingOpen?.()) {
            modalReturnFocusEl.focus();
        }
        modalReturnFocusEl = null;
    }
}

function getSelectedOptionIds() {
    const ids = [];
    if (modalState.selectedDonenessId !== null) ids.push(modalState.selectedDonenessId);
    if (modalState.selectedSideId !== null) ids.push(modalState.selectedSideId);
    for (const id of modalState.selectedAddOnIds) {
        ids.push(id);
    }
    return ids;
}

function applyDefaultSelections(detail) {
    modalState.selectedDonenessId = null;
    modalState.selectedSideId = null;
    modalState.selectedAddOnIds = new Set();

    const options = detail?.options || [];
    const donenessOpts = options.filter((o) => o.optionType === "Doneness");
    const sideOpts = options.filter((o) => o.optionType === "Side");
    const addOnOpts = options.filter((o) => o.optionType === "AddOn");

    if (donenessOpts.length > 0) {
        const def = donenessOpts.find((o) => o.isDefault) || donenessOpts.find((o) => o.isRequired) || donenessOpts[0];
        modalState.selectedDonenessId = def.id;
    }

    if (sideOpts.length > 0) {
        const def = sideOpts.find((o) => o.isDefault) || sideOpts.find((o) => o.isRequired) || sideOpts[0];
        modalState.selectedSideId = def.id;
    }

    for (const opt of addOnOpts) {
        if (opt.isDefault) {
            modalState.selectedAddOnIds.add(opt.id);
        }
    }
}

async function refreshModalQuote() {
    const detail = modalState.detail;
    if (!detail) return;

    const seq = ++modalQuoteSeq;
    modalState.quoteLoading = true;
    renderModalFooter();

    try {
        const quote = await apiFetch("/api/orders/quote", {
            method: "POST",
            body: JSON.stringify({
                orderType: "Pickup",
                tipPercent: 0,
                items: [
                    {
                        menuItemId: detail.id,
                        isGiftCard: false,
                        quantity: modalState.quantity,
                        selectedOptionIds: getSelectedOptionIds(),
                        specialInstructions: modalState.specialInstructions.trim() || null
                    }
                ]
            })
        });

        if (seq !== modalQuoteSeq) return;
        const line = quote?.lines?.[0];
        modalState.liveTotalText = line?.formattedLineTotal || quote?.formattedSubtotal || detail.formattedPrice;
    } catch {
        if (seq !== modalQuoteSeq) return;
        modalState.liveTotalText = detail.formattedPrice;
    } finally {
        if (seq === modalQuoteSeq) {
            modalState.quoteLoading = false;
            renderModalFooter();
        }
    }
}

function renderModalDietBadgesHtml(detail) {
    const diet = getEffectiveDietState(detail);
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
    if (badges.length === 0) return "";
    return `<div class="modal-diet-badges">${badges.join("")}</div>`;
}

function renderOptionGroupHtml(title, isRequired, options, isActiveFn, groupKey) {
    if (!options || options.length === 0) return "";

    return `
        <div>
            <div class="modal-option-group-head">
                <span class="modal-option-group-title">${esc(title)}</span>
                <span class="modal-option-req">${esc(isRequired ? t("modal.requiredBadge") : t("modal.optionalBadge"))}</span>
            </div>
            <div class="modal-chips-grid">
                ${options.map((opt) => {
                    const active = isActiveFn(opt.id);
                    const deltaLabel = opt.extraPrice > 0
                        ? `+ ${opt.formattedExtraPrice}`
                        : (groupKey === "Side" ? t("modal.included") : "");
                    return `
                            <button type="button"
                                    class="option-chip ${active ? "active" : ""}"
                                    data-opt-group="${esc(groupKey)}"
                                    data-opt-id="${opt.id}">
                                <span>${esc(localizeOptionName(opt, getLang()))}</span>
                                ${deltaLabel ? `<span class="option-chip-delta">${esc(deltaLabel)}</span>` : ""}
                            </button>
                    `;
                }).join("")}
            </div>
        </div>
    `;
}

function renderModalContent() {
    const backdrop = document.getElementById("brasa-item-modal-backdrop");
    const detail = modalState.detail;
    if (!backdrop || !detail) return;
    const locDetail = localizeMenuItem(detail, getLang());

    const closeBtn = backdrop.querySelector("[data-modal-close]");
    if (closeBtn) closeBtn.setAttribute("aria-label", t("modal.closeAria"));

    const img = backdrop.querySelector("[data-modal-img]");
    const ph = backdrop.querySelector("[data-modal-placeholder]");
    const phTitle = backdrop.querySelector("[data-modal-placeholder-title]");
    const resolvedUrl = resolveDishImageUrl(detail);

    if (phTitle) phTitle.textContent = locDetail.name || "";
    if (img && ph) {
        if (resolvedUrl) {
            img.src = resolvedUrl;
            img.alt = locDetail.name || "";
            img.hidden = false;
            ph.hidden = true;
        } else {
            img.removeAttribute("src");
            img.alt = "";
            img.hidden = true;
            ph.hidden = false;
        }
    }

    const body = backdrop.querySelector("[data-modal-body]");
    const options = detail.options || [];
    const donenessOpts = options.filter((o) => o.optionType === "Doneness");
    const sideOpts = options.filter((o) => o.optionType === "Side");
    const addOnOpts = options.filter((o) => o.optionType === "AddOn");
    const badgesHtml = renderModalDietBadgesHtml(detail);

    body.innerHTML = `
        <div>
            <div class="section-kicker" style="margin-bottom:0.25rem;">
                ${esc(locDetail.categoryName)} · ~${esc(detail.prepMinutes)} ${esc(t("menu.prepTime"))}
            </div>
            <div style="display:flex;justify-content:space-between;align-items:flex-start;gap:1rem;">
                <h2 id="brasa-modal-title" class="display-heading" style="font-size:1.65rem;">${esc(locDetail.name)}</h2>
                <span style="font-family:var(--font-display);font-size:1.25rem;color:var(--fire);font-weight:700;white-space:nowrap;">
                    ${esc(detail.formattedPrice)}
                </span>
            </div>
            ${badgesHtml}
            <p style="margin:0.55rem 0 0;color:var(--light-muted);font-size:0.93rem;">${esc(locDetail.description)}</p>
        </div>

        ${renderOptionGroupHtml(t("modal.doneness"), true, donenessOpts, (id) => modalState.selectedDonenessId === id, "Doneness")}
        ${renderOptionGroupHtml(t("modal.side"), false, sideOpts, (id) => modalState.selectedSideId === id, "Side")}
        ${renderOptionGroupHtml(t("modal.addOn"), false, addOnOpts, (id) => modalState.selectedAddOnIds.has(id), "AddOn")}

        <div>
            <label for="brasa-modal-notes" class="modal-option-group-title" style="display:block;margin-bottom:0.45rem;">
                ${esc(t("modal.notesLabel"))}
            </label>
            <textarea id="brasa-modal-notes"
                      class="modal-textarea"
                      maxlength="300"
                      placeholder="${esc(t("modal.notesPlaceholder"))}">${esc(modalState.specialInstructions)}</textarea>
        </div>
    `;

    body.querySelectorAll("[data-opt-group]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const group = btn.dataset.optGroup;
            const id = Number(btn.dataset.optId);
            if (group === "Doneness") {
                modalState.selectedDonenessId = id;
            } else if (group === "Side") {
                modalState.selectedSideId = modalState.selectedSideId === id ? null : id;
            } else if (group === "AddOn") {
                if (modalState.selectedAddOnIds.has(id)) {
                    modalState.selectedAddOnIds.delete(id);
                } else {
                    modalState.selectedAddOnIds.add(id);
                }
            }
            renderModalContent();
            refreshModalQuote();
        });
    });

    const notesInput = body.querySelector("#brasa-modal-notes");
    notesInput?.addEventListener("input", () => {
        modalState.specialInstructions = notesInput.value;
    });

    renderModalFooter();
}

function renderModalFooter() {
    const backdrop = document.getElementById("brasa-item-modal-backdrop");
    const detail = modalState.detail;
    if (!backdrop || !detail) return;

    const footer = backdrop.querySelector("[data-modal-footer]");
    const priceDisplay = modalState.quoteLoading ? t("modal.calculating") : (modalState.liveTotalText || detail.formattedPrice);

    footer.innerHTML = `
        <div style="display:flex;align-items:center;gap:0.75rem;">
            <span style="font-size:0.82rem;color:var(--light-muted);">${esc(t("modal.qtyLabel"))}</span>
            <div class="qty-stepper">
                <button type="button" class="qty-btn" data-modal-qty-dec aria-label="${esc(t("common.decreaseQty"))}">−</button>
                <span class="qty-val">${esc(modalState.quantity)}</span>
                <button type="button" class="qty-btn" data-modal-qty-inc aria-label="${esc(t("common.increaseQty"))}">+</button>
            </div>
        </div>
        <button type="button"
                class="btn btn-fire"
                style="flex:1;min-width:200px;"
                data-modal-add-btn
                ${!detail.isAvailable ? "disabled" : ""}>
            ${detail.isAvailable
                ? `${esc(t("modal.addToOrder"))} · ${esc(priceDisplay)}`
                : esc(t("menu.soldOut"))}
        </button>
    `;

    footer.querySelector("[data-modal-qty-dec]")?.addEventListener("click", () => {
        if (modalState.quantity <= 1) return;
        modalState.quantity -= 1;
        refreshModalQuote();
    });

    footer.querySelector("[data-modal-qty-inc]")?.addEventListener("click", () => {
        if (modalState.quantity >= 20) return;
        modalState.quantity += 1;
        refreshModalQuote();
    });

    const addBtn = footer.querySelector("[data-modal-add-btn]");
    addBtn?.addEventListener("click", async () => {
        if (!detail.isAvailable) return;
        const modalImg = backdrop.querySelector("[data-modal-img]:not([hidden])")
            || backdrop.querySelector("[data-modal-placeholder]")
            || addBtn;
        addBtn.disabled = true;

        try {
            await addToCart({
                menuItemId: detail.id,
                quantity: modalState.quantity,
                note: modalState.specialInstructions.trim() || null,
                donenessOptionId: modalState.selectedDonenessId,
                sideOptionId: modalState.selectedSideId,
                addOnOptionIds: [...modalState.selectedAddOnIds],
                imageUrl: resolveDishImageUrl(detail),
                nameEn: detail.nameEn,
                nameAz: detail.nameAz
            }, modalImg);
            closeItemModal();
        } catch {
            if (addBtn.isConnected) addBtn.disabled = false;
        }
    });
}

async function fetchDetailAndOpen({ id = null, slug = null }, preserveSelection = false) {
    ensureModalDom();
    const backdrop = document.getElementById("brasa-item-modal-backdrop");
    const seq = ++modalLoadSeq;

    if (!preserveSelection) {
        modalReturnFocusEl = document.activeElement instanceof HTMLElement ? document.activeElement : null;
        modalState.isOpen = true;
        modalState.detail = null;
        modalState.quantity = 1;
        modalState.specialInstructions = "";
        modalState.liveTotalText = "";
        backdrop.classList.add("open");
        window.BrasaOverlays?.open("modal", {
            element: backdrop,
            lockScroll: true,
            onEscape: closeItemModal
        });

        const body = backdrop.querySelector("[data-modal-body]");
        const footer = backdrop.querySelector("[data-modal-footer]");
        const img = backdrop.querySelector("[data-modal-img]");
        const ph = backdrop.querySelector("[data-modal-placeholder]");
        if (img) {
            img.removeAttribute("src");
            img.hidden = true;
        }
        if (ph) ph.hidden = true;
        if (body) body.innerHTML = `<p style="color:var(--light-muted);">${esc(t("common.loading"))}</p>`;
        if (footer) footer.innerHTML = "";
        window.requestAnimationFrame(() => {
            backdrop.querySelector("[data-modal-close]")?.focus();
        });
    }

    try {
        const endpoint = id ? `/api/menu/${id}` : `/api/menu/slug/${encodeURIComponent(slug)}`;
        const detail = await apiFetch(endpoint);
        if (seq !== modalLoadSeq) return;

        modalState.detail = detail;
        if (!preserveSelection) {
            applyDefaultSelections(detail);
        }
        modalState.liveTotalText = detail.formattedPrice;
        renderModalContent();
        await refreshModalQuote();
    } catch (err) {
        if (seq !== modalLoadSeq) return;
        showToast(err.message || t("common.errorGeneric"), true);
        closeItemModal();
    }
}

export async function openItemModal(idOrSlug) {
    if (typeof idOrSlug === "number" || /^\d+$/.test(String(idOrSlug))) {
        await fetchDetailAndOpen({ id: Number(idOrSlug) }, false);
    } else {
        await fetchDetailAndOpen({ slug: String(idOrSlug) }, false);
    }
}

export function initModal() {
    if (modalInitialized) return;
    modalInitialized = true;

    ensureModalDom();

    document.addEventListener("keydown", (e) => {
        if (window.BrasaOverlays) return;
        if (e.key === "Escape" && modalState.isOpen) {
            closeItemModal();
        }
    });

    window.addEventListener("brasa:lang", () => {
        if (modalState.isOpen && modalState.detail?.id) {
            fetchDetailAndOpen({ id: modalState.detail.id }, true);
        }
    });
}
