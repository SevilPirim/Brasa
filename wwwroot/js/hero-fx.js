// File: wwwroot/js/hero-fx.js
// Hero choreography & GPU FX synchronized inside hero-gl.js's single gsap.ticker loop:
// - Steam quad (premultiplied FBM smoke), 560/280 additive sparks with cursor push, landing ring burst
// - Strict state machine (idle | assembling | shown | exploding) preventing overlapping cycles & mid-assembly clicks
// - Intro timeline: 0s fire+sparks, 0.02s shards (uForm 0->1 linear over 1.5s), ~1.15s flash, 1.2s steam, 1.7s labels, 2.1s auto-cycle every 6s
// - Cycle: explode (shards fly outward & fade) -> swap texture -> assemble (uForm 0->1 linear 1.5s)
// - Pinned telemetry labels with dot + SVG elbow line (rows >= 60px apart) using shared projection

const CYCLE_SECONDS = 6.0;
const MIN_LABEL_ROW_GAP_PX = 60;
const MAX_SPARKS = 560;
const MOBILE_SPARKS = 280;

const TELEMETRY_LABELS = {
    en: {
        ribeye: ["450°C White Oak Hearth", "35-Day Dry Aged", "Smoked Marrow Glaze"],
        octopus: ["320°C Cast Iron Coal", "Paprika Emulsion", "Preserved Lemon"],
        lobster: ["180°C Fruitwood Smoke", "Wild Morel Butter", "Charred Citrus"],
        pizza: ["480°C Brick Hearth", "72h Sourdough", "San Marzano & Basil"]
    },
    az: {
        ribeye: ["450°C Ağ Palıd Ocağı", "35 Gün Yetişdirilmiş", "Sümük İliyi Şirəsi"],
        octopus: ["320°C Çuqun Közü", "Tüstülü Paprika Yağı", "Qovrulmuş Limon"],
        lobster: ["180°C Meyvə Tüstüsü", "Quzuqarnı Yağı", "Közləmə Sitrus"],
        pizza: ["480°C Kərpic Sobası", "72 Saat Xəmir", "San Marzano & Reyhan"]
    },
    ru: {
        ribeye: ["450°C Белый дуб", "35 дней выдержки", "С костным мозгом"],
        octopus: ["320°C Чугунные угли", "Паприка-эмульсия", "Лимон конфи"],
        lobster: ["180°C Фруктовый дым", "Масло со сморчками", "Обожжённый цитрус"],
        pizza: ["480°C Каменный под", "Закваска 72ч", "Томаты и базилик"]
    }
};

// ============================================================================
// GLSL SHADERS — STEAM QUAD, LANDING RING BURST, ADDITIVE SPARKS
// (All outputs premultiplied to match context premultipliedAlpha: true)
// ============================================================================

const QUAD_VERT_GLSL = `
attribute vec2 aPos;
varying vec2 vUv;

uniform vec2 uCenterNdc;
uniform vec2 uHalfSizeNdc;

void main() {
    vUv = aPos * 0.5 + 0.5;
    vec2 ndc = uCenterNdc + aPos * uHalfSizeNdc;
    gl_Position = vec4(ndc, 0.0, 1.0);
}
`;

const STEAM_FRAG_GLSL = `
precision highp float;

varying vec2 vUv;

uniform float uTime;
uniform float uSteamAlpha;
uniform vec3 uAccent;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 41.3);
    return fract(p.x * p.y);
}

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbmSteam(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++) {
        v += amp * noise(p);
        p = p * 2.02 + vec2(0.7, -uTime * 0.22);
        amp *= 0.5;
    }
    return v;
}

void main() {
    if (uSteamAlpha <= 0.004) discard;

    vec2 centered = vUv - vec2(0.5, 0.45);
    float radial = length(centered * vec2(1.35, 0.95));
    float envelope = smoothstep(0.62, 0.08, radial) * smoothstep(0.02, 0.26, vUv.y) * smoothstep(1.0, 0.32, vUv.y);

    float curl = fbmSteam(vec2(vUv.x * 3.6 + sin(vUv.y * 5.0 - uTime * 1.1) * 0.14, vUv.y * 3.1 - uTime * 0.55));
    float wisp = smoothstep(0.32, 0.84, curl) * envelope;

    vec3 smokeCol = mix(vec3(0.95, 0.90, 0.85), uAccent, 0.16);
    float alpha = wisp * uSteamAlpha * 0.28;
    if (alpha <= 0.002) discard;

    gl_FragColor = vec4(smokeCol * alpha, alpha);
}
`;

const RING_FRAG_GLSL = `
precision highp float;

varying vec2 vUv;

uniform float uRingProgress;
uniform float uRingAlpha;
uniform vec3 uAccent;

void main() {
    if (uRingAlpha <= 0.004) discard;

    vec2 d = (vUv - 0.5) * 2.0;
    float r = length(d);

    float outerRadius = mix(0.42, 0.96, uRingProgress);
    float innerRadius = mix(0.28, 0.78, uRingProgress);

    float ring1 = exp(-pow((r - outerRadius) / 0.036, 2.0));
    float ring2 = exp(-pow((r - innerRadius) / 0.024, 2.0)) * 0.55;
    float fade = (1.0 - smoothstep(0.45, 1.0, uRingProgress)) * uRingAlpha;

    vec3 col = mix(uAccent, vec3(1.0, 0.88, 0.68), 0.42);
    float intensity = (ring1 + ring2) * fade * 0.95;
    if (intensity <= 0.002) discard;

    gl_FragColor = vec4(col * intensity, intensity);
}
`;

const SPARK_VERT_GLSL = `
attribute vec2 aPos;
attribute float aSize;
attribute float aAlpha;
attribute float aHeat;

varying float vAlpha;
varying float vHeat;

uniform float uDpr;

void main() {
    vAlpha = aAlpha;
    vHeat = aHeat;
    gl_Position = vec4(aPos * 2.0 - 1.0, 0.0, 1.0);
    gl_PointSize = max(1.5, aSize * uDpr);
}
`;

const SPARK_FRAG_GLSL = `
precision highp float;

varying float vAlpha;
varying float vHeat;

uniform vec3 uAccent;

void main() {
    float dist = length(gl_PointCoord - vec2(0.5));
    if (dist > 0.5) discard;

    float core = pow(max(0.0, 1.0 - dist * 2.0), 1.85);
    float alpha = core * vAlpha;
    vec3 col = mix(uAccent, vec3(1.0, 0.91, 0.68), vHeat);
    gl_FragColor = vec4(col * alpha, alpha);
}
`;

// ============================================================================
// PARTICLE POOL (560 Desktop / 280 Mobile)
// ============================================================================

function createSparkPool() {
    const particles = [];
    for (let i = 0; i < MAX_SPARKS; i += 1) {
        particles.push(resetSpark({}, i, true));
    }
    return {
        particles,
        vertexData: new Float32Array(MAX_SPARKS * 5)
    };
}

function resetSpark(p, idx, randomizeY = false) {
    const spreadX = 0.05 + ((idx * 0.6180339887) % 1) * 0.9;
    p.x = spreadX + (Math.random() - 0.5) * 0.08;
    p.y = randomizeY ? Math.random() * 0.95 : -0.02 - Math.random() * 0.12;
    p.vx = (Math.random() - 0.5) * 0.05;
    p.vy = 0.08 + Math.random() * 0.22;
    p.size = 2.0 + Math.random() * 4.4;
    p.life = randomizeY ? Math.random() * 3.5 : 0;
    p.maxLife = 2.4 + Math.random() * 3.4;
    p.phase = Math.random() * Math.PI * 2;
    p.heat = Math.random();
    return p;
}

function triggerSparkBurst(pool, activeCount, centerUvX, centerUvY, strength = 1.0) {
    const burstSlice = Math.min(activeCount, 140);
    for (let i = 0; i < burstSlice; i += 1) {
        const p = pool.particles[i];
        const angle = (i / burstSlice) * Math.PI * 2 + (Math.random() - 0.5) * 0.35;
        const speed = (0.28 + Math.random() * 0.68) * strength;
        p.x = centerUvX + Math.cos(angle) * 0.03;
        p.y = centerUvY + Math.sin(angle) * 0.03;
        p.vx = Math.cos(angle) * speed;
        p.vy = Math.sin(angle) * speed + 0.12 * strength;
        p.life = 0.05;
        p.maxLife = 1.1 + Math.random() * 1.4;
        p.heat = 0.72 + Math.random() * 0.28;
    }
}

// ============================================================================
// TYPOGRAPHY SPLITTING
// ============================================================================

function escapeHtml(text) {
    return String(text ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

function splitHeadlineWords(heroSection) {
    const h1 = heroSection.querySelector(".hero-title");
    if (!h1) return [];

    const text = (h1.textContent || "").trim();
    h1.setAttribute("aria-label", text);
    const words = text.split(/\s+/).filter(Boolean);

    h1.innerHTML = words
        .map((w) => `<span class="hero-word-clip"><span class="hero-word">${escapeHtml(w)}</span></span>`)
        .join(" ");

    return [...h1.querySelectorAll(".hero-word")];
}

function animateHeadlineWords(heroSection, reducedMotion) {
    const words = splitHeadlineWords(heroSection);
    if (words.length === 0) return;

    if (reducedMotion || typeof window.gsap === "undefined") {
        words.forEach((w) => {
            w.style.opacity = "1";
            w.style.filter = "none";
            w.style.transform = "none";
        });
        return;
    }

    window.gsap.killTweensOf(words);
    window.gsap.fromTo(
        words,
        { opacity: 0, y: 18, filter: "blur(10px)" },
        {
            opacity: 1,
            y: 0,
            filter: "blur(0px)",
            duration: 0.62,
            stagger: 0.055,
            ease: "power3.out",
            clearProps: "filter"
        }
    );
}

function animateDishNameChars(heroSection, reducedMotion) {
    const titleEl = heroSection.querySelector("[data-hero-dish-name]");
    if (!titleEl) return;

    const text = titleEl.textContent || "";
    titleEl.setAttribute("aria-label", text);
    const chars = Array.from(text);

    titleEl.innerHTML = chars
        .map((ch) => `<span class="hero-char">${ch === " " ? " " : escapeHtml(ch)}</span>`)
        .join("");

    const spans = [...titleEl.querySelectorAll(".hero-char")];
    if (spans.length === 0) return;

    if (reducedMotion || typeof window.gsap === "undefined") {
        spans.forEach((s) => {
            s.style.opacity = "1";
            s.style.transform = "none";
        });
        return;
    }

    window.gsap.killTweensOf(spans);
    window.gsap.fromTo(
        spans,
        { opacity: 0, y: 9 },
        { opacity: 1, y: 0, duration: 0.3, stagger: 0.016, ease: "power2.out" }
    );
}

// ============================================================================
// TAB PROGRESS BARS & PINNED TELEMETRY LABELS
// ============================================================================

function ensureTabProgressBars(heroSection) {
    const tabs = [...heroSection.querySelectorAll("[data-hero-dish-tab]")];
    const bars = new Map();
    for (const tab of tabs) {
        let bar = tab.querySelector(".hero-tab-progress");
        if (!bar) {
            bar = document.createElement("span");
            bar.className = "hero-tab-progress";
            bar.setAttribute("aria-hidden", "true");
            tab.appendChild(bar);
        }
        bars.set(tab.dataset.heroDishTab, bar);
    }
    return bars;
}

function updateTabProgressBars(bars, activeKey, ratio) {
    for (const [key, bar] of bars.entries()) {
        const val = key === activeKey ? Math.max(0, Math.min(1, ratio)) : 0;
        bar.style.transform = `scaleX(${val.toFixed(4)})`;
    }
}

function createPinnedLabelsDom(labelsHost) {
    if (!labelsHost) return null;

    labelsHost.innerHTML = `
        <svg class="hero-labels-svg" viewBox="0 0 1200 700" preserveAspectRatio="none" aria-hidden="true">
            <polyline class="hero-pin-line" data-pin-line="0" fill="none" stroke="rgba(255, 106, 31, 0.72)" stroke-width="1.4" />
            <polyline class="hero-pin-line" data-pin-line="1" fill="none" stroke="rgba(255, 106, 31, 0.72)" stroke-width="1.4" />
            <polyline class="hero-pin-line" data-pin-line="2" fill="none" stroke="rgba(255, 106, 31, 0.72)" stroke-width="1.4" />
        </svg>
        ${[0, 1, 2].map((idx) => `
            <span class="hero-pin-dot" data-pin-dot="${idx}"></span>
            <div class="hero-gl-tag" data-pin-badge="${idx}">
                <span class="hero-gl-tag-dot"></span>
                <span data-pin-text="${idx}"></span>
            </div>
        `).join("")}
    `;

    return {
        svg: labelsHost.querySelector(".hero-labels-svg"),
        lines: [0, 1, 2].map((i) => labelsHost.querySelector(`[data-pin-line="${i}"]`)),
        dots: [0, 1, 2].map((i) => labelsHost.querySelector(`[data-pin-dot="${i}"]`)),
        badges: [0, 1, 2].map((i) => labelsHost.querySelector(`[data-pin-badge="${i}"]`)),
        texts: [0, 1, 2].map((i) => labelsHost.querySelector(`[data-pin-text="${i}"]`))
    };
}

function updatePinnedLabelTexts(dom, dishKey) {
    if (!dom) return;
    const rawLang = window.BrasaApp?.getLang?.() || "en";
    const lang = TELEMETRY_LABELS[rawLang] ? rawLang : "en";
    const lines = TELEMETRY_LABELS[lang]?.[dishKey] || TELEMETRY_LABELS.en.ribeye;
    dom.texts.forEach((span, idx) => {
        if (span && lines[idx]) span.textContent = lines[idx];
    });
}

function updatePinnedLabelsLayout(dom, bridge, glState, alpha) {
    if (!dom || !bridge) return;

    const w = Math.max(1, glState.width);
    const h = Math.max(1, glState.height);
    if (dom.svg && dom.svg.dataset.lastSize !== `${w}x${h}`) {
        dom.svg.setAttribute("viewBox", `0 0 ${w} ${h}`);
        dom.svg.dataset.lastSize = `${w}x${h}`;
    }

    const anchors = [
        { idx: 0, lx: -0.78, ly: 0.62, lz: 0.08 },
        { idx: 1, lx: 0.76, ly: 0.14, lz: 0.08 },
        { idx: 2, lx: -0.74, ly: -0.66, lz: 0.08 }
    ];

    const centerProj = bridge.projectPoint(0, 0, 0);
    const plateLeftEdge = centerProj.screenX - glState.plateRadiusPx;
    const items = anchors.map((a) => {
        const pt = bridge.projectPoint(a.lx, a.ly, a.lz);
        return {
            idx: a.idx,
            ax: pt.screenX,
            ay: pt.screenY,
            rowY: pt.screenY
        };
    });

    items.sort((a, b) => a.rowY - b.rowY);
    const topClamp = 86;
    const bottomClamp = Math.max(topClamp + MIN_LABEL_ROW_GAP_PX * 2, h - 76);

    items[0].rowY = Math.max(topClamp, Math.min(items[0].rowY, bottomClamp - MIN_LABEL_ROW_GAP_PX * 2));
    for (let i = 1; i < items.length; i += 1) {
        items[i].rowY = Math.max(items[i].rowY, items[i - 1].rowY + MIN_LABEL_ROW_GAP_PX);
    }
    if (items[items.length - 1].rowY > bottomClamp) {
        items[items.length - 1].rowY = bottomClamp;
        for (let i = items.length - 2; i >= 0; i -= 1) {
            items[i].rowY = Math.min(items[i].rowY, items[i + 1].rowY - MIN_LABEL_ROW_GAP_PX);
        }
    }

    const op = Math.max(0, Math.min(1, alpha));
    const leftDockX = Math.max(24, plateLeftEdge - 28);

    for (const item of items) {
        const { idx, ax, ay, rowY } = item;
        const elbowX = Math.max(16, Math.min(ax - 18, leftDockX + 18));
        const labelX = Math.max(16, leftDockX);

        const dot = dom.dots[idx];
        const badge = dom.badges[idx];
        const line = dom.lines[idx];

        if (dot) {
            dot.style.transform = `translate3d(${ax.toFixed(1)}px, ${ay.toFixed(1)}px, 0)`;
            dot.style.opacity = op.toFixed(3);
        }
        if (badge) {
            badge.style.transform = `translate3d(${labelX.toFixed(1)}px, ${rowY.toFixed(1)}px, 0) translate(-100%, -50%)`;
            badge.style.opacity = op.toFixed(3);
        }
        if (line) {
            line.setAttribute("points", `${ax.toFixed(1)},${ay.toFixed(1)} ${elbowX.toFixed(1)},${rowY.toFixed(1)} ${labelX.toFixed(1)},${rowY.toFixed(1)}`);
            line.setAttribute("opacity", op.toFixed(3));
        }
    }
}

// ============================================================================
// MAIN ORCHESTRATOR
// ============================================================================

function bootHeroFx() {
    const heroSection = document.querySelector("[data-hero-section]");
    if (!heroSection) return;

    const dishKeys = [...heroSection.querySelectorAll("[data-hero-dish-tab]")]
        .map((tab) => tab.dataset.heroDishTab)
        .filter(Boolean);
    const activeDishOrder = dishKeys.length > 0 ? dishKeys : ["ribeye", "octopus", "lobster", "pizza"];

    const prefersReducedMotion = Boolean(
        window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches
    );
    const tabBars = ensureTabProgressBars(heroSection);
    const hasGsap = typeof window.gsap !== "undefined";

    const fxState = {
        phase: "idle", // "idle" | "assembling" | "shown" | "exploding"
        steamAlpha: 0,
        ringProgress: 0,
        ringAlpha: 0,
        labelsAlpha: 0,
        autoCycleEnabled: false,
        cycleElapsed: 0,
        activeDishKey: heroSection.querySelector("[data-hero-dish-tab].active")?.dataset?.heroDishTab || activeDishOrder[0],
        isHoveringStage: false,
        lastWallMs: performance.now(),
        lastAutoReplayWallMs: 0
    };

    const sparkPool = createSparkPool();
    let webglBridge = null;
    let labelsDom = null;
    let introTl = null;
    let switchTl = null;

    let quadBuf = null;
    let steamProgram = null;
    let ringProgram = null;
    let sparkProgram = null;
    let sparkBuf = null;
    let steamLoc = null;
    let ringLoc = null;
    let sparkLoc = null;

    function syncPhase(nextPhase) {
        fxState.phase = nextPhase;
        if (webglBridge?.state) {
            webglBridge.state.phase = nextPhase;
        }
        window.BrasaHeroGL?.setPhase?.(nextPhase);
    }

    function initWebGlSubPasses(bridge) {
        try {
            const gl2 = bridge.gl2;
            quadBuf = gl2.createBuffer();
            gl2.bindBuffer(gl2.ARRAY_BUFFER, quadBuf);
            gl2.bufferData(gl2.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, -1, 1, 1, -1, 1, 1]), gl2.STATIC_DRAW);

            steamProgram = bridge.compileProgram(QUAD_VERT_GLSL, STEAM_FRAG_GLSL, "fx-steam");
            ringProgram = bridge.compileProgram(QUAD_VERT_GLSL, RING_FRAG_GLSL, "fx-ring");
            sparkProgram = bridge.compileProgram(SPARK_VERT_GLSL, SPARK_FRAG_GLSL, "fx-sparks");

            steamLoc = {
                aPos: gl2.getAttribLocation(steamProgram, "aPos"),
                uCenterNdc: gl2.getUniformLocation(steamProgram, "uCenterNdc"),
                uHalfSizeNdc: gl2.getUniformLocation(steamProgram, "uHalfSizeNdc"),
                uTime: gl2.getUniformLocation(steamProgram, "uTime"),
                uSteamAlpha: gl2.getUniformLocation(steamProgram, "uSteamAlpha"),
                uAccent: gl2.getUniformLocation(steamProgram, "uAccent")
            };

            ringLoc = {
                aPos: gl2.getAttribLocation(ringProgram, "aPos"),
                uCenterNdc: gl2.getUniformLocation(ringProgram, "uCenterNdc"),
                uHalfSizeNdc: gl2.getUniformLocation(ringProgram, "uHalfSizeNdc"),
                uRingProgress: gl2.getUniformLocation(ringProgram, "uRingProgress"),
                uRingAlpha: gl2.getUniformLocation(ringProgram, "uRingAlpha"),
                uAccent: gl2.getUniformLocation(ringProgram, "uAccent")
            };

            sparkLoc = {
                aPos: gl2.getAttribLocation(sparkProgram, "aPos"),
                aSize: gl2.getAttribLocation(sparkProgram, "aSize"),
                aAlpha: gl2.getAttribLocation(sparkProgram, "aAlpha"),
                aHeat: gl2.getAttribLocation(sparkProgram, "aHeat"),
                uDpr: gl2.getUniformLocation(sparkProgram, "uDpr"),
                uAccent: gl2.getUniformLocation(sparkProgram, "uAccent")
            };

            sparkBuf = gl2.createBuffer();
            gl2.bindBuffer(gl2.ARRAY_BUFFER, sparkBuf);
            gl2.bufferData(gl2.ARRAY_BUFFER, sparkPool.vertexData.byteLength, gl2.DYNAMIC_DRAW);

            labelsDom = createPinnedLabelsDom(bridge.labelsHost);
            updatePinnedLabelTexts(labelsDom, fxState.activeDishKey);
            return true;
        } catch (err) {
            bridge.enableFallback?.(err?.message || "FX shader compile error");
            return false;
        }
    }

    function triggerRingBurst() {
        if (!hasGsap) return;
        window.gsap.killTweensOf(fxState, "ringProgress,ringAlpha");
        fxState.ringProgress = 0;
        fxState.ringAlpha = 1;
        window.gsap.to(fxState, {
            ringProgress: 1,
            ringAlpha: 0,
            duration: 0.78,
            ease: "power2.out"
        });
    }

    function isNearTop() {
        const threshold = Math.max(240, (webglBridge?.state?.height || heroSection.offsetHeight || 700) * 0.65);
        return window.scrollY <= threshold;
    }

    function emitRimSparks(uvX, uvY, dirX, dirY) {
        const activeCount = (webglBridge?.state?.width || window.innerWidth) < 768 ? MOBILE_SPARKS : MAX_SPARKS;
        const startIdx = Math.floor(Math.random() * Math.max(1, activeCount - 16));
        for (let i = 0; i < 14; i += 1) {
            const p = sparkPool.particles[(startIdx + i) % activeCount];
            const jitterAngle = (Math.random() - 0.5) * 0.8;
            const ca = Math.cos(jitterAngle);
            const sa = Math.sin(jitterAngle);
            const vxDir = dirX * ca - dirY * sa;
            const vyDir = dirX * sa + dirY * ca;
            const speed = 0.24 + Math.random() * 0.48;
            p.x = uvX;
            p.y = uvY;
            p.vx = vxDir * speed;
            p.vy = vyDir * speed + 0.14;
            p.size = 2.4 + Math.random() * 3.8;
            p.life = 0.04;
            p.maxLife = 0.8 + Math.random() * 0.7;
            p.heat = 0.78 + Math.random() * 0.22;
        }
    }

    // Intro sequence:
    // 0s fire+sparks, 0.02s pinwheel wedges (uForm 0->1 linear over 1.7s), ~1.15s flash, 1.2s steam, 1.72s silence+sheen+labels, 2.1s auto-cycle
    function playIntroTimeline(fromReplay = false) {
        if (fromReplay && (fxState.phase === "assembling" || fxState.phase === "exploding")) {
            return;
        }

        if (introTl) introTl.kill();
        if (switchTl) switchTl.kill();

        fxState.autoCycleEnabled = false;
        fxState.cycleElapsed = 0;
        updateTabProgressBars(tabBars, fxState.activeDishKey, 0);
        webglBridge?.resetAssembly?.();
        syncPhase("assembling");

        const glState = webglBridge?.state;
        const projCenter = webglBridge ? webglBridge.projectPoint(0, 0, 0) : { uvX: 0.68, uvY: 0.54 };
        const activeCount = (glState?.width || window.innerWidth) < 768 ? MOBILE_SPARKS : MAX_SPARKS;

        if (prefersReducedMotion || !hasGsap) {
            if (glState) {
                glState.fireIntensity = 1;
                glState.form = 1;
                glState.peel = 0;
                glState.seamHeat = 0.04;
            }
            fxState.steamAlpha = 1;
            fxState.labelsAlpha = 1;
            fxState.ringAlpha = 0;
            syncPhase("shown");
            fxState.autoCycleEnabled = true;
            animateHeadlineWords(heroSection, true);
            animateDishNameChars(heroSection, true);
            return;
        }

        const tl = window.gsap.timeline();

        // 0.00 s: fire + sparks + blurred headline
        tl.add(() => {
            if (glState) {
                glState.fireIntensity = fromReplay ? 0.35 : 0.1;
                glState.form = 0;
                glState.peel = 0;
            }
            fxState.steamAlpha = 0;
            fxState.labelsAlpha = 0;
            fxState.ringAlpha = 0;
            triggerSparkBurst(sparkPool, activeCount, projCenter.uvX, Math.max(0.18, projCenter.uvY - 0.15), 0.72);
            animateHeadlineWords(heroSection, false);
        }, 0);

        if (glState) {
            tl.to(glState, { fireIntensity: 1, duration: 0.65, ease: "power2.out" }, 0);
            // 0.02 s: linear uForm 0 -> 1 over 1.7 s (all 8 pinwheel wedges settle by 1.72 s)
            tl.to(glState, {
                form: 1,
                duration: 1.7,
                ease: "none",
                onComplete: () => {
                    glState.form = 1;
                    webglBridge?.triggerSilenceAndSheen?.();
                    console.info(`[HeroFX] Intro assembly complete (${fxState.activeDishKey}): uForm = ${glState.form.toFixed(3)}`);
                }
            }, 0.02);
        }

        // ~1.15 s: flash + landing ring burst + radial sparks + per-letter dish title
        tl.add(() => {
            const center = webglBridge ? webglBridge.projectPoint(0, 0, 0) : projCenter;
            triggerRingBurst();
            triggerSparkBurst(sparkPool, activeCount, center.uvX, center.uvY, 1.08);
            animateDishNameChars(heroSection, false);
        }, 1.15);

        // 1.20 s: steam quad fades in
        tl.to(fxState, { steamAlpha: 1, duration: 0.85, ease: "power2.out" }, 1.2);

        // 1.72 s: telemetry pinned labels fade in + enter shown state
        tl.to(fxState, { labelsAlpha: 1, duration: 0.52, ease: "power2.out" }, 1.72);
        tl.add(() => {
            syncPhase("shown");
        }, 1.75);

        // 2.10 s: enable 6 s auto-cycle timer
        tl.add(() => {
            fxState.cycleElapsed = 0;
            fxState.autoCycleEnabled = true;
        }, 2.1);

        introTl = tl;
    }

    // Dish cycle: wedges peel away clockwise -> sparks burst + swap texture -> assemble (uForm 0->1 over 1.7s)
    function switchDishSequence(nextKey) {
        if (!nextKey || nextKey === fxState.activeDishKey) return;
        if (fxState.phase === "assembling" || fxState.phase === "exploding") return;

        fxState.activeDishKey = nextKey;
        fxState.cycleElapsed = 0;
        updateTabProgressBars(tabBars, nextKey, 0);
        updatePinnedLabelTexts(labelsDom, nextKey);

        const glState = webglBridge?.state;
        const activeCount = (glState?.width || window.innerWidth) < 768 ? MOBILE_SPARKS : MAX_SPARKS;

        if (prefersReducedMotion || !hasGsap || !webglBridge) {
            webglBridge?.setDishImmediate(nextKey);
            if (glState) {
                glState.form = 1;
                glState.peel = 0;
                glState.seamHeat = 0.04;
            }
            syncPhase("shown");
            animateDishNameChars(heroSection, prefersReducedMotion);
            return;
        }

        if (introTl) introTl.kill();
        if (switchTl) switchTl.kill();

        syncPhase("exploding");
        fxState.autoCycleEnabled = true;
        webglBridge.resetPeel?.();

        const tl = window.gsap.timeline();

        // Phase A: wedges peel away clockwise over 0.62s
        tl.to(fxState, { steamAlpha: 0.1, labelsAlpha: 0, duration: 0.22, ease: "power1.out" }, 0);
        tl.to(glState, { peel: 1, duration: 0.62, ease: "none" }, 0);

        // Phase B: burst sparks, swap texture, reset uForm=0 -> assembling
        tl.add(() => {
            const center = webglBridge.projectPoint(0, 0, 0);
            triggerSparkBurst(sparkPool, activeCount, center.uvX, center.uvY, 1.0);
            webglBridge.setDishImmediate(nextKey);
            glState.form = 0;
            glState.peel = 0;
            webglBridge.resetAssembly?.();
            syncPhase("assembling");
            animateDishNameChars(heroSection, false);
        }, 0.64);

        // Phase C: assemble next dish pinwheel slices uForm 0 -> 1 over 1.7 s -> silence & sheen
        tl.to(glState, {
            form: 1,
            duration: 1.7,
            ease: "none",
            onComplete: () => {
                glState.form = 1;
                webglBridge.triggerSilenceAndSheen?.();
                console.info(`[HeroFX] Cycle assembly complete (${nextKey}): uForm = ${glState.form.toFixed(3)}`);
            }
        }, 0.64);

        // Landing ring burst (~1.15s into assembly), steam & labels
        tl.add(() => {
            triggerRingBurst();
        }, 1.79);
        tl.to(fxState, { steamAlpha: 1, duration: 0.75, ease: "power2.out" }, 1.84);
        tl.to(fxState, { labelsAlpha: 1, duration: 0.48, ease: "power2.out" }, 2.34);
        tl.add(() => {
            syncPhase("shown");
        }, 2.36);

        switchTl = tl;
    }

    function serveNextDish() {
        if (fxState.phase === "assembling" || fxState.phase === "exploding") return;
        const idx = activeDishOrder.indexOf(fxState.activeDishKey);
        const nextKey = activeDishOrder[(idx + 1) % activeDishOrder.length];
        const nextTab = heroSection.querySelector(`[data-hero-dish-tab="${nextKey}"]`);
        nextTab?.click();
    }

    function onTickFrame(dt, nowWallMs) {
        const realGapMs = nowWallMs - fxState.lastWallMs;
        fxState.lastWallMs = nowWallMs;

        if (realGapMs > 1500 && isNearTop() && (nowWallMs - fxState.lastAutoReplayWallMs > 600)) {
            fxState.lastAutoReplayWallMs = nowWallMs;
            if (fxState.phase === "shown" || fxState.phase === "idle") {
                playIntroTimeline(true);
                return;
            }
        }

        const modalOrDrawerOpen = Boolean(document.querySelector(".brasa-modal-backdrop.open, .cart-drawer.open, .search-backdrop.open, .acc-drawer.open"));
        if (fxState.autoCycleEnabled && !prefersReducedMotion && !fxState.isHoveringStage && fxState.phase === "shown" && !modalOrDrawerOpen) {
            fxState.cycleElapsed += dt;
            const progress = fxState.cycleElapsed / CYCLE_SECONDS;
            updateTabProgressBars(tabBars, fxState.activeDishKey, progress);
            if (fxState.cycleElapsed >= CYCLE_SECONDS) {
                fxState.cycleElapsed = 0;
                serveNextDish();
            }
        }

        const glState = webglBridge?.state;
        const activeCount = (glState?.width || window.innerWidth) < 768 ? MOBILE_SPARKS : MAX_SPARKS;
        const aspect = glState ? Math.max(0.5, glState.width / Math.max(1, glState.height)) : 1.6;
        const mouseX = glState?.mouseX ?? 0.65;
        const mouseY = glState?.mouseY ?? 0.46;
        const pointerInside = Boolean(glState?.pointerInside);
        const timeSec = glState?.elapsed ?? (nowWallMs * 0.001);

        const data = sparkPool.vertexData;
        for (let i = 0; i < activeCount; i += 1) {
            const p = sparkPool.particles[i];
            p.life += dt;
            if (p.life >= p.maxLife || p.y > 1.08 || p.x < -0.06 || p.x > 1.06) {
                resetSpark(p, i, false);
            }

            p.vx += Math.sin(timeSec * 1.9 + p.phase) * 0.05 * dt;
            p.vx *= 1 - Math.min(0.4, dt * 1.4);

            if (pointerInside) {
                const dx = p.x - mouseX;
                const dy = p.y - mouseY;
                const dist = Math.hypot(dx * aspect, dy);
                if (dist > 0.001 && dist < 0.22) {
                    const push = (1 - dist / 0.22) * dt * 2.4;
                    p.vx += (dx / dist) * push;
                    p.vy += (dy / dist) * push + push * 0.35;
                }
            }

            p.x += p.vx * dt;
            p.y += p.vy * dt;

            const lifeNorm = p.life / p.maxLife;
            const alpha = Math.sin(Math.min(1, lifeNorm) * Math.PI) * 0.85;

            const offset = i * 5;
            data[offset] = p.x;
            data[offset + 1] = p.y;
            data[offset + 2] = p.size;
            data[offset + 3] = alpha;
            data[offset + 4] = p.heat;
        }
    }

    function onPostPlateDraw(gl2, glState) {
        if (!steamProgram || !ringProgram || !sparkProgram || !webglBridge) return;

        const projCenter = webglBridge.projectPoint(0, 0, 0);
        const radiusNdcX = (glState.plateRadiusPx * 2) / Math.max(1, glState.width);
        const radiusNdcY = (glState.plateRadiusPx * 2) / Math.max(1, glState.height);
        const accentR = glState.accentR;
        const accentG = glState.accentG;
        const accentB = glState.accentB;

        gl2.disable(gl2.DEPTH_TEST);
        gl2.depthMask(false);

        // 1. Steam quad (premultiplied alpha normal blend)
        if (fxState.steamAlpha > 0.01 && glState.form > 0.65) {
            gl2.blendFunc(gl2.ONE, gl2.ONE_MINUS_SRC_ALPHA);
            gl2.useProgram(steamProgram);
            gl2.bindBuffer(gl2.ARRAY_BUFFER, quadBuf);
            if (steamLoc.aPos >= 0) {
                gl2.enableVertexAttribArray(steamLoc.aPos);
                gl2.vertexAttribPointer(steamLoc.aPos, 2, gl2.FLOAT, false, 0, 0);
            }
            gl2.uniform2f(steamLoc.uCenterNdc, projCenter.ndcX, projCenter.ndcY + radiusNdcY * 0.32);
            gl2.uniform2f(steamLoc.uHalfSizeNdc, radiusNdcX * 1.15, radiusNdcY * 1.35);
            gl2.uniform1f(steamLoc.uTime, glState.elapsed);
            gl2.uniform1f(steamLoc.uSteamAlpha, fxState.steamAlpha * Math.min(1, (glState.form - 0.65) * 3));
            gl2.uniform3f(steamLoc.uAccent, accentR, accentG, accentB);
            gl2.drawArrays(gl2.TRIANGLES, 0, 6);
        }

        // 2. Landing ring burst (additive premultiplied blend)
        if (fxState.ringAlpha > 0.01) {
            gl2.blendFunc(gl2.ONE, gl2.ONE);
            gl2.useProgram(ringProgram);
            gl2.bindBuffer(gl2.ARRAY_BUFFER, quadBuf);
            if (ringLoc.aPos >= 0) {
                gl2.enableVertexAttribArray(ringLoc.aPos);
                gl2.vertexAttribPointer(ringLoc.aPos, 2, gl2.FLOAT, false, 0, 0);
            }
            gl2.uniform2f(ringLoc.uCenterNdc, projCenter.ndcX, projCenter.ndcY);
            gl2.uniform2f(ringLoc.uHalfSizeNdc, radiusNdcX * 1.65, radiusNdcY * 1.65);
            gl2.uniform1f(ringLoc.uRingProgress, fxState.ringProgress);
            gl2.uniform1f(ringLoc.uRingAlpha, fxState.ringAlpha);
            gl2.uniform3f(ringLoc.uAccent, accentR, accentG, accentB);
            gl2.drawArrays(gl2.TRIANGLES, 0, 6);
        }

        // 3. Additive sparks with cursor push
        const activeCount = glState.width < 768 ? MOBILE_SPARKS : MAX_SPARKS;
        gl2.blendFunc(gl2.ONE, gl2.ONE);
        gl2.useProgram(sparkProgram);
        gl2.bindBuffer(gl2.ARRAY_BUFFER, sparkBuf);
        gl2.bufferSubData(gl2.ARRAY_BUFFER, 0, sparkPool.vertexData.subarray(0, activeCount * 5));

        const stride = 5 * 4;
        if (sparkLoc.aPos >= 0) {
            gl2.enableVertexAttribArray(sparkLoc.aPos);
            gl2.vertexAttribPointer(sparkLoc.aPos, 2, gl2.FLOAT, false, stride, 0);
        }
        if (sparkLoc.aSize >= 0) {
            gl2.enableVertexAttribArray(sparkLoc.aSize);
            gl2.vertexAttribPointer(sparkLoc.aSize, 1, gl2.FLOAT, false, stride, 8);
        }
        if (sparkLoc.aAlpha >= 0) {
            gl2.enableVertexAttribArray(sparkLoc.aAlpha);
            gl2.vertexAttribPointer(sparkLoc.aAlpha, 1, gl2.FLOAT, false, stride, 12);
        }
        if (sparkLoc.aHeat >= 0) {
            gl2.enableVertexAttribArray(sparkLoc.aHeat);
            gl2.vertexAttribPointer(sparkLoc.aHeat, 1, gl2.FLOAT, false, stride, 16);
        }
        gl2.uniform1f(sparkLoc.uDpr, glState.dpr || 1);
        gl2.uniform3f(sparkLoc.uAccent, accentR, accentG, accentB);
        gl2.drawArrays(gl2.POINTS, 0, activeCount);

        // Strictly restore depth test, depth mask & normal premultiplied blending so additive blending cannot leak into next plate draw
        gl2.depthMask(true);
        gl2.enable(gl2.DEPTH_TEST);
        gl2.blendFunc(gl2.ONE, gl2.ONE_MINUS_SRC_ALPHA);

        if (labelsDom) {
            const formGate = Math.max(0, Math.min(1, (glState.form - 0.55) * 2.2));
            updatePinnedLabelsLayout(labelsDom, webglBridge, glState, fxState.labelsAlpha * formGate);
        }
    }

    function connectToHeroGl() {
        if (!window.BrasaHeroGL?.attachFxController || webglBridge) return false;
        webglBridge = window.BrasaHeroGL.attachFxController({
            onTick: onTickFrame,
            onPostPlateDraw,
            emitRimSparks,
            reinitSubPasses: () => initWebGlSubPasses(webglBridge),
            replay: () => playIntroTimeline(true)
        });
        if (!initWebGlSubPasses(webglBridge)) {
            return false;
        }
        playIntroTimeline(false);
        return true;
    }

    if (!connectToHeroGl()) {
        window.addEventListener("brasa:heroGlReady", () => {
            connectToHeroGl();
        }, { once: true });

        if (heroSection.classList.contains("hero-webgl-fallback")) {
            playIntroTimeline(false);
            if (hasGsap && window.gsap?.ticker) {
                window.gsap.ticker.add((t, deltaMs) => {
                    onTickFrame(Math.min(0.05, (deltaMs || 16.6) * 0.001), performance.now());
                });
            }
        }
    }

    // Interactions & guards
    const dishCard = heroSection.querySelector("[data-hero-dish-card]");
    const plateHit = heroSection.querySelector(".hero-plate-frame");

    dishCard?.addEventListener("mouseenter", () => { fxState.isHoveringStage = true; });
    dishCard?.addEventListener("mouseleave", () => { fxState.isHoveringStage = false; });

    if (plateHit) {
        plateHit.setAttribute("role", "button");
        plateHit.setAttribute("tabindex", "0");
        plateHit.addEventListener("click", (e) => {
            e.preventDefault();
            if (fxState.phase === "assembling" || fxState.phase === "exploding") return;
            serveNextDish();
        });
        plateHit.addEventListener("keydown", (e) => {
            if (e.key === "Enter" || e.key === " ") {
                e.preventDefault();
                if (fxState.phase === "assembling" || fxState.phase === "exploding") return;
                serveNextDish();
            }
        });
    }

    window.addEventListener("brasa:heroDishChanged", (e) => {
        const nextKey = e?.detail?.key;
        if (!nextKey || nextKey === fxState.activeDishKey) return;
        switchDishSequence(nextKey);
    });

    window.addEventListener("brasa:lang", () => {
        updatePinnedLabelTexts(labelsDom, fxState.activeDishKey);
        animateHeadlineWords(heroSection, prefersReducedMotion);
        animateDishNameChars(heroSection, prefersReducedMotion);
    });

    heroSection.querySelector("[data-hero-replay]")?.addEventListener("click", () => {
        if (fxState.phase === "assembling" || fxState.phase === "exploding") return;
        playIntroTimeline(true);
    });

    document.addEventListener("keydown", (e) => {
        if (e.metaKey || e.ctrlKey || e.altKey) return;
        const tag = (e.target?.tagName || "").toUpperCase();
        if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT" || e.target?.isContentEditable) return;
        if (e.code === "KeyR") {
            if (fxState.phase === "shown" || fxState.phase === "idle") {
                playIntroTimeline(true);
            }
        }
    });

    document.addEventListener("visibilitychange", () => {
        if (!document.hidden && isNearTop()) {
            const now = performance.now();
            if (now - fxState.lastAutoReplayWallMs > 600 && (fxState.phase === "shown" || fxState.phase === "idle")) {
                fxState.lastAutoReplayWallMs = now;
                playIntroTimeline(true);
            }
        }
    });

    document.addEventListener("resume", () => {
        if (isNearTop()) {
            const now = performance.now();
            if (now - fxState.lastAutoReplayWallMs > 600 && (fxState.phase === "shown" || fxState.phase === "idle")) {
                fxState.lastAutoReplayWallMs = now;
                playIntroTimeline(true);
            }
        }
    });

    window.addEventListener("pageshow", (e) => {
        if (e.persisted && isNearTop() && (fxState.phase === "shown" || fxState.phase === "idle")) {
            playIntroTimeline(true);
        }
    });
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", bootHeroFx);
} else {
    bootHeroFx();
}
