// File: wwwroot/js/reservation.js
import { addGiftCardToCart, openCartDrawer, showToast } from "./cart.js";

const LAST_RESERVATION_KEY = "brasa_last_reservation_v1";
const ALL_TIME_SLOTS = [
    "12:30", "13:00", "13:30", "14:00",
    "18:00", "18:30", "19:00", "19:30", "20:00", "20:30", "21:00", "21:30"
];
const LUNCH_SLOTS = new Set(["12:30", "13:00", "13:30", "14:00"]);
const AREAS = ["MainHall", "Counter", "Terrace"];

const reserveState = {
    guests: 2,
    date: "",
    timeSlot: "19:00",
    area: "MainHall",
    selectedTableId: null,
    justSelectedTableId: null,
    tablesLayout: [],
    availability: null,
    dateChips: [],
    loading: true,
    isSubmitting: false,
    confirmed: null,
    editingCode: null,
    editingContact: null,
    form: {
        guestName: "",
        contact: "",
        occasion: "",
        requests: ""
    }
};

let initialized = false;
let availSeq = 0;
let stickySyncFrame = 0;
let autoFilledName = false;
let autoFilledContact = false;
let lastReservationAuthUserId = null;

function isMobileFloorPlan() {
    return window.matchMedia("(max-width: 699px)").matches;
}

function getFloorPlanMetrics(areaKey, isPrivate) {
    const compact = isMobileFloorPlan();
    if (!compact) {
        return {
            compact: false,
            viewBox: "0 0 1000 700",
            codeFont: 20,
            subFont: 19,
            kitchenFont: 15,
            zoneFont: 14,
            privateFont: 20,
            minHitSvg: 76,
            singleLineCounter: true
        };
    }

    const activeArea = isPrivate ? "MainHall" : areaKey;
    if (activeArea === "Counter") {
        return {
            compact: true,
            viewBox: "50 28 604 205",
            codeFont: 26,
            subFont: 26,
            kitchenFont: 26,
            zoneFont: 26,
            privateFont: 26,
            minHitSvg: 104,
            singleLineCounter: true
        };
    }

    if (activeArea === "Terrace") {
        return {
            compact: true,
            viewBox: "694 14 292 576",
            codeFont: 16,
            subFont: 14,
            kitchenFont: 15,
            zoneFont: 15,
            privateFont: 16,
            minHitSvg: 54,
            singleLineCounter: true
        };
    }

    return {
        compact: true,
        viewBox: "48 232 632 426",
        codeFont: 27,
        subFont: 27,
        kitchenFont: 26,
        zoneFont: 24,
        privateFont: 27,
        minHitSvg: 108,
        singleLineCounter: true
    };
}

function app() {
    return window.BrasaApp;
}

function t(path) {
    return app().t(path);
}

function getLang() {
    return app().getLang();
}

function esc(value) {
    return app().escapeHtml(value);
}

async function apiFetch(url, options) {
    return app().apiFetch(url, options);
}

function toLocalIsoDate(dateObj) {
    const y = dateObj.getFullYear();
    const m = String(dateObj.getMonth() + 1).padStart(2, "0");
    const d = String(dateObj.getDate()).padStart(2, "0");
    return `${y}-${m}-${d}`;
}

function localizeTableName(name, code = "") {
    const raw = String(name || "").trim();
    if (getLang() !== "ru" || !raw) return raw || code;
    return raw
        .replace(/^Counter\s+/i, "Стойка ")
        .replace(/^Table\s+/i, "Стол ")
        .replace(/^Terrace\s+/i, "Терраса ");
}

const AZ_SHORT_WEEKDAYS = ["B.", "B.E.", "Ç.A.", "Ç.", "C.A.", "C.", "Ş."];
const AZ_SHORT_MONTHS = ["yan", "fev", "mar", "apr", "may", "iyn", "iyl", "avq", "sen", "okt", "noy", "dek"];
const RU_SHORT_WEEKDAYS = ["ВС", "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ"];
const RU_SHORT_MONTHS = ["янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек"];

function buildFourteenDateChips() {
    const lang = getLang();
    const isAz = lang === "az";
    const isRu = lang === "ru";
    const locale = isAz ? "az-AZ" : isRu ? "ru-RU" : "en-US";
    const weekdayFmt = new Intl.DateTimeFormat(locale, { weekday: "short" });
    const monthFmt = new Intl.DateTimeFormat(locale, { month: "short" });
    const dayFmt = new Intl.DateTimeFormat(locale, { day: "numeric" });

    const base = new Date();
    base.setHours(0, 0, 0, 0);

    const chips = [];
    for (let offset = 0; offset < 14; offset += 1) {
        const dt = new Date(base);
        dt.setDate(base.getDate() + offset);
        const iso = toLocalIsoDate(dt);

        let topLabel;
        if (offset === 0) {
            topLabel = isAz ? "Bu gün" : isRu ? "Сегодня" : "Today";
        } else if (offset === 1) {
            topLabel = isAz ? "Sabah" : isRu ? "Завтра" : "Tmrw";
        } else {
            let rawWeekday = weekdayFmt.format(dt).replace(/\.$/, "");
            // Windows/Chromium minimal ICU often falls back to English/CLDR root ("Thu", "Fri", "E4")
            if (isAz && (/^(Sun|Mon|Tue|Wed|Thu|Fri|Sat)$/i.test(rawWeekday) || /^E\d$/i.test(rawWeekday))) {
                rawWeekday = AZ_SHORT_WEEKDAYS[dt.getDay()];
            } else if (isRu && (/^(Sun|Mon|Tue|Wed|Thu|Fri|Sat)$/i.test(rawWeekday) || /^E\d$/i.test(rawWeekday))) {
                rawWeekday = RU_SHORT_WEEKDAYS[dt.getDay()];
            }
            topLabel = rawWeekday.toLocaleUpperCase(locale);
        }

        let shortMonth = monthFmt.format(dt).replace(/\.$/, "");
        if (isAz && (/^M\d{1,2}$/i.test(shortMonth) || /^(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)$/i.test(shortMonth))) {
            shortMonth = AZ_SHORT_MONTHS[dt.getMonth()];
        } else if (isRu && (/^M\d{1,2}$/i.test(shortMonth) || /^(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)$/i.test(shortMonth))) {
            shortMonth = RU_SHORT_MONTHS[dt.getMonth()];
        }

        const dayLabel = `${dayFmt.format(dt)} ${shortMonth}`;
        chips.push({ iso, topLabel, dayLabel });
    }
    return chips;
}

function triggerShake(el) {
    if (!el) return;
    el.classList.remove("brasa-shake");
    window.requestAnimationFrame(() => {
        window.requestAnimationFrame(() => {
            el.classList.add("brasa-shake");
        });
    });
}

async function loadTablesGeometry() {
    try {
        const list = await apiFetch("/api/tables");
        if (Array.isArray(list)) {
            reserveState.tablesLayout = list;
        }
    } catch {
        // Availability endpoint also returns full table geometry as fallback
    }
}

async function loadAvailability(options = {}) {
    const { autoPick = true, allowTodayRollover = false } = options;
    const seq = ++availSeq;
    reserveState.loading = reserveState.availability === null;

    try {
        const qs = new URLSearchParams({
            date: reserveState.date,
            time: reserveState.timeSlot,
            guests: String(reserveState.guests),
            area: reserveState.area
        });
        const data = await apiFetch(`/api/availability?${qs.toString()}`);
        if (seq !== availSeq) return;

        // If today has zero open slots left late at night, auto-advance initial selection to tomorrow
        if (allowTodayRollover &&
            reserveState.dateChips.length > 1 &&
            reserveState.date === reserveState.dateChips[0].iso &&
            Array.isArray(data.availableTimeSlots) &&
            data.availableTimeSlots.length === 0) {
            reserveState.date = reserveState.dateChips[1].iso;
            await loadAvailability({ autoPick, allowTodayRollover: false });
            return;
        }

        // If selected time slot already passed today, snap to first open slot
        if (Array.isArray(data.availableTimeSlots) &&
            data.availableTimeSlots.length > 0 &&
            !data.availableTimeSlots.includes(reserveState.timeSlot)) {
            reserveState.timeSlot = data.availableTimeSlots[0];
            await loadAvailability({ autoPick, allowTodayRollover: false });
            return;
        }

        reserveState.availability = data;
        reserveState.loading = false;

        if (reserveState.guests >= 9 || data.isPrivateDining) {
            reserveState.selectedTableId = null;
        } else if (autoPick) {
            const currentValid = (data.tables || []).find(
                (tb) => tb.tableId === reserveState.selectedTableId &&
                       tb.isSelectable &&
                       tb.area === reserveState.area
            );
            if (!currentValid) {
                const areaMatch = (data.tables || []).find(
                    (tb) => tb.isSelectable && tb.area === reserveState.area
                );
                reserveState.selectedTableId = areaMatch ? areaMatch.tableId : (data.suggestedTableId ?? null);
            }
        }

        renderReservationModule();
    } catch (err) {
        if (seq !== availSeq) return;
        reserveState.loading = false;
        showToast(err.message || t("common.errorGeneric"), true);
        renderReservationModule();
    }
}

function getMergedTables() {
    const availList = reserveState.availability?.tables || [];
    const availById = new Map(availList.map((item) => [item.tableId, item]));
    const baseList = reserveState.tablesLayout.length > 0 ? reserveState.tablesLayout : availList;

    return baseList.map((base) => {
        const live = availById.get(base.tableId);
        return {
            tableId: base.tableId,
            code: base.code,
            name: localizeTableName(live?.name || base.name || base.code, base.code),
            area: live?.area || base.area,
            capacity: live?.capacity ?? base.capacity,
            floorPlanX: base.floorPlanX,
            floorPlanY: base.floorPlanY,
            floorPlanWidth: base.floorPlanWidth,
            floorPlanHeight: base.floorPlanHeight,
            shape: base.shape,
            availabilityStatus: live?.availabilityStatus || "Free",
            isSelectable: live ? Boolean(live.isSelectable) : true
        };
    });
}

function buildStoolsForCounter(x, y, w, h, statusFill, statusStroke) {
    const offsets = [0.16, 0.39, 0.61, 0.84];
    const cy = y + h + 13;
    return offsets.map((ratio) => {
        const cx = x + w * ratio;
        return `<circle cx="${cx.toFixed(1)}" cy="${cy}" r="9" fill="${statusFill}" stroke="${statusStroke}" stroke-width="1.5" />`;
    }).join("");
}

function buildChairsAroundTable(x, y, w, h, shape, capacity, fill, stroke, compact = false) {
    if (shape === "round") {
        const cx = x + w / 2;
        const cy = y + h / 2;
        const edgeX = compact ? Math.max(w - 6, 84) / 2 + 5 : Math.min(w, h) / 2 + 2;
        return `
            <circle cx="${(cx - edgeX).toFixed(1)}" cy="${cy}" r="6" fill="${fill}" stroke="${stroke}" stroke-width="1.4" />
            <circle cx="${(cx + edgeX).toFixed(1)}" cy="${cy}" r="6" fill="${fill}" stroke="${stroke}" stroke-width="1.4" />
        `;
    }

    // Rect tables (4, 6, or 8 seats)
    const nodes = [];
    if (h > w && capacity >= 8) {
        // Tall 8-seat table (T10)
        [0.2, 0.5, 0.8].forEach((ry) => {
            nodes.push(`<rect x="${x - 10}" y="${(y + h * ry - 7).toFixed(1)}" width="7" height="14" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1.2" />`);
            nodes.push(`<rect x="${x + w + 3}" y="${(y + h * ry - 7).toFixed(1)}" width="7" height="14" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1.2" />`);
        });
        nodes.push(`<rect x="${(x + w / 2 - 8).toFixed(1)}" y="${y - 10}" width="16" height="7" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1.2" />`);
        nodes.push(`<rect x="${(x + w / 2 - 8).toFixed(1)}" y="${y + h + 3}" width="16" height="7" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1.2" />`);
    } else {
        const perSide = capacity >= 6 ? 3 : 2;
        for (let i = 0; i < perSide; i += 1) {
            const ratio = (i + 0.5) / perSide;
            const cx = x + w * ratio - 8;
            nodes.push(`<rect x="${cx.toFixed(1)}" y="${y - 9}" width="16" height="6" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1.2" />`);
            nodes.push(`<rect x="${cx.toFixed(1)}" y="${y + h + 3}" width="16" height="6" rx="3" fill="${fill}" stroke="${stroke}" stroke-width="1.2" />`);
        }
    }
    return nodes.join("");
}

function buildPlantCluster(cx, cy, scale = 1) {
    return `
        <g transform="translate(${cx},${cy}) scale(${scale})" pointer-events="none">
            <circle cx="0" cy="0" r="17" fill="#1b261c" stroke="#4d7c52" stroke-width="1.5" opacity="0.92" />
            <ellipse cx="-6" cy="-5" rx="7" ry="3.5" transform="rotate(-35 -6 -5)" fill="#5b8e61" />
            <ellipse cx="6" cy="-4" rx="7" ry="3.5" transform="rotate(32 6 -4)" fill="#4d7c52" />
            <ellipse cx="0" cy="6" rx="7" ry="3.5" transform="rotate(88 0 6)" fill="#6a9f70" />
            <circle cx="0" cy="0" r="4" fill="#c4501a" />
        </g>
    `;
}

function renderFloorPlanSvg() {
    const tables = getMergedTables();
    const suggestedId = reserveState.availability?.suggestedTableId ?? null;
    const isPrivate = reserveState.guests >= 9 || Boolean(reserveState.availability?.isPrivateDining);
    const metrics = getFloorPlanMetrics(reserveState.area, isPrivate);

    const terracePlants = [
        buildPlantCluster(722, 92, 1),
        buildPlantCluster(952, 92, 0.95),
        buildPlantCluster(722, 345, 0.88),
        buildPlantCluster(954, 410, 0.92),
        buildPlantCluster(728, 616, 1.05),
        buildPlantCluster(838, 634, 0.88),
        buildPlantCluster(946, 618, 1.05)
    ].join("");

    const tablesMarkup = tables.map((tb) => {
        const isSelected = !isPrivate && reserveState.selectedTableId === tb.tableId;
        const isBest = !isPrivate && suggestedId === tb.tableId && tb.isSelectable;
        const status = tb.availabilityStatus;
        const dimmedArea = !isPrivate && tb.area !== reserveState.area;
        const justPopped = isSelected && reserveState.justSelectedTableId === tb.tableId;

        let fill = "rgba(247, 238, 227, 0.12)";
        let stroke = "rgba(247, 238, 227, 0.68)";
        let textColor = "#f7eee3";
        let stateClass = "is-unavailable";

        if (status === "Free") {
            stateClass = "is-free";
            if (isSelected) {
                fill = "rgba(255, 106, 31, 0.36)";
                stroke = "#ff6a1f";
                textColor = "#ffffff";
            } else if (isBest) {
                fill = "rgba(255, 106, 31, 0.2)";
                stroke = "#ff9b66";
            }
        } else if (status === "Booked") {
            fill = "rgba(239, 68, 68, 0.18)";
            stroke = "rgba(248, 113, 113, 0.72)";
        } else {
            fill = "rgba(247, 238, 227, 0.03)";
            stroke = "rgba(247, 238, 227, 0.24)";
        }

        const cx = tb.floorPlanX + tb.floorPlanWidth / 2;
        const cy = tb.floorPlanY + tb.floorPlanHeight / 2;
        const hitW = Math.max(tb.floorPlanWidth, metrics.minHitSvg);
        const hitH = Math.max(tb.floorPlanHeight, metrics.minHitSvg);
        const hitX = tb.code === "T10" ? tb.floorPlanX : cx - hitW / 2;
        const hitY = cy - hitH / 2;

        let shapeNode = "";
        let seatingDecor = "";

        if (tb.shape === "counter") {
            seatingDecor = buildStoolsForCounter(
                tb.floorPlanX, tb.floorPlanY, tb.floorPlanWidth, tb.floorPlanHeight, fill, stroke
            );
            shapeNode = `<rect x="${tb.floorPlanX}" y="${tb.floorPlanY}" width="${tb.floorPlanWidth}" height="${tb.floorPlanHeight}" rx="12" fill="${fill}" stroke="${stroke}" stroke-width="${isSelected ? 3 : 1.8}" />`;
        } else if (tb.shape === "round") {
            const roundWidth = Math.max(tb.floorPlanWidth - 6, 84);
            const roundHeight = tb.floorPlanHeight + 6;
            const roundRx = Math.min(roundWidth, roundHeight) / 2;
            const radius = Math.min(tb.floorPlanWidth, tb.floorPlanHeight) / 2 - 4;
            seatingDecor = buildChairsAroundTable(
                tb.floorPlanX, tb.floorPlanY, tb.floorPlanWidth, tb.floorPlanHeight, "round", tb.capacity, fill, stroke, metrics.compact
            );
            shapeNode = metrics.compact
                ? `<rect x="${(cx - roundWidth / 2).toFixed(1)}" y="${(cy - roundHeight / 2).toFixed(1)}" width="${roundWidth}" height="${roundHeight}" rx="${roundRx}" fill="${fill}" stroke="${stroke}" stroke-width="${isSelected ? 3 : 1.8}" />`
                : `<circle cx="${cx}" cy="${cy}" r="${radius}" fill="${fill}" stroke="${stroke}" stroke-width="${isSelected ? 3 : 1.8}" />`;
        } else {
            seatingDecor = buildChairsAroundTable(
                tb.floorPlanX, tb.floorPlanY, tb.floorPlanWidth, tb.floorPlanHeight, "rect", tb.capacity, fill, stroke
            );
            shapeNode = `<rect x="${tb.floorPlanX}" y="${tb.floorPlanY}" width="${tb.floorPlanWidth}" height="${tb.floorPlanHeight}" rx="10" fill="${fill}" stroke="${stroke}" stroke-width="${isSelected ? 3 : 1.8}" />`;
        }

        const seatsShort = `${tb.capacity}${esc(t("reserve.svgSeatsShort"))}`;
        const bookedShort = esc(t("reserve.svgBookedShort"));
        const subLabel = status === "Booked"
            ? (tb.floorPlanWidth <= 115 || metrics.compact ? bookedShort : `${seatsShort} · ${bookedShort}`)
            : seatsShort;

        const labelMarkup = tb.shape === "counter" && metrics.singleLineCounter
            ? `<text x="${cx}" y="${(cy + metrics.codeFont * 0.34).toFixed(1)}" text-anchor="middle" fill="${textColor}" font-size="${metrics.codeFont}" font-weight="700" font-family="Hanken Grotesk, sans-serif" pointer-events="none">
                    ${esc(tb.code)} · ${status === "Booked" ? bookedShort : seatsShort}
               </text>`
            : `<text x="${cx}" y="${(cy - metrics.codeFont * 0.16).toFixed(1)}" text-anchor="middle" fill="${textColor}" font-size="${metrics.codeFont}" font-weight="700" font-family="Hanken Grotesk, sans-serif" pointer-events="none">
                    ${esc(tb.code)}
               </text>
               <text x="${cx}" y="${(cy + metrics.subFont * 0.82).toFixed(1)}" text-anchor="middle" fill="rgba(247,238,227,0.82)" font-size="${metrics.subFont}" font-weight="600" font-family="Hanken Grotesk, sans-serif" pointer-events="none">
                    ${subLabel}
               </text>`;

        return `
            <g class="floor-table ${stateClass} ${isSelected ? "is-selected" : ""} ${justPopped ? "just-selected" : ""} ${dimmedArea ? "is-dimmed-area" : ""}"
               data-svg-table-id="${tb.tableId}"
               role="button"
               tabindex="${tb.isSelectable && !isPrivate ? "0" : "-1"}"
               aria-label="${esc(tb.code)} · ${esc(tb.name)} · ${tb.capacity} ${esc(t("reserve.seatsUnit"))} · ${esc(t(`reserve.tableStates.${status}`) || status)}">
                <rect class="floor-table-hit" x="${hitX.toFixed(1)}" y="${hitY.toFixed(1)}" width="${hitW.toFixed(1)}" height="${hitH.toFixed(1)}" rx="12" fill="transparent" />
                ${isSelected ? `<rect x="${tb.floorPlanX - 5}" y="${tb.floorPlanY - 5}" width="${tb.floorPlanWidth + 10}" height="${tb.floorPlanHeight + 10}" rx="14" fill="none" stroke="#ff6a1f" stroke-width="1.6" opacity="0.65" pointer-events="none" />` : ""}
                ${seatingDecor}
                ${shapeNode}
                ${labelMarkup}
                ${isBest && !isSelected ? `<circle cx="${tb.floorPlanX + tb.floorPlanWidth - 9}" cy="${tb.floorPlanY + 9}" r="5" fill="#ff6a1f" pointer-events="none" />` : ""}
            </g>
        `;
    }).join("");

    return `
        <svg viewBox="${metrics.viewBox}" class="floorplan-svg" role="img" aria-label="${esc(t("reserve.floorPlanTitle"))}">
            <defs>
                <linearGradient id="hearthFireGrad" x1="0%" y1="0%" x2="100%" y2="0%">
                    <stop offset="0%" stop-color="#c4501a" />
                    <stop offset="30%" stop-color="#ff6a1f" />
                    <stop offset="50%" stop-color="#ffad5c" />
                    <stop offset="72%" stop-color="#ff6a1f" />
                    <stop offset="100%" stop-color="#c4501a" />
                </linearGradient>
                <pattern id="terraceDeck" width="24" height="24" patternUnits="userSpaceOnUse">
                    <line x1="0" y1="0" x2="0" y2="24" stroke="rgba(247,238,227,0.06)" stroke-width="1" />
                </pattern>
            </defs>

            <!-- Architectural Room Bounds -->
            <rect x="24" y="20" width="656" height="656" rx="18" fill="#17110d" stroke="rgba(247,238,227,0.16)" stroke-width="1.5" />
            <rect x="702" y="20" width="276" height="656" rx="18" fill="#151b14" stroke="rgba(122,163,118,0.28)" stroke-width="1.5" />
            <rect x="702" y="20" width="276" height="656" rx="18" fill="url(#terraceDeck)" pointer-events="none" />

            <!-- Open Kitchen Hearth & Animated Fire Strip -->
            <rect x="52" y="34" width="600" height="82" rx="14" fill="#0c0907" stroke="rgba(255,106,31,0.45)" stroke-width="1.5" />
            <text x="352" y="62" text-anchor="middle" fill="#ff9b66" font-size="${metrics.kitchenFont}" font-weight="700" letter-spacing="1.6" font-family="Hanken Grotesk, sans-serif">
                ${esc(t("reserve.openKitchenLabel"))}
            </text>
            <rect class="hearth-fire-strip" x="82" y="76" width="540" height="18" rx="9" fill="url(#hearthFireGrad)" />
            <path class="hearth-fire-strip" d="M130 92 Q145 72 160 92 Q185 70 210 92 Q245 72 280 92 Q325 68 370 92 Q415 72 460 92 Q505 70 550 92" fill="none" stroke="#ffd8b0" stroke-width="1.8" opacity="0.7" />

            <!-- Zone Watermarks -->
            <text x="352" y="138" text-anchor="middle" fill="rgba(247,238,227,0.58)" font-size="${metrics.zoneFont}" font-weight="700" letter-spacing="1.4" font-family="Hanken Grotesk, sans-serif">
                ${esc(t("reserve.counterZoneLabel"))}
            </text>
            <line x1="56" y1="234" x2="648" y2="234" stroke="rgba(247,238,227,0.1)" stroke-dasharray="6 6" />
            <text x="352" y="255" text-anchor="middle" fill="rgba(247,238,227,0.52)" font-size="${metrics.zoneFont}" font-weight="700" letter-spacing="1.6" font-family="Hanken Grotesk, sans-serif">
                ${esc(t("reserve.mainHallZoneLabel"))}
            </text>
            <text x="840" y="54" text-anchor="middle" fill="rgba(167,211,164,0.78)" font-size="${metrics.zoneFont}" font-weight="700" letter-spacing="1.4" font-family="Hanken Grotesk, sans-serif">
                ${esc(t("reserve.terraceZoneLabel"))}
            </text>

            <!-- Terrace Greenery -->
            ${terracePlants}

            <!-- Interactive Tables -->
            ${tablesMarkup}

            ${isPrivate ? `
                <g pointer-events="none">
                    <rect x="52" y="254" width="622" height="396" rx="18" fill="rgba(255,106,31,0.14)" stroke="#ff6a1f" stroke-width="2" />
                    <rect x="130" y="416" width="468" height="68" rx="14" fill="rgba(12,9,7,0.92)" stroke="#ff6a1f" stroke-width="1.5" />
                    <text x="364" y="458" text-anchor="middle" fill="#ffad7a" font-size="${metrics.privateFont}" font-weight="700" font-family="Hanken Grotesk, sans-serif">
                        ${esc(t("reserve.privateRoomTitle"))}
                    </text>
                </g>
            ` : ""}
        </svg>
    `;
}

function renderConfirmationTicket(res) {
    const icsUrl = `/api/reservations/${encodeURIComponent(res.code)}/ics?lang=${encodeURIComponent(getLang())}`;
    const areaLabel = t(`reserve.areas.${res.area}`) || res.area;
    const locTableName = localizeTableName(res.tableName, res.tableCode);
    const tableDesc = res.isPrivateDining
        ? t("reserve.privateRoomTitle")
        : res.tableCode
            ? `${res.tableCode}${locTableName ? ` · ${locTableName}` : ""}`
            : areaLabel;
    const ticketNotice = getLang() === "ru"
        ? (res.isPrivateDining ? t("reserve.privateRoomHint") : t("reserve.confirmedToast"))
        : res.notice;

    return `
        <div class="reserve-ticket" data-confirmation-ticket>
            <div style="display:flex;justify-content:space-between;align-items:flex-start;flex-wrap:wrap;gap:1rem;">
                <div>
                    <div class="section-kicker" style="margin-bottom:0.25rem;">${esc(t("reserve.ticketKicker"))}</div>
                    <div class="reserve-ticket-code">${esc(res.code)}</div>
                </div>
                <span class="menu-badge menu-badge-fire">${esc(t(`reserve.statuses.${res.status}`) || res.status)}</span>
            </div>

            <p style="margin:0;color:var(--light);font-size:0.98rem;">${esc(ticketNotice)}</p>

            <div class="reserve-ticket-grid">
                <div>
                    <div class="reserve-ticket-label">${esc(t("reserve.ticketDateLabel"))}</div>
                    <strong>${esc(res.date)} · ${esc(res.formattedTimeSlot)}</strong>
                </div>
                <div>
                    <div class="reserve-ticket-label">${esc(t("reserve.ticketPartyLabel"))}</div>
                    <strong>${esc(res.guests)} ${esc(res.guests === 1 ? t("reserve.guestUnitSingular") : t("reserve.guestsUnit"))}</strong>
                </div>
                <div>
                    <div class="reserve-ticket-label">${esc(t("reserve.ticketAreaLabel"))}</div>
                    <strong>${esc(areaLabel)} · ${esc(tableDesc)}</strong>
                </div>
                <div>
                    <div class="reserve-ticket-label">${esc(t("reserve.ticketGuestLabel"))}</div>
                    <strong>${esc(res.guestName)}</strong>
                    <div style="font-size:0.82rem;color:var(--light-muted);">${esc(res.contact)}</div>
                </div>
                ${res.isCounterTasting ? `
                    <div>
                        <div class="reserve-ticket-label">${esc(t("reserve.ticketTastingLabel"))}</div>
                        <strong style="color:var(--fire);">${esc(res.formattedTastingPrice)}</strong>
                    </div>
                ` : ""}
            </div>

            <div class="reserve-ticket-actions">
                <a href="${esc(icsUrl)}"
                   download="brasa-${esc(res.code)}.ics"
                   class="btn btn-fire btn-sm"
                   data-download-ics>
                    ${esc(t("reserve.ticketDownloadIcs"))}
                </a>
                <button type="button" class="btn btn-outline-light btn-sm" data-change-booking>
                    ${esc(t("reserve.ticketChangeBtn"))}
                </button>
                <button type="button" class="btn btn-outline-light btn-sm" data-cancel-booking>
                    ${esc(t("reserve.ticketCancelBtn"))}
                </button>
                <button type="button" class="btn btn-outline-light btn-sm" data-ticket-giftcard>
                    ${esc(t("reserve.ticketGiftBtn"))}
                </button>
                <button type="button" class="cart-remove-btn" data-new-booking>
                    ${esc(t("reserve.ticketNewBtn"))}
                </button>
            </div>
        </div>
    `;
}

function scheduleStickyConfirmSync() {
    if (stickySyncFrame) return;
    stickySyncFrame = window.requestAnimationFrame(() => {
        stickySyncFrame = 0;
        syncStickyConfirmBarVisibility();
    });
}

function syncStickyConfirmBarVisibility() {
    const bar = document.querySelector("[data-reserve-sticky-bar]");
    if (!bar) return;

    const hasTable = bar.dataset.hasSelectedTable === "true";
    const section = document.getElementById("reserve");
    const submitBtn = document.querySelector("[data-reserve-submit-btn]");
    const isSmallViewport = window.matchMedia("(max-width: 1099px)").matches;
    const modalOrCartOpen = Boolean(document.querySelector(".brasa-modal-backdrop.open, .cart-drawer.open"));

    if (!hasTable || !isSmallViewport || !section || !submitBtn || modalOrCartOpen || reserveState.confirmed) {
        bar.classList.remove("is-visible");
        bar.setAttribute("aria-hidden", "true");
        return;
    }

    const secRect = section.getBoundingClientRect();
    const btnRect = submitBtn.getBoundingClientRect();
    const sectionActive = secRect.top < window.innerHeight * 0.78 && secRect.bottom > 120;
    const inlineBtnVisible = btnRect.top <= window.innerHeight - 16 && btnRect.bottom >= 0;
    const showBar = sectionActive && !inlineBtnVisible;

    bar.classList.toggle("is-visible", showBar);
    bar.setAttribute("aria-hidden", showBar ? "false" : "true");
}

function renderReservationModule() {
    const root = document.getElementById("reserve-root");
    if (!root) return;

    if (reserveState.confirmed) {
        root.innerHTML = renderConfirmationTicket(reserveState.confirmed);
        bindTicketEvents(root);
        return;
    }

    const avail = reserveState.availability;
    const isPrivate = reserveState.guests >= 9 || Boolean(avail?.isPrivateDining);
    const openSlotSet = new Set(avail?.availableTimeSlots || ALL_TIME_SLOTS);
    const tables = getMergedTables();
    const selectedTable = tables.find((x) => x.tableId === reserveState.selectedTableId && x.isSelectable);
    const activeChip = reserveState.dateChips.find((c) => c.iso === reserveState.date);
    const activeChipLabel = activeChip ? `${activeChip.topLabel} (${activeChip.dayLabel})` : reserveState.date;
    const guestsUnit = reserveState.guests === 1 ? t("reserve.guestUnitSingular") : t("reserve.guestsUnit");

    const lunchSlots = ALL_TIME_SLOTS.filter((s) => LUNCH_SLOTS.has(s));
    const dinnerSlots = ALL_TIME_SLOTS.filter((s) => !LUNCH_SLOTS.has(s));

    const quickBarHtml = `
        <div class="reserve-quick-bar">
            <button type="button" class="btn btn-outline-light btn-sm" data-counter-quick>
                ${esc(t("reserve.bookCounterBtn"))}
            </button>
            <button type="button" class="btn btn-outline-light btn-sm" data-plan-event>
                ${esc(t("reserve.planEventBtn"))}
            </button>
            <button type="button" class="btn btn-outline-light btn-sm" data-reserve-giftcard>
                ${esc(t("reserve.addGiftCardBtn"))}
            </button>
        </div>
    `;

    root.innerHTML = `
        ${quickBarHtml}
        <div class="res-grid">
            <!-- Left: Guests Stepper, Date Chips, Time Slots, Area Switch & 1000x700 SVG Floor Plan -->
            <div class="res-main">
                <div class="reserve-top-controls">
                    <div class="reserve-guests-row">
                        <span class="reserve-guests-label">${esc(t("reserve.guestsLabel"))}</span>
                        <div class="qty-stepper">
                            <button type="button" class="qty-btn" data-guests-dec aria-label="${esc(t("reserve.decreaseGuestsAria"))}">−</button>
                            <span class="qty-val">${esc(reserveState.guests)}</span>
                            <button type="button" class="qty-btn" data-guests-inc aria-label="${esc(t("reserve.increaseGuestsAria"))}">+</button>
                        </div>
                    </div>
                </div>

                <div class="reserve-block">
                    <div class="reserve-field-label">${esc(t("reserve.dateLabel"))}</div>
                    <div class="reserve-chips-strip" role="listbox" aria-label="${esc(t("reserve.dateLabel"))}">
                        ${reserveState.dateChips.map((chip) => `
                            <button type="button"
                                    class="reserve-date-chip ${reserveState.date === chip.iso ? "active" : ""}"
                                    data-date-chip="${chip.iso}">
                                <small>${esc(chip.topLabel)}</small>
                                <strong>${esc(chip.dayLabel)}</strong>
                            </button>
                        `).join("")}
                    </div>
                </div>

                <div class="reserve-block">
                    <div class="reserve-field-label">${esc(t("reserve.timeLabel"))}</div>
                    <div class="reserve-slots-groups">
                        <div class="reserve-slots-row">
                            <span class="reserve-slot-group-label">${esc(t("reserve.lunchGroup"))}</span>
                            <div class="reserve-slots-list">
                                ${lunchSlots.map((slot) => `
                                    <button type="button"
                                            class="reserve-slot-btn ${reserveState.timeSlot === slot ? "active" : ""}"
                                            data-time-slot="${slot}"
                                            ${!openSlotSet.has(slot) ? "disabled" : ""}>
                                        ${esc(slot)}
                                    </button>
                                `).join("")}
                            </div>
                        </div>
                        <div class="reserve-slots-row">
                            <span class="reserve-slot-group-label">${esc(t("reserve.dinnerGroup"))}</span>
                            <div class="reserve-slots-list">
                                ${dinnerSlots.map((slot) => `
                                    <button type="button"
                                            class="reserve-slot-btn ${reserveState.timeSlot === slot ? "active" : ""}"
                                            data-time-slot="${slot}"
                                            ${!openSlotSet.has(slot) ? "disabled" : ""}>
                                        ${esc(slot)}
                                    </button>
                                `).join("")}
                            </div>
                        </div>
                    </div>
                </div>

                <div class="reserve-area-block">
                    <div class="reserve-field-label">${esc(t("reserve.areaLabel"))}</div>
                    <div class="reserve-area-tabs" role="group" aria-label="${esc(t("reserve.areaLabel"))}">
                        ${AREAS.map((areaKey) => `
                            <button type="button"
                                    class="reserve-area-btn ${reserveState.area === areaKey ? "active" : ""}"
                                    data-area-btn="${areaKey}"
                                    ${isPrivate && areaKey !== "MainHall" ? "disabled" : ""}>
                                ${esc(t(`reserve.areas.${areaKey}`))}
                            </button>
                        `).join("")}
                    </div>
                </div>

                <div class="floorplan-card">
                    <div class="floorplan-header">
                        <strong style="font-size:0.92rem;">${esc(t("reserve.floorPlanTitle"))}</strong>
                        ${!isPrivate ? `
                            <button type="button" class="btn btn-outline-light btn-sm" data-best-table-btn>
                                ${esc(t("reserve.bestPickBtn"))}
                            </button>
                        ` : ""}
                    </div>

                    <div class="floorplan-svg-wrap">
                        ${renderFloorPlanSvg()}
                    </div>

                    <div class="floorplan-legend">
                        <span class="legend-item"><span class="legend-swatch free"></span>${esc(t("reserve.legendFree"))}</span>
                        <span class="legend-item"><span class="legend-swatch selected"></span>${esc(t("reserve.legendSelected"))}</span>
                        <span class="legend-item"><span class="legend-swatch best"></span>${esc(t("reserve.legendBest"))}</span>
                        <span class="legend-item"><span class="legend-swatch booked"></span>${esc(t("reserve.legendBooked"))}</span>
                        <span class="legend-item"><span class="legend-swatch mismatch"></span>${esc(t("reserve.legendMismatch"))}</span>
                    </div>
                </div>
            </div>

            <!-- Right: Reservation Details & Guest Form (sticky >= 1100px, static below plan < 1100px) -->
            <aside class="res-side">
                <div class="reserve-selected-box" data-selected-summary>
                    <div class="reserve-selected-label">
                        ${esc(t("reserve.selectedTableLabel"))}
                    </div>
                    <div class="reserve-selected-value">
                        ${isPrivate
                            ? esc(t("reserve.privateRoomTitle"))
                            : selectedTable
                                ? `${esc(selectedTable.code)} · ${esc(selectedTable.name)} (${esc(selectedTable.capacity)} ${esc(t("reserve.seatsUnit"))})`
                                : esc(t("reserve.autoAssignLabel"))}
                    </div>
                    <div class="reserve-selected-meta">
                        ${esc(activeChipLabel)} · ${esc(reserveState.timeSlot)} · ${esc(reserveState.guests)} ${esc(guestsUnit)}
                    </div>
                </div>

                ${isPrivate ? `
                    <div class="reserve-callout private">
                        <strong style="color:var(--fire);font-size:1.05rem;">${esc(t("reserve.privateRoomTitle"))}</strong>
                        <p style="margin:0;font-size:0.88rem;color:var(--light);">${esc(t("reserve.privateRoomBody"))}</p>
                        <small style="color:var(--light-muted);">${esc(t("reserve.privateRoomHint"))}</small>
                    </div>
                ` : reserveState.area === "Counter" && avail ? `
                    <div class="reserve-callout">
                        <strong style="color:var(--fire);font-size:1rem;">${esc(t("reserve.counterBannerTitle"))}</strong>
                        <div style="font-size:0.88rem;">
                            ${esc(avail.formattedCounterPricePerGuest)} ${esc(t("reserve.counterBannerPerGuest"))} ·
                            <strong>${esc(t("reserve.counterBannerTotal"))} ${esc(avail.formattedCounterTotalPrice)}</strong>
                        </div>
                    </div>
                ` : ""}

                ${reserveState.editingCode ? `
                    <div class="reserve-callout reserve-edit-callout">
                        <span class="reserve-edit-callout-text">
                            ${esc(t("reserve.editingNoticePrefix"))}<strong>${esc(reserveState.editingCode)}</strong>${esc(t("reserve.editingNoticeSuffix"))}
                        </span>
                        <button type="button" class="cart-remove-btn" data-cancel-edit>${esc(t("reserve.cancelEditBtn"))}</button>
                    </div>
                ` : ""}

                <form id="reservation-form" class="cart-form" novalidate>
                    <label class="reserve-form-field">
                        <span>${esc(t("reserve.guestNameLabel"))}</span>
                        <input type="text"
                               name="guestName"
                               class="cart-input"
                               required
                               minlength="2"
                               maxlength="120"
                               value="${esc(reserveState.form.guestName)}"
                               placeholder="${esc(t("reserve.guestNamePlaceholder"))}" />
                    </label>

                    <label class="reserve-form-field">
                        <span>${esc(t("reserve.contactLabel"))}</span>
                        <input type="text"
                               name="contact"
                               class="cart-input"
                               required
                               minlength="5"
                               maxlength="160"
                               value="${esc(reserveState.form.contact)}"
                               placeholder="${esc(t("reserve.contactPlaceholder"))}" />
                    </label>

                    <label class="reserve-form-field">
                        <span>${esc(t("reserve.occasionLabel"))}</span>
                        <select name="occasion" class="cart-input">
                            <option value="" ${reserveState.form.occasion === "" ? "selected" : ""}>${esc(t("reserve.occasions.none"))}</option>
                            <option value="Birthday" ${reserveState.form.occasion === "Birthday" ? "selected" : ""}>${esc(t("reserve.occasions.Birthday"))}</option>
                            <option value="Anniversary" ${reserveState.form.occasion === "Anniversary" ? "selected" : ""}>${esc(t("reserve.occasions.Anniversary"))}</option>
                            <option value="Business" ${reserveState.form.occasion === "Business" ? "selected" : ""}>${esc(t("reserve.occasions.Business"))}</option>
                            <option value="Celebration" ${reserveState.form.occasion === "Celebration" ? "selected" : ""}>${esc(t("reserve.occasions.Celebration"))}</option>
                        </select>
                    </label>

                    <label class="reserve-form-field">
                        <span>${esc(t("reserve.requestsLabel"))}</span>
                        <textarea name="requests"
                                  rows="3"
                                  maxlength="600"
                                  class="cart-input"
                                  placeholder="${esc(t("reserve.requestsPlaceholder"))}">${esc(reserveState.form.requests)}</textarea>
                    </label>

                    <div class="form-feedback err" style="display:none;background:rgba(220,38,38,0.16);color:#fecaca;border-color:rgba(248,113,113,0.4);" data-reserve-form-error></div>

                    <button type="submit" class="btn btn-fire" data-reserve-submit-btn ${reserveState.isSubmitting ? "disabled" : ""}>
                        ${reserveState.isSubmitting ? esc(t("reserve.confirmingBtn")) : esc(t("reserve.confirmBtn"))}
                    </button>
                </form>
            </aside>
        </div>

        <div class="reserve-sticky-bar"
             data-reserve-sticky-bar
             data-has-selected-table="${selectedTable && !isPrivate ? "true" : "false"}"
             aria-hidden="true">
            ${selectedTable && !isPrivate ? `
                <div class="reserve-sticky-meta">
                    <strong>${esc(selectedTable.code)} · ${esc(selectedTable.name)} (${esc(selectedTable.capacity)} ${esc(t("reserve.seatsUnit"))})</strong>
                    <span>${esc(reserveState.timeSlot)}</span>
                </div>
                <button type="button"
                        class="btn btn-fire reserve-sticky-btn"
                        data-reserve-sticky-submit
                        ${reserveState.isSubmitting ? "disabled" : ""}>
                    ${reserveState.isSubmitting ? esc(t("reserve.confirmingBtn")) : esc(t("reserve.confirmBtn"))}
                </button>
            ` : ""}
        </div>
    `;

    bindBookingPanelEvents(root);
    scheduleStickyConfirmSync();

    if (reserveState.justSelectedTableId !== null) {
        window.setTimeout(() => {
            reserveState.justSelectedTableId = null;
        }, 450);
    }
}

function bindBookingPanelEvents(root) {
    root.querySelector("[data-counter-quick]")?.addEventListener("click", () => {
        activateCounterBooking();
    });

    root.querySelector("[data-plan-event]")?.addEventListener("click", () => {
        activateEventPlanning();
    });

    root.querySelector("[data-reserve-giftcard]")?.addEventListener("click", (e) => {
        addGiftCardToCart(e.currentTarget);
        openCartDrawer();
    });

    root.querySelector("[data-guests-dec]")?.addEventListener("click", () => {
        if (reserveState.guests <= 1) return;
        reserveState.guests -= 1;
        loadAvailability({ autoPick: true });
    });

    root.querySelector("[data-guests-inc]")?.addEventListener("click", () => {
        if (reserveState.guests >= 12) return;
        reserveState.guests += 1;
        if (reserveState.guests >= 9) {
            reserveState.area = "MainHall";
        }
        loadAvailability({ autoPick: true });
    });

    root.querySelectorAll("[data-area-btn]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const areaKey = btn.dataset.areaBtn;
            if (!areaKey || reserveState.guests >= 9) return;
            reserveState.area = areaKey;
            if (areaKey === "Counter" && reserveState.guests > 4) {
                reserveState.guests = 4;
                showToast(t("reserve.counterMaxGuestsNotice"));
            }
            loadAvailability({ autoPick: true });
        });
    });

    root.querySelectorAll("[data-date-chip]").forEach((btn) => {
        btn.addEventListener("click", () => {
            reserveState.date = btn.dataset.dateChip;
            loadAvailability({ autoPick: true });
        });
    });

    root.querySelectorAll("[data-time-slot]").forEach((btn) => {
        btn.addEventListener("click", () => {
            if (btn.disabled) return;
            reserveState.timeSlot = btn.dataset.timeSlot;
            loadAvailability({ autoPick: true });
        });
    });

    root.querySelector("[data-best-table-btn]")?.addEventListener("click", () => {
        const bestId = reserveState.availability?.suggestedTableId;
        const tables = getMergedTables();
        const match = tables.find((x) => x.tableId === bestId && x.isSelectable);
        if (!match) {
            showToast(t("reserve.statusBooked"), true);
            return;
        }
        reserveState.area = match.area;
        reserveState.selectedTableId = match.tableId;
        reserveState.justSelectedTableId = match.tableId;
        showToast(`${t("reserve.bestPickToast")}${match.code}`);
        renderReservationModule();
    });

    root.querySelectorAll("[data-svg-table-id]").forEach((node) => {
        const selectHandler = () => {
            if (reserveState.guests >= 9) return;
            const tableId = Number(node.dataset.svgTableId);
            const table = getMergedTables().find((x) => x.tableId === tableId);
            if (!table) return;

            if (!table.isSelectable) {
                const msgKey = {
                    Booked: "reserve.statusBooked",
                    TooSmall: "reserve.statusTooSmall",
                    TooBig: "reserve.statusTooBig",
                    Inactive: "reserve.statusInactive"
                }[table.availabilityStatus] || "reserve.statusBooked";
                showToast(`${table.code}: ${t(msgKey)}`, true);
                return;
            }

            reserveState.area = table.area;
            reserveState.selectedTableId = table.tableId;
            reserveState.justSelectedTableId = table.tableId;
            renderReservationModule();
        };

        node.addEventListener("click", selectHandler);
        node.addEventListener("keydown", (e) => {
            if (e.key === "Enter" || e.key === " ") {
                e.preventDefault();
                selectHandler();
            }
        });
    });

    root.querySelector("[data-cancel-edit]")?.addEventListener("click", () => {
        reserveState.editingCode = null;
        reserveState.editingContact = null;
        renderReservationModule();
    });

    const stickyBtn = root.querySelector("[data-reserve-sticky-submit]");
    const form = root.querySelector("#reservation-form");
    if (stickyBtn && form) {
        stickyBtn.addEventListener("click", () => {
            const guestName = reserveState.form.guestName.trim();
            const contact = reserveState.form.contact.trim();
            const validName = guestName.length >= 2;
            const validContact = contact.length >= 5;

            if (validName && validContact) {
                form.requestSubmit();
                return;
            }

            const errBox = form.querySelector("[data-reserve-form-error]");
            form.guestName.classList.toggle("is-invalid", !validName);
            form.contact.classList.toggle("is-invalid", !validContact);
            if (errBox) {
                errBox.textContent = t("reserve.validationFixFields");
                errBox.style.display = "block";
            }
            showToast(t("reserve.validationFixFields"), true);
            const prefersReduced = Boolean(window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches);
            form.scrollIntoView({ behavior: prefersReduced ? "auto" : "smooth", block: "center" });
            triggerShake(form);
            const firstMissing = !validName ? form.guestName : form.contact;
            window.setTimeout(() => firstMissing.focus({ preventScroll: true }), prefersReduced ? 0 : 280);
        });
    }

    if (form) {
        form.guestName.addEventListener("input", () => {
            autoFilledName = false;
            reserveState.form.guestName = form.guestName.value;
            form.guestName.classList.remove("is-invalid");
        });
        form.contact.addEventListener("input", () => {
            autoFilledContact = false;
            reserveState.form.contact = form.contact.value;
            form.contact.classList.remove("is-invalid");
        });
        form.occasion.addEventListener("change", () => {
            reserveState.form.occasion = form.occasion.value;
        });
        form.requests.addEventListener("input", () => {
            reserveState.form.requests = form.requests.value;
        });

        form.addEventListener("submit", async (e) => {
            e.preventDefault();
            if (reserveState.isSubmitting) return;

            const errBox = form.querySelector("[data-reserve-form-error]");
            const submitBtn = form.querySelector("[data-reserve-submit-btn]");
            errBox.style.display = "none";

            const guestName = reserveState.form.guestName.trim();
            const contact = reserveState.form.contact.trim();
            const validName = guestName.length >= 2;
            const validContact = contact.length >= 5;

            form.guestName.classList.toggle("is-invalid", !validName);
            form.contact.classList.toggle("is-invalid", !validContact);

            if (!validName || !validContact) {
                triggerShake(form);
                errBox.textContent = t("reserve.validationFixFields");
                errBox.style.display = "block";
                showToast(t("reserve.validationFixFields"), true);
                return;
            }

            reserveState.isSubmitting = true;
            submitBtn.disabled = true;
            submitBtn.textContent = t("reserve.confirmingBtn");

            try {
                const isPrivate = reserveState.guests >= 9;
                const payload = {
                    date: reserveState.date,
                    timeSlot: reserveState.timeSlot,
                    guests: reserveState.guests,
                    area: isPrivate ? "MainHall" : reserveState.area,
                    tableId: isPrivate ? null : reserveState.selectedTableId,
                    isCounterTasting: !isPrivate && reserveState.area === "Counter",
                    guestName,
                    contact,
                    occasion: reserveState.form.occasion || null,
                    requests: reserveState.form.requests.trim() || null
                };

                const isCustomer = window.BrasaAccount?.getUser?.()?.role === "Customer";
                const endpoint = isCustomer ? "/api/me/reservations" : "/api/reservations";
                const createdPayload = await apiFetch(endpoint, {
                    method: "POST",
                    body: JSON.stringify(payload)
                });
                const created = createdPayload?.reservation || createdPayload;

                // When replacing an existing reservation ("Change booking"), cancel the prior booking after new one succeeds
                if (reserveState.editingCode && reserveState.editingCode !== created.code) {
                    try {
                        await apiFetch("/api/reservations/cancel", {
                            method: "POST",
                            body: JSON.stringify({
                                code: reserveState.editingCode,
                                contact: reserveState.editingContact
                            })
                        });
                    } catch {
                        // Prior booking may already have been cancelled
                    }
                    reserveState.editingCode = null;
                    reserveState.editingContact = null;
                }

                reserveState.confirmed = created;
                try {
                    localStorage.setItem(LAST_RESERVATION_KEY, created.code);
                } catch {
                    // Storage unavailable
                }

                showToast(t("reserve.confirmedToast"));
                window.BrasaEvents?.emit("brasa:reservationChanged", { reservation: created });
                if (!window.BrasaEvents) {
                    window.dispatchEvent(new CustomEvent("brasa:reservationChanged", { detail: { reservation: created } }));
                }
                renderReservationModule();
                await loadAvailability({ autoPick: false });
            } catch (err) {
                const details = err.payload?.errors
                    ? Object.values(err.payload.errors).flat().join(" ")
                    : "";
                const message = details || err.message || t("common.errorGeneric");
                triggerShake(form);
                errBox.textContent = message;
                errBox.style.display = "block";
                showToast(message, true);
            } finally {
                reserveState.isSubmitting = false;
                if (submitBtn.isConnected) {
                    submitBtn.disabled = false;
                    submitBtn.textContent = t("reserve.confirmBtn");
                }
            }
        });
    }
}

function bindTicketEvents(root) {
    root.querySelector("[data-change-booking]")?.addEventListener("click", () => {
        const current = reserveState.confirmed;
        if (!current) return;

        reserveState.editingCode = current.code;
        reserveState.editingContact = current.contact;
        reserveState.date = current.date;
        reserveState.timeSlot = current.formattedTimeSlot || "19:00";
        reserveState.guests = current.guests;
        reserveState.area = current.area;
        reserveState.selectedTableId = current.tableId;
        reserveState.form = {
            guestName: current.guestName || "",
            contact: current.contact || "",
            occasion: current.occasion || "",
            requests: current.requests || ""
        };
        reserveState.confirmed = null;
        loadAvailability({ autoPick: false });
    });

    root.querySelector("[data-cancel-booking]")?.addEventListener("click", async (e) => {
        const current = reserveState.confirmed;
        if (!current) return;
        const btn = e.currentTarget;
        btn.disabled = true;

        try {
            const isCustomer = window.BrasaAccount?.getUser?.()?.role === "Customer";
            if (isCustomer) {
                await apiFetch(`/api/me/reservations/${encodeURIComponent(current.code)}/cancel`, {
                    method: "POST",
                    body: JSON.stringify({ reason: null })
                });
            } else {
                await apiFetch("/api/reservations/cancel", {
                    method: "POST",
                    body: JSON.stringify({
                        code: current.code,
                        contact: current.contact
                    })
                });
            }
            reserveState.confirmed = null;
            try {
                localStorage.removeItem(LAST_RESERVATION_KEY);
            } catch {
                // Storage unavailable
            }
            showToast(t("reserve.cancelledToast"));
            window.BrasaEvents?.emit("brasa:reservationChanged", { code: current.code, status: "Cancelled" });
            await loadAvailability({ autoPick: true });
        } catch (err) {
            showToast(err.message || t("common.errorGeneric"), true);
            btn.disabled = false;
        }
    });

    root.querySelector("[data-ticket-giftcard]")?.addEventListener("click", (e) => {
        addGiftCardToCart(e.currentTarget);
        openCartDrawer();
    });

    root.querySelector("[data-new-booking]")?.addEventListener("click", () => {
        reserveState.confirmed = null;
        try {
            localStorage.removeItem(LAST_RESERVATION_KEY);
        } catch {
            // Storage unavailable
        }
        loadAvailability({ autoPick: true });
    });
}

function scrollToReserveSection() {
    document.getElementById("reserve")?.scrollIntoView({ behavior: "smooth", block: "start" });
}

export function activateCounterBooking() {
    reserveState.confirmed = null;
    reserveState.area = "Counter";
    if (reserveState.guests > 4) {
        reserveState.guests = 4;
        showToast(t("reserve.counterMaxGuestsNotice"));
    }
    scrollToReserveSection();
    loadAvailability({ autoPick: true });
}

export function activateEventPlanning() {
    reserveState.confirmed = null;
    reserveState.guests = 12;
    reserveState.area = "MainHall";
    reserveState.selectedTableId = null;
    if (!reserveState.form.occasion) {
        reserveState.form.occasion = "Celebration";
    }
    scrollToReserveSection();
    loadAvailability({ autoPick: false });
}

async function restoreRecentConfirmation() {
    try {
        const savedCode = localStorage.getItem(LAST_RESERVATION_KEY);
        if (!savedCode) return;
        const dto = await apiFetch(`/api/reservations/${encodeURIComponent(savedCode)}`);
        if (dto && dto.status !== "Cancelled") {
            reserveState.confirmed = dto;
        }
    } catch {
        try {
            localStorage.removeItem(LAST_RESERVATION_KEY);
        } catch {
            // Storage unavailable
        }
    }
}

function applyAuthPrefillToReservationForm(user, profile) {
    const nextUserId = user?.id ?? null;
    const signedOut = Boolean(lastReservationAuthUserId && !nextUserId);
    lastReservationAuthUserId = nextUserId;

    if (user) {
        if (!reserveState.form.guestName.trim() || autoFilledName) {
            reserveState.form.guestName = profile?.fullName || user.fullName || "";
            autoFilledName = Boolean(reserveState.form.guestName);
        }
        const preferredContact = profile?.phone || user.email || "";
        if (!reserveState.form.contact.trim() || autoFilledContact) {
            reserveState.form.contact = preferredContact;
            autoFilledContact = Boolean(reserveState.form.contact);
        }
    } else if (signedOut) {
        if (autoFilledName) {
            reserveState.form.guestName = "";
            autoFilledName = false;
        }
        if (autoFilledContact) {
            reserveState.form.contact = "";
            autoFilledContact = false;
        }
        reserveState.confirmed = null;
        try {
            localStorage.removeItem(LAST_RESERVATION_KEY);
        } catch {
            // Storage unavailable
        }
    }
}

async function bootReservationModule() {
    if (initialized || !window.BrasaApp) return;
    initialized = true;

    reserveState.dateChips = buildFourteenDateChips();
    reserveState.date = reserveState.dateChips[0].iso;

    document.querySelectorAll("[data-counter-reserve]").forEach((el) => {
        el.addEventListener("click", (e) => {
            e.preventDefault();
            activateCounterBooking();
        });
    });

    document.querySelectorAll("[data-plan-event]").forEach((el) => {
        el.addEventListener("click", (e) => {
            e.preventDefault();
            activateEventPlanning();
        });
    });

    await window.BrasaAccount?.whenAccountReady?.();
    const initialUser = window.BrasaAccount?.getUser?.() || null;
    applyAuthPrefillToReservationForm(initialUser, window.BrasaAccount?.getProfile?.() || null);

    await Promise.all([loadTablesGeometry(), restoreRecentConfirmation()]);
    await loadAvailability({ autoPick: true, allowTodayRollover: true });

    const mobileSvgMq = window.matchMedia("(max-width: 699px)");
    const smallViewportMq = window.matchMedia("(max-width: 1099px)");
    mobileSvgMq.addEventListener("change", () => {
        renderReservationModule();
    });
    smallViewportMq.addEventListener("change", scheduleStickyConfirmSync);
    window.addEventListener("scroll", scheduleStickyConfirmSync, { passive: true });
    window.addEventListener("resize", scheduleStickyConfirmSync, { passive: true });

    if (typeof window.MutationObserver !== "undefined") {
        const overlayObserver = new window.MutationObserver(scheduleStickyConfirmSync);
        document.querySelectorAll(".brasa-modal-backdrop, .cart-drawer, .search-backdrop, .acc-drawer").forEach((el) => {
            overlayObserver.observe(el, { attributes: true, attributeFilter: ["class"] });
        });
    }

    window.addEventListener("brasa:auth", (e) => {
        const user = e?.detail?.user || null;
        const profile = e?.detail?.profile || window.BrasaAccount?.getProfile?.() || null;
        applyAuthPrefillToReservationForm(user, profile);
        if (!reserveState.confirmed) {
            renderReservationModule();
        } else if (!user) {
            loadAvailability({ autoPick: true });
        }
    });

    window.addEventListener("brasa:lang", async () => {
        reserveState.dateChips = buildFourteenDateChips();
        renderReservationModule();
        await loadTablesGeometry();
        if (reserveState.confirmed?.code) {
            try {
                reserveState.confirmed = await apiFetch(`/api/reservations/${encodeURIComponent(reserveState.confirmed.code)}`);
            } catch {
                // Keep existing state if transient error occurs
            }
        }
        await loadAvailability({ autoPick: false });
    });
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", bootReservationModule);
} else {
    bootReservationModule();
}
