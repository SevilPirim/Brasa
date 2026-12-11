// File: wwwroot/js/process.js
// Rebuilt "From fire to plate" sticky 340vh scroll experience:
// - Three full-bleed photos revealed via growing clip-path circles (0% -> 150% at 50% 55%)
// - One GSAP ScrollTrigger driving clip-path, crossfading text steps (opacity + 24px translateY),
//   60-tick SVG dial (20 -> 900 -> 480 -> 56°C), and clickable 3-segment progress bar via Lenis
// - Zero layout reads inside scroll handlers (measures cached on init & resize only)

const DIAL_RADIUS = 120;
const DIAL_CIRCUMFERENCE = 2 * Math.PI * DIAL_RADIUS;
const DIAL_MAX_TEMP = 900;
const SVG_NS = "http://www.w3.org/2000/svg";

const STEP_TARGETS = [0.12, 0.48, 0.84];

const TEMP_KEYFRAMES = [
    { p: 0.0, temp: 20 },
    { p: 0.33, temp: 900 },
    { p: 0.66, temp: 480 },
    { p: 1.0, temp: 56 }
];

const processState = {
    initialized: false,
    trigger: null,
    resizeObserver: null,
    langHandler: null,
    resizeHandler: null,
    segClickHandlers: [],
    cachedTop: 0,
    cachedRange: 1,
    lastProgress: 0,
    lastTempInt: null,
    lastActiveStep: -1
};

function clamp01(val) {
    return Math.max(0, Math.min(1, val));
}

function interpolateDialTemp(progress) {
    const p = clamp01(progress);
    for (let i = 1; i < TEMP_KEYFRAMES.length; i += 1) {
        const prev = TEMP_KEYFRAMES[i - 1];
        const curr = TEMP_KEYFRAMES[i];
        if (p <= curr.p) {
            const span = Math.max(0.0001, curr.p - prev.p);
            const t = (p - prev.p) / span;
            return prev.temp + (curr.temp - prev.temp) * t;
        }
    }
    return TEMP_KEYFRAMES[TEMP_KEYFRAMES.length - 1].temp;
}

function computeStepFrame(stepIndex, p) {
    if (stepIndex === 0) {
        if (p <= 0.27) return { opacity: 1, y: 0 };
        if (p < 0.33) {
            const k = (p - 0.27) / 0.06;
            return { opacity: 1 - k, y: -24 * k };
        }
        return { opacity: 0, y: -24 };
    }

    if (stepIndex === 1) {
        if (p < 0.30) return { opacity: 0, y: 24 };
        if (p < 0.36) {
            const k = (p - 0.30) / 0.06;
            return { opacity: k, y: 24 * (1 - k) };
        }
        if (p <= 0.60) return { opacity: 1, y: 0 };
        if (p < 0.66) {
            const k = (p - 0.60) / 0.06;
            return { opacity: 1 - k, y: -24 * k };
        }
        return { opacity: 0, y: -24 };
    }

    if (p < 0.63) return { opacity: 0, y: 24 };
    if (p < 0.69) {
        const k = (p - 0.63) / 0.06;
        return { opacity: k, y: 24 * (1 - k) };
    }
    return { opacity: 1, y: 0 };
}

function buildDialTicks(ticksGroup) {
    if (!ticksGroup || ticksGroup.childElementCount > 0) return;

    const frag = document.createDocumentFragment();
    for (let i = 0; i < 60; i += 1) {
        const angleRad = ((i * 6 - 90) * Math.PI) / 180;
        const isMajor = i % 5 === 0;
        const innerR = isMajor ? 132 : 138;
        const outerR = isMajor ? 148 : 145;

        const x1 = 160 + Math.cos(angleRad) * innerR;
        const y1 = 160 + Math.sin(angleRad) * innerR;
        const x2 = 160 + Math.cos(angleRad) * outerR;
        const y2 = 160 + Math.sin(angleRad) * outerR;

        const line = document.createElementNS(SVG_NS, "line");
        line.setAttribute("x1", x1.toFixed(2));
        line.setAttribute("y1", y1.toFixed(2));
        line.setAttribute("x2", x2.toFixed(2));
        line.setAttribute("y2", y2.toFixed(2));
        line.setAttribute("stroke", isMajor ? "rgba(247, 238, 227, 0.56)" : "rgba(247, 238, 227, 0.22)");
        line.setAttribute("stroke-width", isMajor ? "2" : "1.2");
        line.setAttribute("stroke-linecap", "round");
        frag.appendChild(line);
    }
    ticksGroup.appendChild(frag);
}

function preDecodePhotos(photos) {
    const idle = window.requestIdleCallback || ((cb) => window.setTimeout(cb, 150));
    idle(() => {
        photos.forEach((img) => {
            if (!img?.src) return;
            if (img.complete && typeof img.decode === "function") {
                img.decode().catch(() => {});
            } else {
                const probe = new Image();
                probe.decoding = "async";
                probe.src = img.src;
                if (typeof probe.decode === "function") {
                    probe.decode().catch(() => {});
                }
            }
        });
    });
}

function renderLocalizedTexts(section) {
    if (!section) return;
    const app = window.BrasaApp;
    const dict = app?.t?.("fireToPlate");
    if (!dict || typeof dict !== "object") return;

    const stages = Array.isArray(dict.stages) ? dict.stages : [];
    stages.forEach((stage, idx) => {
        const eyebrow = section.querySelector(`[data-process-eyebrow="${idx}"]`);
        const title = section.querySelector(`[data-process-step-title="${idx}"]`);
        const body = section.querySelector(`[data-process-step-body="${idx}"]`);
        const segLabel = section.querySelector(`[data-process-seg-label="${idx}"]`);

        if (eyebrow) eyebrow.textContent = `${stage.step} — ${stage.label}`;
        if (title) title.textContent = stage.title;
        if (body) body.textContent = stage.body;
        if (segLabel) segLabel.textContent = `${stage.step} · ${stage.label}`;
    });
}

export function destroy() {
    if (processState.trigger) {
        processState.trigger.kill();
        processState.trigger = null;
    }
    if (processState.resizeObserver) {
        processState.resizeObserver.disconnect();
        processState.resizeObserver = null;
    }
    if (processState.resizeHandler) {
        window.removeEventListener("resize", processState.resizeHandler);
        processState.resizeHandler = null;
    }
    if (processState.langHandler) {
        window.removeEventListener("brasa:lang", processState.langHandler);
        processState.langHandler = null;
    }
    processState.segClickHandlers.forEach(({ btn, handler }) => {
        btn.removeEventListener("click", handler);
    });
    processState.segClickHandlers = [];
    processState.lastTempInt = null;
    processState.lastActiveStep = -1;
    processState.initialized = false;
}

export function init() {
    const section = document.querySelector("[data-process-section]");
    if (!section) return;

    destroy();
    processState.initialized = true;

    const photos = [0, 1, 2].map((i) => section.querySelector(`[data-process-photo="${i}"]`));
    const steps = [0, 1, 2].map((i) => section.querySelector(`[data-process-step="${i}"]`));
    const bars = [0, 1, 2].map((i) => section.querySelector(`[data-process-bar="${i}"]`));
    const segBtns = [0, 1, 2].map((i) => section.querySelector(`[data-process-seg="${i}"]`));
    const ticksGroup = section.querySelector("[data-process-ticks]");
    const arcEl = section.querySelector("[data-process-arc]");
    const arcGlowEl = section.querySelector("[data-process-arc-glow]");
    const tempEl = section.querySelector("[data-process-temp]");

    buildDialTicks(ticksGroup);
    preDecodePhotos(photos);
    renderLocalizedTexts(section);

    [arcEl, arcGlowEl].forEach((circle) => {
        if (!circle) return;
        circle.setAttribute("stroke-dasharray", DIAL_CIRCUMFERENCE.toFixed(2));
        circle.setAttribute("stroke-dashoffset", DIAL_CIRCUMFERENCE.toFixed(2));
    });

    const measureSectionLayout = () => {
        const rect = section.getBoundingClientRect();
        const scrollTop = window.scrollY || window.pageYOffset || 0;
        processState.cachedTop = rect.top + scrollTop;
        processState.cachedRange = Math.max(1, section.offsetHeight - window.innerHeight);
    };

    const applyProgress = (rawProgress) => {
        const p = clamp01(rawProgress);
        processState.lastProgress = p;

        // Photos 2 & 3 expand via growing clip-path circle (0% -> 150% at 50% 55%)
        const pPhoto2 = clamp01((p - 0.24) / 0.18);
        const pPhoto3 = clamp01((p - 0.58) / 0.18);
        if (photos[1]) {
            photos[1].style.clipPath = `circle(${(pPhoto2 * 150).toFixed(2)}% at 50% 55%)`;
        }
        if (photos[2]) {
            photos[2].style.clipPath = `circle(${(pPhoto3 * 150).toFixed(2)}% at 50% 55%)`;
        }

        // Crossfade text steps with 24px translateY only
        for (let i = 0; i < 3; i += 1) {
            const stepEl = steps[i];
            if (!stepEl) continue;
            const frame = computeStepFrame(i, p);
            stepEl.style.opacity = frame.opacity.toFixed(3);
            stepEl.style.transform = `translate3d(0, ${frame.y.toFixed(1)}px, 0)`;
            stepEl.style.pointerEvents = frame.opacity > 0.3 ? "auto" : "none";
        }

        // SVG Dial value (20 -> 900 -> 480 -> 56) and progress arc (value / 900)
        const exactTemp = interpolateDialTemp(p);
        const roundedTemp = Math.round(exactTemp);
        if (tempEl && roundedTemp !== processState.lastTempInt) {
            processState.lastTempInt = roundedTemp;
            tempEl.textContent = String(roundedTemp);
        }

        const arcRatio = clamp01(exactTemp / DIAL_MAX_TEMP);
        const dashOffset = (DIAL_CIRCUMFERENCE * (1 - arcRatio)).toFixed(2);
        if (arcEl) arcEl.setAttribute("stroke-dashoffset", dashOffset);
        if (arcGlowEl) arcGlowEl.setAttribute("stroke-dashoffset", dashOffset);

        // 3-segment bottom bar fills (scaleX from left) + active segment label highlight
        const segFills = [
            clamp01(p / 0.33),
            clamp01((p - 0.33) / 0.33),
            clamp01((p - 0.66) / 0.34)
        ];
        bars.forEach((bar, idx) => {
            if (bar) {
                bar.style.transform = `scaleX(${segFills[idx].toFixed(4)})`;
            }
        });

        const activeStep = p < 0.33 ? 0 : p < 0.66 ? 1 : 2;
        if (activeStep !== processState.lastActiveStep) {
            processState.lastActiveStep = activeStep;
            segBtns.forEach((btn, idx) => {
                btn?.classList.toggle("is-active", idx === activeStep);
                btn?.setAttribute("aria-pressed", String(idx === activeStep));
            });
        }
    };

    const prefersReduced = Boolean(window.matchMedia?.("(prefers-reduced-motion: reduce)")?.matches);
    measureSectionLayout();

    if (typeof window.gsap !== "undefined" && typeof window.ScrollTrigger !== "undefined" && !prefersReduced) {
        window.gsap.registerPlugin(window.ScrollTrigger);
        applyProgress(0);

        processState.trigger = window.ScrollTrigger.create({
            trigger: section,
            start: "top top",
            end: "bottom bottom",
            scrub: true,
            invalidateOnRefresh: true,
            onEnter: () => section.classList.add("is-scrubbing"),
            onLeave: () => section.classList.remove("is-scrubbing"),
            onEnterBack: () => section.classList.add("is-scrubbing"),
            onLeaveBack: () => section.classList.remove("is-scrubbing"),
            onRefresh: measureSectionLayout,
            onUpdate: (self) => applyProgress(self.progress)
        });
    } else {
        applyProgress(0.48);
    }

    // Bottom progress segment click -> Lenis scroll to step position
    segBtns.forEach((btn, idx) => {
        if (!btn) return;
        const handler = () => {
            const targetP = STEP_TARGETS[idx] ?? 0;
            const targetY = processState.cachedTop + processState.cachedRange * targetP;
            if (prefersReduced) {
                applyProgress(targetP);
                window.scrollTo({ top: targetY, behavior: "auto" });
                return;
            }
            if (window.BrasaLenis && typeof window.BrasaLenis.scrollTo === "function") {
                window.BrasaLenis.scrollTo(targetY, { duration: 0.9 });
            } else {
                window.scrollTo({ top: targetY, behavior: "smooth" });
            }
        };
        btn.addEventListener("click", handler);
        processState.segClickHandlers.push({ btn, handler });
    });

    // Resize updates cached layout geometry cleanly and refreshes ScrollTrigger
    let resizeFrame = 0;
    const handleResize = () => {
        if (resizeFrame) window.cancelAnimationFrame(resizeFrame);
        resizeFrame = window.requestAnimationFrame(() => {
            resizeFrame = 0;
            measureSectionLayout();
            window.ScrollTrigger?.refresh?.();
        });
    };
    window.addEventListener("resize", handleResize, { passive: true });
    processState.resizeHandler = handleResize;

    if (typeof window.ResizeObserver !== "undefined") {
        processState.resizeObserver = new window.ResizeObserver(() => {
            measureSectionLayout();
        });
        processState.resizeObserver.observe(section);
    }

    // Re-render localized strings & refresh triggers on language toggle
    const handleLang = () => {
        renderLocalizedTexts(section);
        window.setTimeout(() => {
            measureSectionLayout();
            window.ScrollTrigger?.refresh?.();
        }, 60);
    };
    window.addEventListener("brasa:lang", handleLang);
    processState.langHandler = handleLang;
}

window.BrasaProcess = {
    init,
    destroy
};

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
} else {
    init();
}
