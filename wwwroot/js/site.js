// File: wwwroot/js/site.js
(() => {
    const LANG_STORAGE_KEY = "brasa_lang";

    let activeHeroDishKey = "ribeye";
    let activeReviewFilter = "";
    let autoFilledReviewAuthor = false;
    let reviewSubmitting = false;
    let contactMap = null;
    let contactMapMarker = null;
    let contactMapCoords = null;
    let contactMapDetails = null;
    let contactMapResizeObserver = null;
    let contactMapTileFallbackApplied = false;

    // Single shared CustomEvent bus: canonical names "brasa:auth", "brasa:cart", "brasa:lang"
    const bus = {
        emit(name, detail = {}) {
            window.dispatchEvent(new CustomEvent(name, { detail }));
        },
        on(name, handler, options) {
            window.addEventListener(name, handler, options);
            return () => window.removeEventListener(name, handler, options);
        }
    };
    window.BrasaEvents = bus;

    // Unified overlay stack: resolves Escape & Tab traps strictly for the topmost open overlay
    // and maintains ref-counted Lenis + root scroll locks inside try/finally guards.
    const overlays = (() => {
        const stack = []; // { id, element, onEscape, lockScroll }
        const scrollLocks = new Set();

        function syncScrollLock() {
            const docEl = document.documentElement;
            if (scrollLocks.size > 0) {
                window.BrasaLenis?.stop?.();
                if (docEl.dataset.brasaScrollLocked !== "1") {
                    const sbWidth = Math.max(0, window.innerWidth - docEl.clientWidth);
                    docEl.dataset.brasaPrevPaddingRight = document.body.style.paddingRight || "";
                    docEl.dataset.brasaScrollLocked = "1";
                    if (sbWidth > 0) {
                        document.body.style.paddingRight = `${sbWidth}px`;
                    }
                    docEl.style.overflow = "hidden";
                }
            } else {
                if (docEl.dataset.brasaScrollLocked === "1") {
                    docEl.style.overflow = "";
                    document.body.style.paddingRight = docEl.dataset.brasaPrevPaddingRight || "";
                    delete docEl.dataset.brasaScrollLocked;
                    delete docEl.dataset.brasaPrevPaddingRight;
                }
                window.BrasaLenis?.start?.();
            }
        }

        function open(id, opts = {}) {
            const idx = stack.findIndex((entry) => entry.id === id);
            if (idx !== -1) stack.splice(idx, 1);
            stack.push({
                id,
                element: opts.element || null,
                onEscape: typeof opts.onEscape === "function" ? opts.onEscape : null,
                lockScroll: opts.lockScroll !== false
            });
            if (opts.lockScroll !== false) {
                scrollLocks.add(id);
            }
            syncScrollLock();
        }

        function close(id) {
            const idx = stack.findIndex((entry) => entry.id === id);
            if (idx !== -1) {
                stack.splice(idx, 1);
            }
            scrollLocks.delete(id);
            syncScrollLock();
        }

        function forceUnlockAll() {
            stack.length = 0;
            scrollLocks.clear();
            syncScrollLock();
        }

        function getTopmost() {
            return stack.length > 0 ? stack[stack.length - 1] : null;
        }

        function isTopmost(id) {
            return getTopmost()?.id === id;
        }

        function isOpen(id) {
            return stack.some((entry) => entry.id === id);
        }

        function hasAnyBlockingOpen() {
            return scrollLocks.size > 0;
        }

        document.addEventListener("keydown", (e) => {
            if (e.key !== "Escape") return;
            const top = getTopmost();
            if (!top || !top.onEscape) return;
            e.preventDefault();
            e.stopImmediatePropagation();
            try {
                top.onEscape(e);
            } catch (err) {
                console.warn("Overlay Escape handler failed:", err);
                close(top.id);
            }
        }, true);

        return { open, close, getTopmost, isTopmost, isOpen, hasAnyBlockingOpen, forceUnlockAll };
    })();
    window.BrasaOverlays = overlays;

    const SUPPORTED_LANGS = ["az", "en", "ru"];

    function normalizeLang(value) {
        const clean = String(value || "").trim().toLowerCase();
        return SUPPORTED_LANGS.includes(clean) ? clean : "en";
    }

    function getApiLang(lang = currentLang) {
        return lang === "az" ? "az" : "en";
    }

    function resolveInitialLanguage() {
        const params = new URLSearchParams(window.location.search);
        const queryLang = params.get("lang");
        if (queryLang) {
            const cleanQuery = queryLang.trim().toLowerCase();
            if (SUPPORTED_LANGS.includes(cleanQuery)) {
                localStorage.setItem(LANG_STORAGE_KEY, cleanQuery);
                return cleanQuery;
            }
        }

        const stored = localStorage.getItem(LANG_STORAGE_KEY);
        if (stored) {
            const cleanStored = stored.trim().toLowerCase();
            if (SUPPORTED_LANGS.includes(cleanStored)) {
                return cleanStored;
            }
        }

        const bodyLang = document.body?.dataset?.lang;
        return normalizeLang(bodyLang);
    }

    let currentLang = resolveInitialLanguage();

    function getDict() {
        return (window.BRASA_I18N && window.BRASA_I18N[currentLang]) || window.BRASA_I18N.en;
    }

    function lookupDictPath(dict, parts) {
        let cursor = dict;
        for (const p of parts) {
            if (cursor && typeof cursor === "object" && p in cursor) {
                cursor = cursor[p];
            } else {
                return undefined;
            }
        }
        return cursor;
    }

    function t(path) {
        const parts = path.split(".");
        const localized = lookupDictPath(getDict(), parts);
        if (localized !== undefined) return localized;
        const fallback = lookupDictPath(window.BRASA_I18N?.en, parts);
        return fallback !== undefined ? fallback : path;
    }

    function formatMoney(amount) {
        const num = Number(amount || 0).toFixed(2);
        return currentLang === "az" ? `${num} ₼` : `$${num}`;
    }

    function extractApiErrorMessage(payload) {
        if (!payload || typeof payload === "string") {
            return typeof payload === "string" && payload.trim() ? payload.trim() : t("common.errorGeneric");
        }
        if (payload.errors && typeof payload.errors === "object") {
            const list = Object.values(payload.errors).flat().filter(Boolean);
            if (list.length > 0) return list.join(" ");
        }
        return payload.detail || payload.title || t("common.errorGeneric");
    }

    async function apiFetch(url, options = {}) {
        if (typeof window.BrasaAccountApiFetch === "function") {
            return window.BrasaAccountApiFetch(url, options);
        }

        const sep = url.includes("?") ? "&" : "?";
        const localizedUrl = url.includes("lang=") ? url : `${url}${sep}lang=${encodeURIComponent(getApiLang())}`;
        const response = await fetch(localizedUrl, {
            ...options,
            headers: {
                "Accept": "application/json",
                ...(options.body ? { "Content-Type": "application/json" } : {}),
                ...(options.headers || {})
            }
        });

        const contentType = response.headers.get("content-type") || "";
        const payload = contentType.includes("json") ? await response.json() : await response.text();
        if (!response.ok) {
            const err = new Error(extractApiErrorMessage(payload));
            err.status = response.status;
            err.payload = payload;
            throw err;
        }
        return payload;
    }

    function escapeHtml(value) {
        return String(value ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function sanitizeUrl(url, fallback = "") {
        const raw = String(url ?? "").trim();
        if (!raw) return fallback;
        if (raw.startsWith("/") && !raw.startsWith("//")) return raw;
        if (/^https?:\/\//i.test(raw)) return raw;
        return fallback;
    }

    function syncLangUiControls() {
        document.querySelectorAll("[data-lang-current]").forEach((el) => {
            el.textContent = currentLang.toUpperCase();
        });

        document.querySelectorAll("[data-set-lang]").forEach((btn) => {
            const isMatch = btn.dataset.setLang === currentLang;
            btn.classList.toggle("active", isMatch);
            if (btn.getAttribute("role") === "option") {
                btn.setAttribute("aria-selected", isMatch ? "true" : "false");
            }
        });
    }

    function applyTranslations() {
        document.documentElement.lang = currentLang;
        document.body.dataset.lang = currentLang;

        syncLangUiControls();

        document.querySelectorAll("[data-i18n]").forEach((el) => {
            const val = t(el.dataset.i18n);
            if (typeof val === "string") {
                el.textContent = val;
            }
        });

        document.querySelectorAll("[data-i18n-placeholder]").forEach((el) => {
            const val = t(el.dataset.i18nPlaceholder);
            if (typeof val === "string") {
                el.placeholder = val;
            }
        });

        document.querySelectorAll("[data-i18n-aria-label]").forEach((el) => {
            const val = t(el.dataset.i18nAriaLabel);
            if (typeof val === "string") {
                el.setAttribute("aria-label", val);
            }
        });

        document.querySelectorAll("[data-i18n-title]").forEach((el) => {
            const val = t(el.dataset.i18nTitle);
            if (typeof val === "string") {
                el.setAttribute("title", val);
            }
        });

        renderMarquee();
        renderCounterCourses();
        renderHeroDish(activeHeroDishKey);
    }

    function renderMarquee() {
        const track = document.querySelector("[data-marquee-track]");
        const items = t("marquee");
        if (!track || !Array.isArray(items)) return;
        const doubled = [...items, ...items];
        track.innerHTML = doubled.map((label) => `<span>${escapeHtml(label)}</span>`).join("");
    }

    function renderHeroDish(dishKey) {
        activeHeroDishKey = dishKey;
        const dishes = t("hero.dishes");
        const dish = dishes && dishes[dishKey];
        if (!dish) return;

        document.querySelectorAll("[data-hero-dish-tab]").forEach((tab) => {
            const isActive = tab.dataset.heroDishTab === dishKey;
            tab.classList.toggle("active", isActive);
            tab.setAttribute("aria-selected", isActive ? "true" : "false");
            if (isActive) {
                const img = document.getElementById("hero-plate-fallback");
                if (img && tab.dataset.unsplashId) {
                    img.src = `https://images.unsplash.com/photo-${tab.dataset.unsplashId}?w=900&h=900&q=82&auto=format&fit=crop`;
                    img.alt = dish.name;
                }
            }
        });

        const tagEl = document.querySelector("[data-hero-dish-tag]");
        const nameEl = document.querySelector("[data-hero-dish-name]");
        const descEl = document.querySelector("[data-hero-dish-desc]");
        const priceEl = document.querySelector("[data-hero-dish-price]");

        if (tagEl) tagEl.textContent = dish.tag;
        if (nameEl) nameEl.textContent = dish.name;
        if (descEl) descEl.textContent = dish.desc;
        if (priceEl) priceEl.textContent = dish.price;

        window.dispatchEvent(new CustomEvent("brasa:heroDishChanged", { detail: { key: dishKey } }));
    }

    function renderCounterCourses() {
        const list = document.querySelector("[data-counter-courses]");
        const courses = t("counter.courses");
        if (!list || !Array.isArray(courses)) return;

        list.innerHTML = courses.map((c) => `
            <div class="course-row">
                <span class="course-num">${escapeHtml(c.num)}</span>
                <div>
                    <div style="font-weight:700;">${escapeHtml(c.name)}</div>
                    <div style="font-size:0.86rem;color:var(--light-muted);">${escapeHtml(c.note)}</div>
                </div>
            </div>
        `).join("");
    }

    async function loadAbout() {
        try {
            const about = await apiFetch("/api/about");
            const ruSeed = currentLang === "ru" &&
                typeof about?.title === "string" &&
                about.title.trim().toLowerCase() === "born around live oak embers"
                ? t("aboutSeeded")
                : null;
            const localizedAbout = (ruSeed && typeof ruSeed === "object")
                ? {
                    ...about,
                    title: ruSeed.title || about.title,
                    subtitle: ruSeed.subtitle || about.subtitle,
                    philosophy: ruSeed.philosophy || about.philosophy,
                    chefRole: ruSeed.chefRole || about.chefRole,
                    chefQuote: ruSeed.chefQuote || about.chefQuote,
                    storyParagraph1: ruSeed.storyParagraph1 || about.storyParagraph1,
                    storyParagraph2: ruSeed.storyParagraph2 || about.storyParagraph2,
                    storyParagraph3: ruSeed.storyParagraph3 || about.storyParagraph3,
                    stats: Array.isArray(about.stats)
                        ? about.stats.map((st, idx) => ({
                            ...st,
                            label: ruSeed.stats?.[idx]?.label || st.label,
                            unit: ruSeed.stats?.[idx]?.unit || st.unit
                        }))
                        : about.stats
                }
                : about;

            const setText = (sel, txt) => {
                const el = document.querySelector(sel);
                if (el && txt != null) el.textContent = txt;
            };

            setText("[data-about-title]", localizedAbout.title);
            setText("[data-about-subtitle]", localizedAbout.subtitle || "");
            setText("[data-about-philosophy]", localizedAbout.philosophy);
            setText("[data-about-chef-name]", localizedAbout.chefName);
            setText("[data-about-chef-role]", localizedAbout.chefRole);
            setText("[data-about-chef-quote]", localizedAbout.chefQuote);

            const paragraphsEl = document.querySelector("[data-about-paragraphs]");
            if (paragraphsEl) {
                paragraphsEl.innerHTML = [localizedAbout.storyParagraph1, localizedAbout.storyParagraph2, localizedAbout.storyParagraph3]
                    .filter(Boolean)
                    .map((p) => `<p>${escapeHtml(p)}</p>`)
                    .join("");
            }

            const setImg = (sel, url) => {
                const el = document.querySelector(sel);
                const safe = sanitizeUrl(url);
                if (el && safe) el.src = safe;
            };
            setImg("[data-about-primary-img]", localizedAbout.primaryImageUrl);
            setImg("[data-about-secondary-img]", localizedAbout.secondaryImageUrl);
            setImg("[data-about-chef-img]", localizedAbout.chefImageUrl);

            const statsEl = document.querySelector("[data-about-stats]");
            if (statsEl && Array.isArray(localizedAbout.stats)) {
                statsEl.innerHTML = localizedAbout.stats.map((st) => `
                    <div class="about-stat-card">
                        <div class="about-stat-val">${escapeHtml(st.value)}</div>
                        <div style="font-weight:600;">${escapeHtml(st.label)}</div>
                        ${st.unit ? `<div style="font-size:0.8rem;color:var(--text-paper-muted);">${escapeHtml(st.unit)}</div>` : ""}
                    </div>
                `).join("");
            }
        } catch (err) {
            console.warn("About load failed:", err);
        }
    }

    function starSvg(filled) {
        return `<svg class="star-svg-xs ${filled ? "filled" : ""}" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 2.5l2.9 5.9 6.5.9-4.7 4.6 1.1 6.5L12 17.3l-5.8 3.1 1.1-6.5L2.6 9.3l6.5-.9L12 2.5z" /></svg>`;
    }

    const AZ_SHORT_MONTHS = ["yan", "fev", "mar", "apr", "may", "iyn", "iyl", "avq", "sen", "okt", "noy", "dek"];
    const RU_SHORT_MONTHS = ["янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек"];

    function formatDisplayDate(input, includeTime = false) {
        if (!input) return "";
        try {
            const parsed = typeof input === "string" && input.length === 10
                ? new Date(`${input}T00:00:00`)
                : new Date(input);
            if (Number.isNaN(parsed.getTime())) return String(input);

            const isAz = currentLang === "az";
            const isRu = currentLang === "ru";
            const locale = isAz ? "az-AZ" : isRu ? "ru-RU" : "en-US";
            const monthRaw = new Intl.DateTimeFormat(locale, { month: "short" }).format(parsed);

            if ((isAz || isRu) && (/^M\d{1,2}$/i.test(monthRaw) || /^(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)$/i.test(monthRaw))) {
                const shortMonth = isRu ? RU_SHORT_MONTHS[parsed.getMonth()] : AZ_SHORT_MONTHS[parsed.getMonth()];
                const datePart = `${parsed.getDate()} ${shortMonth} ${parsed.getFullYear()}`;
                if (!includeTime) return datePart;
                const timePart = new Intl.DateTimeFormat(locale, {
                    hour: "2-digit",
                    minute: "2-digit",
                    hour12: false
                }).format(parsed);
                return `${datePart}, ${timePart}`;
            }

            const opts = includeTime
                ? { year: "numeric", month: "short", day: "numeric", hour: "2-digit", minute: "2-digit", hour12: currentLang === "en" }
                : { year: "numeric", month: "short", day: "numeric" };
            return new Intl.DateTimeFormat(locale, opts).format(parsed);
        } catch {
            return String(input);
        }
    }

    async function loadReviews() {
        try {
            const query = activeReviewFilter ? `/api/reviews?rating=${activeReviewFilter}` : "/api/reviews";
            const data = await apiFetch(query);

            const avgEl = document.querySelector("[data-reviews-avg]");
            const countEl = document.querySelector("[data-reviews-count]");
            const distEl = document.querySelector("[data-reviews-dist]");
            const listEl = document.querySelector("[data-reviews-list]");

            if (avgEl) avgEl.textContent = Number(data.summary.averageRating || 0).toFixed(1);
            if (countEl) countEl.textContent = String(data.summary.totalCount || 0);

            if (distEl && Array.isArray(data.summary.distribution)) {
                distEl.innerHTML = data.summary.distribution.map((b) => `
                    <div class="dist-row">
                        <span style="display:inline-flex;align-items:center;gap:0.2rem;">${b.stars} ${starSvg(true)}</span>
                        <div class="dist-track"><div class="dist-fill" style="width:${b.percentage}%"></div></div>
                        <span style="text-align:right;color:var(--text-paper-muted);">${b.count}</span>
                    </div>
                `).join("");
            }

            if (listEl) {
                const accountApi = window.BrasaAccount || null;
                const currentUser = accountApi?.getUser?.() || null;
                const isStaff = Boolean(currentUser && (currentUser.role === "Admin" || currentUser.role === "SuperAdmin"));
                const ownership = accountApi?.getOwnershipSets?.() || { reviewIds: new Set(), replyIds: new Set() };

                listEl.innerHTML = (data.items || []).map((r) => {
                    const stars = Array.from({ length: 5 }, (_, idx) => starSvg(idx < r.rating)).join("");
                    const replies = Array.isArray(r.replies) ? r.replies : [];
                    const isOwnReview = ownership.reviewIds?.has?.(r.id);

                    const repliesHtml = replies.length > 0 ? `
                        <div class="review-replies-list">
                            ${replies.map((rep) => {
                                const canDelete = Boolean(
                                    currentUser && (isStaff || isOwnReview || ownership.replyIds?.has?.(rep.id))
                                );
                                return `
                                    <div class="review-reply-item ${rep.isOfficial ? "official" : ""}" data-reply-id="${rep.id}">
                                        <div class="review-reply-head">
                                            <span class="review-reply-author">
                                                <strong>${escapeHtml(rep.authorName)}</strong>
                                                ${rep.isOfficial ? `<span class="review-official-badge">${escapeHtml(t("reviews.officialBadge"))}</span>` : ""}
                                            </span>
                                            ${canDelete ? `
                                                <button type="button" class="review-reply-del" data-delete-public-reply="${rep.id}">
                                                    ${escapeHtml(t("reviews.deleteReplyBtn"))}
                                                </button>
                                            ` : ""}
                                        </div>
                                        <p class="review-reply-body">${escapeHtml(rep.body)}</p>
                                    </div>
                                `;
                            }).join("")}
                        </div>
                    ` : "";

                    return `
                        <article class="review-card" data-review-id="${r.id}">
                            <div style="display:flex;justify-content:space-between;align-items:center;gap:0.5rem;">
                                <strong>${escapeHtml(r.authorName)}</strong>
                                <span class="rating-stars-inline">${stars}</span>
                            </div>
                            <p style="margin:0;font-size:0.92rem;color:var(--text-paper);">${escapeHtml(r.comment)}</p>
                            <div class="review-card-meta-row">
                                <span style="font-size:0.78rem;color:var(--text-paper-muted);">${escapeHtml(formatDisplayDate(r.visitDate))}</span>
                                ${currentUser ? `
                                    <button type="button" class="review-reply-toggle" data-toggle-public-reply="${r.id}">
                                        ${escapeHtml(t("reviews.replyBtn"))}
                                    </button>
                                ` : `
                                    <button type="button" class="review-reply-toggle muted" data-login-to-reply>
                                        ${escapeHtml(t("reviews.signInToReply"))}
                                    </button>
                                `}
                            </div>
                            ${repliesHtml}
                            ${currentUser ? `
                                <form class="public-reply-form" data-public-reply-form="${r.id}" hidden novalidate>
                                    <textarea name="body" rows="2" class="paper-input public-reply-input" required maxlength="500"
                                              placeholder="${escapeHtml(t("reviews.replyPlaceholder"))}"></textarea>
                                    <div class="public-reply-actions">
                                        <button type="button" class="btn btn-outline-paper btn-sm" data-cancel-public-reply>${escapeHtml(t("account.cancelBtn"))}</button>
                                        <button type="submit" class="btn btn-fire btn-sm" data-submit-public-reply>${escapeHtml(t("reviews.replySendBtn"))}</button>
                                    </div>
                                    <div class="public-reply-feedback" data-reply-feedback aria-live="polite"></div>
                                </form>
                            ` : ""}
                        </article>
                    `;
                }).join("");

                listEl.querySelectorAll("[data-login-to-reply]").forEach((btn) => {
                    btn.addEventListener("click", () => {
                        window.BrasaAccount?.openSignIn?.();
                    });
                });

                listEl.querySelectorAll("[data-toggle-public-reply]").forEach((btn) => {
                    btn.addEventListener("click", () => {
                        const reviewId = btn.dataset.togglePublicReply;
                        const form = listEl.querySelector(`[data-public-reply-form="${reviewId}"]`);
                        if (!form) return;
                        const willShow = form.hasAttribute("hidden");
                        if (willShow) {
                            form.removeAttribute("hidden");
                            form.querySelector("textarea")?.focus();
                        } else {
                            form.setAttribute("hidden", "");
                        }
                    });
                });

                listEl.querySelectorAll("[data-cancel-public-reply]").forEach((btn) => {
                    btn.addEventListener("click", () => {
                        const form = btn.closest("[data-public-reply-form]");
                        if (form) {
                            form.reset();
                            form.setAttribute("hidden", "");
                        }
                    });
                });

                listEl.querySelectorAll("[data-public-reply-form]").forEach((form) => {
                    form.addEventListener("submit", async (e) => {
                        e.preventDefault();
                        const reviewId = Number(form.dataset.publicReplyForm);
                        const textarea = form.querySelector("textarea[name='body']");
                        const fb = form.querySelector("[data-reply-feedback]");
                        const submitBtn = form.querySelector("[data-submit-public-reply]");
                        const body = (textarea?.value || "").trim();

                        if (fb) {
                            fb.className = "public-reply-feedback";
                            fb.textContent = "";
                        }

                        if (!body || body.length > 500) {
                            if (fb) {
                                fb.className = "public-reply-feedback err";
                                fb.textContent = t("reviews.replyValidation");
                            }
                            return;
                        }

                        if (submitBtn) submitBtn.disabled = true;
                        try {
                            const created = await apiFetch(`/api/reviews/${reviewId}/replies`, {
                                method: "POST",
                                body: JSON.stringify({ body })
                            });
                            window.BrasaAccount?.registerCreatedReply?.(created);
                            form.reset();
                            form.setAttribute("hidden", "");
                            const pendingMsg = created?.status === "Approved"
                                ? t("reviews.replyPublished")
                                : t("reviews.replyPending");
                            if (typeof window.BrasaCart?.showToast === "function") {
                                window.BrasaCart.showToast(pendingMsg);
                            }
                            await loadReviews();
                        } catch (err) {
                            if (fb) {
                                fb.className = "public-reply-feedback err";
                                fb.textContent = err.message || t("common.errorGeneric");
                            }
                        } finally {
                            if (submitBtn) submitBtn.disabled = false;
                        }
                    });
                });

                listEl.querySelectorAll("[data-delete-public-reply]").forEach((btn) => {
                    btn.addEventListener("click", async () => {
                        const replyId = Number(btn.dataset.deletePublicReply);
                        btn.disabled = true;
                        try {
                            await apiFetch(`/api/reviews/replies/${replyId}`, {
                                method: "DELETE"
                            });
                            window.BrasaAccount?.unregisterReply?.(replyId);
                            if (typeof window.BrasaCart?.showToast === "function") {
                                window.BrasaCart.showToast(t("reviews.replyDeleted"));
                            }
                            await loadReviews();
                        } catch (err) {
                            btn.disabled = false;
                            if (typeof window.BrasaCart?.showToast === "function") {
                                window.BrasaCart.showToast(err.message || t("common.errorGeneric"), true);
                            }
                        }
                    });
                });
            }
        } catch (err) {
            console.warn("Reviews load failed:", err);
        }
    }

    function buildContactMapPopupHtml(details) {
        const title = details?.brandName || "BRASA";
        const address = details?.address || "";
        const hours = details?.workingHours || "";
        const directionsUrl = details?.directionsUrl || "#";
        return `
            <div style="min-width:148px;max-width:196px;">
                <div style="font-family:var(--font-display);font-weight:700;font-size:0.96rem;color:#ff6a1f;margin-bottom:2px;">
                    ${escapeHtml(title)}
                </div>
                ${address ? `<div style="font-weight:600;margin-bottom:4px;color:#f7eee3;font-size:0.78rem;">${escapeHtml(address)}</div>` : ""}
                ${hours ? `<div style="font-size:0.72rem;color:rgba(247,238,227,0.74);margin-bottom:6px;">${escapeHtml(hours)}</div>` : ""}
                <a href="${escapeHtml(directionsUrl)}" target="_blank" rel="noopener"
                   style="display:inline-flex;align-items:center;gap:4px;font-size:0.74rem;font-weight:700;color:#ff9b66;text-decoration:underline;">
                    ${escapeHtml(t("contact.directionsBtn"))}
                </a>
            </div>
        `;
    }

    function initOrUpdateContactMap(details = null) {
        const mapEl = document.getElementById("brasa-contact-map");
        if (!mapEl) return;

        const latRaw = Number(details?.latitude ?? mapEl.dataset.lat ?? 40.37767);
        const lngRaw = Number(details?.longitude ?? mapEl.dataset.lng ?? 49.89201);
        const zoomRaw = Number(details?.mapZoom ?? mapEl.dataset.zoom ?? 15);
        const lat = Number.isFinite(latRaw) ? latRaw : 40.37767;
        const lng = Number.isFinite(lngRaw) ? lngRaw : 49.89201;
        const zoom = Number.isFinite(zoomRaw) && zoomRaw >= 3 && zoomRaw <= 19 ? zoomRaw : 15;

        mapEl.dataset.lat = String(lat);
        mapEl.dataset.lng = String(lng);
        mapEl.dataset.zoom = String(zoom);

        const coordsEl = document.querySelector("[data-contact-map-coords]");
        if (coordsEl) {
            const ns = lat >= 0 ? "N" : "S";
            const ew = lng >= 0 ? "E" : "W";
            coordsEl.textContent = `${Math.abs(lat).toFixed(4)}° ${ns}, ${Math.abs(lng).toFixed(4)}° ${ew}`;
        }

        const osmUrl = `https://www.openstreetmap.org/?mlat=${lat}&mlon=${lng}#map=${zoom}/${lat}/${lng}`;
        const directionsUrl = `https://www.google.com/maps/dir/?api=1&destination=${lat},${lng}`;
        const mapElLink = document.querySelector("[data-contact-map-link]");
        if (mapElLink) mapElLink.href = osmUrl;
        const dirElLink = document.querySelector("[data-contact-directions-link]");
        if (dirElLink) dirElLink.href = directionsUrl;

        const mergedDetails = {
            brandName: details?.brandName || "BRASA",
            address: details?.address || document.querySelector("[data-contact-address]")?.textContent || "",
            workingHours: details?.workingHours || document.querySelector("[data-contact-hours]")?.textContent || "",
            directionsUrl
        };
        contactMapDetails = mergedDetails;
        const coordsChanged = !contactMapCoords ||
            Math.abs(contactMapCoords.lat - lat) > 1e-6 ||
            Math.abs(contactMapCoords.lng - lng) > 1e-6 ||
            contactMapCoords.zoom !== zoom;
        contactMapCoords = { lat, lng, zoom };

        if (typeof window.L === "undefined") {
            mapEl.innerHTML = `
                <div class="contact-map-fallback">
                    <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#ff6a1f" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                        <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"></path>
                        <circle cx="12" cy="10" r="3"></circle>
                    </svg>
                    <strong style="font-size:0.95rem;">${escapeHtml(mergedDetails.brandName)}</strong>
                    <span style="font-size:0.82rem;color:var(--light-muted);">${escapeHtml(mergedDetails.address)}</span>
                </div>
            `;
            return;
        }

        const popupHtml = buildContactMapPopupHtml(mergedDetails);
        if (!contactMap) {
            contactMap = window.L.map(mapEl, {
                center: [lat, lng],
                zoom,
                scrollWheelZoom: false,
                attributionControl: true
            });

            const primaryTiles = window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
                maxZoom: 19,
                attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>'
            });
            primaryTiles.on("tileerror", () => {
                if (contactMapTileFallbackApplied || !contactMap) return;
                contactMapTileFallbackApplied = true;
                contactMap.removeLayer(primaryTiles);
                window.L.tileLayer("https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}", {
                    maxZoom: 19,
                    attribution: '&copy; Esri &amp; OpenStreetMap contributors'
                }).addTo(contactMap);
            });
            primaryTiles.addTo(contactMap);

            const emberPin = window.L.divIcon({
                className: "brasa-map-pin-icon",
                html: '<div class="brasa-map-pin"><span class="brasa-map-pin-pulse"></span><span class="brasa-map-pin-core"></span></div>',
                iconSize: [34, 34],
                iconAnchor: [17, 30],
                popupAnchor: [0, -28]
            });

            contactMapMarker = window.L.marker([lat, lng], { icon: emberPin, title: mergedDetails.brandName })
                .addTo(contactMap)
                .bindPopup(popupHtml, { closeButton: true, maxWidth: 210, autoPanPadding: [14, 14] });

            if (!contactMapResizeObserver && typeof window.ResizeObserver !== "undefined") {
                contactMapResizeObserver = new window.ResizeObserver(() => {
                    contactMap?.invalidateSize({ animate: false });
                });
                contactMapResizeObserver.observe(mapEl);
            }
            window.setTimeout(() => contactMap?.invalidateSize({ animate: false }), 250);
        } else {
            if (coordsChanged) {
                contactMap.setView([lat, lng], zoom, { animate: false });
                contactMapMarker?.setLatLng([lat, lng]);
            }
            contactMapMarker?.setPopupContent(popupHtml);
        }

        const recenterBtn = document.querySelector("[data-contact-map-recenter]");
        if (recenterBtn && recenterBtn.dataset.wired !== "1") {
            recenterBtn.dataset.wired = "1";
            recenterBtn.addEventListener("click", () => {
                if (!contactMapCoords) return;
                contactMap?.setView([contactMapCoords.lat, contactMapCoords.lng], contactMapCoords.zoom, { animate: false });
                contactMapMarker?.openPopup();
            });
        }
    }

    async function loadContactInfo() {
        try {
            const info = await apiFetch("/api/contact/info");
            const ruSeed = currentLang === "ru" ? t("contactSeeded") : null;
            const localizedAddress = (ruSeed && typeof info.address === "string" && info.address.includes("Foundry Timber Arcade"))
                ? (ruSeed.address || info.address)
                : info.address;
            const localizedHours = (ruSeed && typeof info.workingHours === "string" && info.workingHours.includes("Open daily"))
                ? (ruSeed.workingHours || info.workingHours)
                : info.workingHours;
            const localizedOpenLabel = (ruSeed && ruSeed.openNow)
                ? (info.isOpenNow ? ruSeed.openNow : ruSeed.closedNow)
                : info.openStatusLabel;
            const localizedTagline = (ruSeed && typeof info.tagline === "string" && info.tagline.includes("Oak embers"))
                ? (ruSeed.tagline || info.tagline)
                : info.tagline;

            const setText = (sel, txt) => {
                const el = document.querySelector(sel);
                if (el && txt != null) el.textContent = txt;
            };

            setText("[data-contact-address]", localizedAddress);
            setText("[data-contact-hours]", localizedHours);
            setText("[data-contact-open-label]", localizedOpenLabel);
            setText("[data-footer-open-label]", localizedOpenLabel);
            setText("[data-footer-hours]", localizedHours);
            if (localizedTagline) setText("[data-footer-tagline]", localizedTagline);

            const phoneEl = document.querySelector("[data-contact-phone]");
            if (phoneEl) {
                phoneEl.href = `tel:${info.phone.replace(/\s+/g, "")}`;
                phoneEl.innerHTML = `<strong>${escapeHtml(info.phone)}</strong>`;
            }

            const emailEl = document.querySelector("[data-contact-email]");
            if (emailEl) {
                emailEl.href = `mailto:${info.email}`;
                emailEl.innerHTML = `<strong>${escapeHtml(info.email)}</strong>`;
            }

            initOrUpdateContactMap({
                brandName: info.brandName || "BRASA",
                address: localizedAddress,
                workingHours: localizedHours,
                latitude: info.latitude,
                longitude: info.longitude,
                mapZoom: info.mapZoom
            });

            document.querySelectorAll("[data-contact-open-dot], [data-footer-open-dot]").forEach((dot) => {
                dot.classList.toggle("closed", !info.isOpenNow);
            });
        } catch (err) {
            console.warn("Contact info load failed:", err);
        }
    }

    function wireForms() {
        // Review rating star picker
        const starInput = document.getElementById("review-rating-value");
        document.querySelectorAll("[data-star-picker] [data-star]").forEach((btn) => {
            btn.addEventListener("click", () => {
                const stars = Number(btn.dataset.star);
                if (starInput) starInput.value = String(stars);
                document.querySelectorAll("[data-star-picker] [data-star]").forEach((b) => {
                    b.classList.toggle("active", Number(b.dataset.star) <= stars);
                });
            });
        });

        document.querySelectorAll("[data-review-rating]").forEach((btn) => {
            btn.addEventListener("click", () => {
                activeReviewFilter = btn.dataset.reviewRating || "";
                loadReviews();
            });
        });

        const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        const nowLocal = new Date();
        const todayIso = `${nowLocal.getFullYear()}-${String(nowLocal.getMonth() + 1).padStart(2, "0")}-${String(nowLocal.getDate()).padStart(2, "0")}`;
        const visitDateInput = document.getElementById("review-visit-date");
        if (visitDateInput) visitDateInput.max = todayIso;

        const reviewForm = document.getElementById("review-form");
        if (reviewForm) {
            reviewForm.addEventListener("submit", async (e) => {
                e.preventDefault();
                if (reviewSubmitting) return;

                const fb = document.getElementById("review-feedback");
                const btn = reviewForm.querySelector("button[type='submit']");
                fb.className = "";
                fb.textContent = "";

                const currentUser = window.BrasaAccount?.getUser?.() || null;
                const isCustomer = currentUser?.role === "Customer";
                const authorName = isCustomer
                    ? (currentUser.fullName || reviewForm.authorName.value.trim())
                    : reviewForm.authorName.value.trim();
                const rating = Number(reviewForm.rating.value || 5);
                const visitDate = reviewForm.visitDate.value || null;
                const comment = reviewForm.comment.value.trim();

                if (!isCustomer && authorName.length < 2) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("reviews.validationName");
                    return;
                }
                if (rating < 1 || rating > 5) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("reviews.validationRating");
                    return;
                }
                if (visitDate && visitDate > todayIso) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("reviews.validationVisitFuture");
                    return;
                }
                const minChars = isCustomer ? 10 : 5;
                if (comment.length < minChars) {
                    fb.className = "form-feedback err";
                    fb.textContent = isCustomer ? t("account.revCommentValidation") : t("reviews.validationComment");
                    return;
                }

                reviewSubmitting = true;
                btn.disabled = true;
                btn.textContent = t("reviews.submitting");

                try {
                    if (isCustomer) {
                        const created = await apiFetch("/api/me/reviews", {
                            method: "POST",
                            body: JSON.stringify({ rating, visitDate, comment })
                        });
                        fb.className = "form-feedback ok";
                        fb.textContent = t("account.revSavedToast");
                        reviewForm.comment.value = "";
                        reviewForm.visitDate.value = "";
                        window.BrasaAccount?.registerCreatedReview?.(created);
                        bus.emit("brasa:reviewChanged", { review: created });
                        await loadReviews();
                    } else {
                        await apiFetch("/api/reviews", {
                            method: "POST",
                            body: JSON.stringify({ authorName, rating, visitDate, comment })
                        });
                        fb.className = "form-feedback ok";
                        fb.textContent = t("reviews.success");
                        reviewForm.reset();
                    }

                    if (starInput) starInput.value = "5";
                    document.querySelectorAll("[data-star-picker] [data-star]").forEach((b) => b.classList.add("active"));
                } catch (err) {
                    fb.className = "form-feedback err";
                    fb.textContent = err.message;
                } finally {
                    reviewSubmitting = false;
                    btn.disabled = false;
                    btn.textContent = t("reviews.submitBtn");
                }
            });
        }

        const contactForm = document.getElementById("contact-form");
        if (contactForm) {
            contactForm.addEventListener("submit", async (e) => {
                e.preventDefault();
                const fb = document.getElementById("contact-feedback");
                const btn = contactForm.querySelector("button[type='submit']");
                fb.className = "";
                fb.textContent = "";

                const name = contactForm.name.value.trim();
                const contact = contactForm.contact.value.trim();
                const subject = contactForm.subject.value.trim();
                const message = contactForm.message.value.trim();

                if (name.length < 2) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("contact.validationName");
                    return;
                }
                if (contact.length < 5) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("contact.validationContact");
                    return;
                }
                if (subject.length < 3) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("contact.validationSubject");
                    return;
                }
                if (message.length < 10) {
                    fb.className = "form-feedback err";
                    fb.textContent = t("contact.validationMessage");
                    return;
                }

                btn.disabled = true;
                btn.textContent = t("contact.sending");

                try {
                    const res = await apiFetch("/api/contact", {
                        method: "POST",
                        body: JSON.stringify({
                            name,
                            contact,
                            subject,
                            message,
                            website: contactForm.website.value
                        })
                    });
                    fb.className = "form-feedback ok";
                    fb.textContent = res.confirmationMessage || t("contact.success");
                    contactForm.reset();
                } catch (err) {
                    fb.className = "form-feedback err";
                    fb.textContent = err.message;
                } finally {
                    btn.disabled = false;
                    btn.textContent = t("contact.sendBtn");
                }
            });
        }

        const newsForm = document.getElementById("newsletter-form");
        if (newsForm) {
            newsForm.addEventListener("submit", async (e) => {
                e.preventDefault();
                const fb = document.getElementById("newsletter-feedback");
                const btn = newsForm.querySelector("button[type='submit']");
                fb.style.color = "";
                fb.textContent = "";

                const email = newsForm.email.value.trim();
                if (!emailRegex.test(email)) {
                    fb.style.color = "#fca5a5";
                    fb.textContent = t("footer.validationEmail");
                    return;
                }

                btn.disabled = true;
                btn.textContent = t("footer.subscribing");

                try {
                    const res = await apiFetch("/api/newsletter/subscribe", {
                        method: "POST",
                        body: JSON.stringify({ email })
                    });
                    fb.style.color = "#86efac";
                    const codePart = res.freeDessertCode ? ` (${res.freeDessertCode})` : "";
                    fb.textContent = `${res.message}${codePart}`;
                    if (!res.alreadySubscribed) newsForm.reset();
                } catch (err) {
                    fb.style.color = "#fca5a5";
                    fb.textContent = err.message;
                } finally {
                    btn.disabled = false;
                    btn.textContent = t("footer.subscribeBtn");
                }
            });
        }
    }

    function closeMobileNavMenu() {
        const header = document.querySelector("[data-site-header], .site-header");
        const drawer = document.querySelector("[data-nav-drawer]");
        const toggle = document.querySelector("[data-nav-toggle]");
        if (!header && !drawer) return;
        header?.classList.remove("nav-menu-open");
        drawer?.classList.remove("open");
        toggle?.classList.remove("is-open");
        toggle?.setAttribute("aria-expanded", "false");
        overlays.close("navMenu");
    }

    function openMobileNavMenu() {
        const header = document.querySelector("[data-site-header], .site-header");
        const drawer = document.querySelector("[data-nav-drawer]");
        const toggle = document.querySelector("[data-nav-toggle]");
        if (!drawer || !toggle) return;

        header?.classList.add("nav-menu-open");
        drawer.classList.add("open");
        toggle.classList.add("is-open");
        toggle.setAttribute("aria-expanded", "true");

        overlays.open("navMenu", {
            element: drawer,
            lockScroll: true,
            onEscape: () => {
                closeMobileNavMenu();
                toggle.focus();
            }
        });

        window.requestAnimationFrame(() => {
            drawer.querySelector("a")?.focus();
        });
    }

    function wireNavigationAndInteractions() {
        const header = document.querySelector("[data-site-header], .site-header");
        const drawer = document.querySelector("[data-nav-drawer]");
        const toggle = document.querySelector("[data-nav-toggle]");
        if (drawer && toggle) {
            toggle.addEventListener("click", (e) => {
                e.stopPropagation();
                if (drawer.classList.contains("open")) {
                    closeMobileNavMenu();
                } else {
                    openMobileNavMenu();
                }
            });

            drawer.querySelectorAll("a").forEach((a) => {
                a.addEventListener("click", closeMobileNavMenu);
            });

            drawer.addEventListener("keydown", (e) => {
                if (e.key !== "Tab" || !drawer.classList.contains("open")) return;
                if (!overlays.isTopmost("navMenu")) return;
                const focusables = [
                    ...drawer.querySelectorAll("a[href]:not([hidden])"),
                    toggle
                ].filter((el) => el.offsetParent !== null || el === document.activeElement);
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

            header?.querySelectorAll("[data-open-search], [data-open-cart], [data-account-trigger]")
                .forEach((ctrl) => {
                    ctrl.addEventListener("click", () => {
                        if (drawer.classList.contains("open")) {
                            closeMobileNavMenu();
                        }
                    });
                });

            const desktopMq = window.matchMedia("(min-width: 981px)");
            desktopMq.addEventListener("change", (ev) => {
                if (ev.matches && drawer.classList.contains("open")) {
                    closeMobileNavMenu();
                }
            });
        }

        const langDropdown = document.querySelector("[data-lang-dropdown]");
        const langTrigger = langDropdown?.querySelector("[data-lang-trigger]");
        const langMenu = langDropdown?.querySelector("[data-lang-menu]");
        let langCloseTimer = 0;

        function closeLangDropdown({ restoreFocus = false } = {}) {
            if (!langDropdown || !langMenu || !langTrigger) return;
            langTrigger.classList.remove("is-open");
            langTrigger.setAttribute("aria-expanded", "false");
            langMenu.classList.remove("open");
            overlays.close("langDropdown");
            if (langCloseTimer) {
                window.clearTimeout(langCloseTimer);
                langCloseTimer = 0;
            }
            if (!langMenu.hasAttribute("hidden")) {
                langCloseTimer = window.setTimeout(() => {
                    if (!langTrigger.classList.contains("is-open")) {
                        langMenu.setAttribute("hidden", "");
                    }
                    langCloseTimer = 0;
                }, 180);
            }
            if (restoreFocus) {
                langTrigger.focus();
            }
        }

        function openLangDropdown() {
            if (!langDropdown || !langMenu || !langTrigger) return;
            if (langCloseTimer) {
                window.clearTimeout(langCloseTimer);
                langCloseTimer = 0;
            }
            langMenu.removeAttribute("hidden");
            langTrigger.classList.add("is-open");
            langTrigger.setAttribute("aria-expanded", "true");
            window.requestAnimationFrame(() => {
                langMenu.classList.add("open");
                const activeOpt = langMenu.querySelector(".lang-dropdown-option.active")
                    || langMenu.querySelector(".lang-dropdown-option");
                activeOpt?.focus();
            });
            overlays.open("langDropdown", {
                element: langMenu,
                lockScroll: false,
                onEscape: () => closeLangDropdown({ restoreFocus: true })
            });
        }

        if (langDropdown && langTrigger && langMenu) {
            langTrigger.addEventListener("click", (e) => {
                e.stopPropagation();
                if (langTrigger.classList.contains("is-open")) {
                    closeLangDropdown();
                } else {
                    openLangDropdown();
                }
            });

            langMenu.addEventListener("keydown", (e) => {
                const opts = [...langMenu.querySelectorAll("[data-set-lang]")];
                if (opts.length === 0) return;
                const currentIdx = opts.indexOf(document.activeElement);
                if (e.key === "ArrowDown") {
                    e.preventDefault();
                    opts[(currentIdx + 1 + opts.length) % opts.length].focus();
                } else if (e.key === "ArrowUp") {
                    e.preventDefault();
                    opts[(currentIdx - 1 + opts.length) % opts.length].focus();
                } else if (e.key === "Home") {
                    e.preventDefault();
                    opts[0].focus();
                } else if (e.key === "End") {
                    e.preventDefault();
                    opts[opts.length - 1].focus();
                } else if (e.key === "Tab") {
                    closeLangDropdown();
                }
            });

            document.addEventListener("click", (e) => {
                if (langTrigger.classList.contains("is-open") && !langDropdown.contains(e.target)) {
                    closeLangDropdown();
                }
            });

            header?.querySelectorAll("[data-open-search], [data-open-cart], [data-account-trigger], [data-nav-toggle]")
                .forEach((ctrl) => {
                    ctrl.addEventListener("click", () => {
                        if (langTrigger.classList.contains("is-open")) {
                            closeLangDropdown();
                        }
                    });
                });
        }

        document.querySelectorAll("[data-set-lang]").forEach((btn) => {
            btn.addEventListener("click", () => {
                const targetLang = btn.dataset.setLang;
                closeLangDropdown({ restoreFocus: Boolean(langDropdown?.contains(btn)) });
                setLanguage(targetLang);
            });
        });

        document.querySelectorAll("[data-hero-dish-tab]").forEach((tab) => {
            tab.addEventListener("click", () => {
                if (window.BrasaHeroGL?.canSwitch && !window.BrasaHeroGL.canSwitch()) {
                    return;
                }
                renderHeroDish(tab.dataset.heroDishTab);
            });
        });
    }

    async function setLanguage(nextLang) {
        const normalized = normalizeLang(nextLang);
        if (normalized === currentLang) return;
        currentLang = normalized;
        localStorage.setItem(LANG_STORAGE_KEY, currentLang);
        document.cookie = `brasa_lang=${getApiLang(currentLang)}; path=/; max-age=31536000; SameSite=Lax`;

        const url = new URL(window.location.href);
        url.searchParams.set("lang", currentLang);
        window.history.replaceState({}, "", url.toString());

        applyTranslations();
        await Promise.all([loadAbout(), loadReviews(), loadContactInfo()]);
        bus.emit("brasa:lang", { lang: currentLang });
    }

    function syncReviewFormAuthState(user) {
        const reviewAuthor = document.getElementById("review-author");
        const reviewComment = document.getElementById("review-comment");
        const isCustomer = Boolean(user && user.role === "Customer");

        if (reviewAuthor) {
            if (isCustomer && user.fullName) {
                if (!reviewAuthor.value.trim() || autoFilledReviewAuthor) {
                    reviewAuthor.value = user.fullName;
                    autoFilledReviewAuthor = true;
                }
                reviewAuthor.readOnly = true;
            } else {
                reviewAuthor.readOnly = false;
                if (autoFilledReviewAuthor) {
                    reviewAuthor.value = "";
                    autoFilledReviewAuthor = false;
                }
            }
        }
        if (reviewComment) {
            reviewComment.minLength = isCustomer ? 10 : 5;
        }
    }

    window.BrasaApp = {
        getLang: () => currentLang,
        getApiLang: () => getApiLang(currentLang),
        setLang: setLanguage,
        t,
        apiFetch,
        formatMoney,
        formatDate: formatDisplayDate,
        escapeHtml,
        sanitizeUrl,
        reloadReviews: loadReviews,
        bus,
        overlays,
        closeMobileNav: closeMobileNavMenu
    };

    bus.on("brasa:auth", (e) => {
        loadReviews();
        syncReviewFormAuthState(e?.detail?.user || null);
    });

    document.addEventListener("DOMContentLoaded", () => {
        document.cookie = `brasa_lang=${getApiLang(currentLang)}; path=/; max-age=31536000; SameSite=Lax`;
        applyTranslations();
        wireNavigationAndInteractions();
        wireForms();
        initOrUpdateContactMap();
        loadAbout();
        loadReviews();
        loadContactInfo();
    });
})();
