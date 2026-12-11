// File: wwwroot/js/hero-gl.js
// Dual-canvas raw WebGL hero engine (no Three.js) driven by a single gsap.ticker loop.
// Canvas 1: half-resolution FBM hearth fire, dish accent glow, projected plate shadow, cursor aura, vignette.
// Canvas 2: 8 pizza-slice wedges (45 deg each) x 4 rings [0, .35, .62, .84, 1], angularly tessellated arcs,
//           per-vertex aLocal/aCenter/aTiming/aPolar/aRand/aWedge, pinwheel spiral assembly (uForm 0->1 over 1.7s),
//           per-wedge landing flash + 1.02->1.0 plate bump (120ms) + rim sparks, 120ms silence -> glossy sheen + seam cool,
//           idle slice lift (every 2.2s, 600ms hold) + polar cursor hover lift, clockwise peel-away switch,
//           additive cheese-pull strands on Pizza dish, shared projection (rotateX -0.46, cursor +-0.3, camZ 3.4 radii),
//           ?debug HUD overlay toggled by KeyD (removed cleanly when ?debug absent).

const CAM_Z = 3.4;
const BASE_TILT_X = -0.46;
const CURSOR_TILT_MAX = 0.3;
const DPR_CAP = 1.5;

const WEDGE_COUNT = 8;
const RING_RADII = [0, 0.35, 0.62, 0.84, 1.0];
const RINGS_COUNT = 4;
const TOTAL_PIECES = WEDGE_COUNT * RINGS_COUNT; // 32

const TEXTURE_CROP_SIZE = 1024;
const AUTO_CYCLE_SECONDS = 6.0;
const IDLE_LIFT_INTERVAL_S = 2.2;
const IDLE_LIFT_HOLD_S = 0.6;

const DEFAULT_DISH_META = {
    ribeye: { unsplashId: "1546964124-0cce460f38ef", accentHex: "#ff6a1f", cropX: 0.5, cropY: 0.5, cropR: 0.46 },
    octopus: { unsplashId: "1535980156496-87fc2cfcb832", accentHex: "#f97316", cropX: 0.52, cropY: 0.48, cropR: 0.46 },
    lobster: { unsplashId: "1593854989775-ae5e4d9e49e9", accentHex: "#fb923c", cropX: 0.5, cropY: 0.52, cropR: 0.45 },
    pizza: { unsplashId: "1592229005296-735b0f6c0722", accentHex: "#ff4f3a", cropX: 0.5, cropY: 0.56, cropR: 0.45 }
};

const DISH_TELEMETRY = {
    en: {
        ribeye: ["450°C White Oak", "35-Day Dry Aged", "Bone-Marrow Glaze"],
        octopus: ["320°C Radiant Coal", "Smoked Paprika", "Preserved Lemon"],
        lobster: ["180°C Fruit Smoke", "Wild Morel Butter", "Charred Citrus"],
        pizza: ["480°C Brick Hearth", "72h Sourdough", "San Marzano & Basil"]
    },
    az: {
        ribeye: ["450°C Ağ Palıd", "35 Gün Yetişdirilmiş", "Sümük İliyi Şirəsi"],
        octopus: ["320°C Kəhrəba Köz", "Tüstülü Paprika", "Qovrulmuş Limon"],
        lobster: ["180°C Meyvə Tüstüsü", "Quzuqarnı Yağı", "Közləmə Sitrus"],
        pizza: ["480°C Kərpic Sobası", "72 Saat Xəmir", "San Marzano & Reyhan"]
    },
    ru: {
        ribeye: ["450°C Белый дуб", "35 дней выдержки", "С костным мозгом"],
        octopus: ["320°C Жар углей", "Копчёная паприка", "Лимон конфи"],
        lobster: ["180°C Фруктовый дым", "Масло со сморчками", "Обожжённый цитрус"],
        pizza: ["480°C Каменный под", "Закваска 72ч", "Томаты и базилик"]
    }
};

// ============================================================================
// GLSL SHADERS — CANVAS 1 (Half-Resolution Hearth Fire Atmosphere)
// ============================================================================

const FIRE_VERT_GLSL = `
attribute vec2 aPos;
varying vec2 vUv;

void main() {
    vUv = aPos * 0.5 + 0.5;
    gl_Position = vec4(aPos, 0.0, 1.0);
}
`;

const FIRE_FRAG_GLSL = `
precision highp float;

varying vec2 vUv;

uniform float uTime;
uniform vec2 uRes;
uniform vec2 uMouse;
uniform vec3 uAccent;
uniform vec4 uPlateScreen;
uniform float uExplode;
uniform float uLift;
uniform float uFireIntensity;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.43);
    return fract(p.x * p.y);
}

float valueNoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);

    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));

    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.52;
    mat2 rot = mat2(0.80, -0.60, 0.60, 0.80);
    for (int i = 0; i < 5; i++) {
        v += amp * valueNoise(p);
        p = rot * p * 2.04 + vec2(1.7, -uTime * 0.14);
        amp *= 0.5;
    }
    return v;
}

void main() {
    float aspect = max(0.5, uRes.x / max(1.0, uRes.y));
    vec2 uv = vUv;
    vec2 st = (uv - 0.5) * vec2(aspect, 1.0);

    vec2 flowUv = vec2(st.x * 2.15, st.y * 2.45 - uTime * 0.42);
    float warp = fbm(flowUv + vec2(0.0, -uTime * 0.22));
    float flame = fbm(flowUv * 1.4 + vec2(warp * 1.35, -uTime * 0.36));

    float floorHeat = smoothstep(0.62, -0.46, st.y);
    float fireField = clamp((flame * 1.18 + warp * 0.48 - 0.34) * (0.42 + floorHeat * 0.88), 0.0, 1.25);

    vec2 sparkGrid = st * vec2(22.0, 14.0) - vec2(sin(uTime * 0.5) * 0.4, uTime * 2.1);
    vec2 sgId = floor(sparkGrid);
    vec2 sgLocal = fract(sparkGrid) - 0.5;
    float sparkRnd = hash21(sgId);
    float sparkVisible = step(0.935, sparkRnd);
    vec2 sparkJitter = vec2(hash21(sgId + 9.1) - 0.5, hash21(sgId + 3.7) - 0.5) * 0.55;
    float spark = sparkVisible * smoothstep(0.22, 0.02, length(sgLocal - sparkJitter))
        * (0.55 + 0.45 * sin(uTime * 5.2 + sparkRnd * 40.0));

    vec3 colObsidian = vec3(0.047, 0.035, 0.027);
    vec3 colCoal = vec3(0.42, 0.11, 0.03);
    vec3 colBurnt = vec3(0.768, 0.314, 0.102);
    vec3 colHot = vec3(1.0, 0.82, 0.55);

    vec3 col = colObsidian;
    col = mix(col, colCoal, smoothstep(0.14, 0.52, fireField));
    col = mix(col, mix(colBurnt, uAccent, 0.55), smoothstep(0.42, 0.86, fireField));
    col = mix(col, colHot, smoothstep(0.86, 1.22, fireField) * 0.72);
    col += mix(uAccent, colHot, 0.5) * spark * 0.78;

    vec2 plateCenter = uPlateScreen.xy;
    float plateR = max(0.08, uPlateScreen.z);
    vec2 dPlate = (uv - plateCenter) * vec2(aspect, 1.0);
    float plateDist = length(dPlate);

    float accentGlow = exp(-pow(plateDist / (plateR * 1.48), 2.0)) * (0.34 + uExplode * 0.55 + uLift * 0.18);
    col += uAccent * accentGlow;

    vec2 dMouse = (uv - uMouse) * vec2(aspect, 1.0);
    float cursorGlow = exp(-dot(dMouse, dMouse) * 14.5) * 0.24;
    col += mix(uAccent, colHot, 0.35) * cursorGlow;

    vec2 shadowOffset = (plateCenter - uMouse) * 0.032 + vec2(0.0, -0.028 - uLift * 0.022);
    vec2 dShadow = ((uv - (plateCenter + shadowOffset)) * vec2(aspect, 1.0))
        / vec2(plateR * (1.02 + uLift * 0.12), plateR * (0.86 + uLift * 0.1));
    float shadowMask = (1.0 - smoothstep(0.45, 1.15, length(dShadow))) * clamp(uPlateScreen.w, 0.0, 1.0);
    col *= (1.0 - shadowMask * 0.64);

    float leftDim = smoothstep(0.56, 0.06, uv.x) * 0.34;
    float vig = smoothstep(1.18, 0.34, length((uv - 0.5) * vec2(aspect * 0.72, 1.05)));
    col *= (0.42 + 0.58 * vig) * (1.0 - leftDim);
    col = mix(colObsidian, col, clamp(uFireIntensity, 0.0, 1.6));

    gl_FragColor = vec4(col, 1.0);
}
`;

// ============================================================================
// GLSL SHADERS — CANVAS 2 (8 Pizza-Slice Wedges x 4 Rings)
// ============================================================================

const PLATE_VERT_GLSL = `
attribute vec2 aLocal;
attribute vec2 aCenter;
attribute vec4 aTiming; // x: delay, y: spinAxisAngle, z: spinAmount (+-3..9), w: startDepth (+2 or -3..-5)
attribute vec4 aPolar;  // x: r0, y: r1, z: a0, w: span
attribute vec2 aRand;   // x: outwardPushFactor, y: spiralJitter
attribute float aWedge; // 0..7 wedge index

varying vec2 vDiscPos;
varying vec4 vPolar;
varying vec3 vNormal;
varying float vPieceEase;
varying float vPieceAlpha;
varying float vWedgeIdx;
varying float vWedgeLift;

uniform vec2 uRes;
uniform vec2 uCenterNdc;
uniform float uRadiusNdcY;
uniform float uForm;
uniform float uPeel;
uniform float uTiltX;
uniform float uTiltY;
uniform float uLift;
uniform float uBump;
uniform float uLiftWedge;
uniform float uLiftAmount;
uniform float uHoverWedge;
uniform float uHoverAmount;

vec2 rot2d(vec2 p, float a) {
    float c = cos(a);
    float s = sin(a);
    return vec2(p.x * c - p.y * s, p.x * s + p.y * c);
}

vec3 rotateAxisAngle(vec3 v, vec3 axis, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1.0 - c);
}

float wrappedIndexDist(float a, float b) {
    float d = abs(a - b);
    return min(d, 8.0 - d);
}

float computeWedgeLift(float wIdx) {
    float idle = (wrappedIndexDist(wIdx, uLiftWedge) < 0.25) ? uLiftAmount : 0.0;
    float dHover = wrappedIndexDist(wIdx, uHoverWedge);
    float hoverWeight = (dHover < 0.25) ? 1.0 : (dHover < 1.25 ? 0.34 : 0.0);
    return clamp(max(idle, hoverWeight * uHoverAmount), 0.0, 1.0);
}

void main() {
    float aspect = max(0.5, uRes.x / max(1.0, uRes.y));

    // 1. Pinwheel spiral assembly: p = clamp((uForm - delay * .55) / .45, 0, 1)
    float delay = aTiming.x;
    float p = clamp((uForm - delay * 0.55) / 0.45, 0.0, 1.0);
    float u = p - 1.0;
    float c1 = 1.70158;
    float c3 = c1 + 1.0;
    float e = 1.0 + c3 * (u * u * u) + c1 * (u * u);

    // 2. Clockwise peel-away when switching dishes (uPeel 0 -> 1)
    float cwOrder = mod(8.0 - aWedge, 8.0);
    float peelDelay = cwOrder * 0.075;
    float peelP = clamp((uPeel - peelDelay) / 0.40, 0.0, 1.0);
    float peelEase = peelP * peelP;

    // 3. Spin around shard/piece random in-plane axis
    vec3 spinAxis = vec3(cos(aTiming.y), sin(aTiming.y), 0.0);
    float spinTheta = aTiming.z * (1.0 - e) + peelEase * (aTiming.z * 0.72);
    vec3 relRest = vec3(aLocal - aCenter, 0.0);
    vec3 rotRel = rotateAxisAngle(relRest, spinAxis, spinTheta);
    vec3 shardNormal = rotateAxisAngle(vec3(0.0, 0.0, 1.0), spinAxis, spinTheta);

    // 4. Pinwheel spiral trajectory from far outside & depth (+2 front or -3..-5 behind)
    float rem = 1.0 - e;
    float spiralAngle = rem * (2.65 + aRand.y * 1.15) - peelEase * 1.15;
    vec2 centerRadial = normalize(aCenter + vec2(cos(aPolar.z + aPolar.w * 0.5), sin(aPolar.z + aPolar.w * 0.5)) * 0.25 + vec2(0.0001));
    float pushDist = 1.65 + aRand.x * 1.35;
    vec2 farCenter = rot2d(aCenter + centerRadial * pushDist, spiralAngle);

    vec3 restPos = vec3(aCenter, 0.0) + rotRel;
    vec3 flightPos = vec3(farCenter, aTiming.w) + rotRel;
    vec3 localPos = mix(flightPos, restPos, e);

    // Peel-away lifts slice edge first then peels outward clockwise & fades
    vec2 peelDir = rot2d(centerRadial, -0.55);
    localPos += vec3(peelDir * (peelEase * (1.85 + aRand.x * 1.1)), peelEase * (0.45 + max(0.0, aTiming.w) * 0.35));

    // Crust rim thickness contour (ring r0=0.84..1.0 stands subtly proud)
    float rLocal = length(aLocal);
    float crustThickness = smoothstep(0.84, 1.0, rLocal) * 0.055 * clamp(e, 0.0, 1.0) * (1.0 - peelEase);
    localPos.z += crustThickness;

    // 5. Idle or cursor wedge lift (z +0.12, tilt 6 deg = 0.1047 rad toward camera)
    float wedgeLift = computeWedgeLift(aWedge) * step(0.995, p) * (1.0 - peelEase);
    if (wedgeLift > 0.001) {
        float midA = aPolar.z + aPolar.w * 0.5;
        vec3 tiltAxis = normalize(vec3(-sin(midA), cos(midA), 0.0));
        float tiltAngle = 0.10472 * wedgeLift;
        localPos = rotateAxisAngle(localPos, tiltAxis, -tiltAngle);
        localPos.z += 0.12 * wedgeLift;
        localPos.xy += vec2(cos(midA), sin(midA)) * (0.042 * wedgeLift);
        shardNormal = rotateAxisAngle(shardNormal, tiltAxis, -tiltAngle);
    }

    // 6. Identical projection to JS projectLocalToViewport (rotateX -0.46, cursor +-0.3, cam 3.4 radii, bump scale)
    float angleY = uTiltY;
    float cy = cos(angleY);
    float sy = sin(angleY);
    float x1 = localPos.x * cy + localPos.z * sy;
    float z1 = -localPos.x * sy + localPos.z * cy;
    float y1 = localPos.y;

    float angleX = ${BASE_TILT_X.toFixed(2)} + uTiltX;
    float cx = cos(angleX);
    float sx = sin(angleX);
    float y2 = y1 * cx + z1 * sx;
    float z2 = -y1 * sx + z1 * cx;
    float x2 = x1;

    float camZ = ${CAM_Z.toFixed(2)};
    float worldZ = z2 + uLift;
    float denom = max(0.55, camZ - worldZ);
    float scaleFactor = (camZ / denom) * (1.0 + uBump);

    float ndcX = uCenterNdc.x + (x2 * scaleFactor * uRadiusNdcY) / aspect;
    float ndcY = uCenterNdc.y + (y2 * scaleFactor * uRadiusNdcY);

    vec3 n1 = vec3(shardNormal.x * cy + shardNormal.z * sy, shardNormal.y, -shardNormal.x * sy + shardNormal.z * cy);
    vNormal = normalize(vec3(n1.x, n1.y * cx + n1.z * sx, -n1.y * sx + n1.z * cx));

    vDiscPos = aLocal;
    vPolar = aPolar;
    vPieceEase = clamp(e, 0.0, 1.25);
    vPieceAlpha = (1.0 - smoothstep(0.32, 1.0, peelEase)) * smoothstep(0.0, 0.08, p + 0.08);
    vWedgeIdx = aWedge;
    vWedgeLift = wedgeLift;

    float clipZ = clamp(-worldZ * 0.12, -0.92, 0.92);
    gl_Position = vec4(ndcX, ndcY, clipZ, 1.0);
}
`;

const PLATE_FRAG_GLSL = `
precision highp float;

varying vec2 vDiscPos;
varying vec4 vPolar;
varying vec3 vNormal;
varying float vPieceEase;
varying float vPieceAlpha;
varying float vWedgeIdx;
varying float vWedgeLift;

uniform sampler2D uTex;
uniform vec2 uCropCenter;
uniform float uCropRadius;
uniform vec3 uAccent;
uniform float uForm;
uniform float uPeel;
uniform float uHover;
uniform float uSeamHeat;
uniform float uSheenSweep;
uniform float uSheenAlpha;
uniform float uTime;
uniform vec2 uMouse;
uniform float uWedgeFlash[8];

float wrappedAngleDiff(float a, float b) {
    float d = a - b;
    return atan(sin(d), cos(d));
}

float readWedgeFlash(float idx) {
    float acc = 0.0;
    for (int i = 0; i < 8; i++) {
        if (abs(idx - float(i)) < 0.25) {
            acc = uWedgeFlash[i];
        }
    }
    return acc;
}

void main() {
    float r = length(vDiscPos);
    if (r > 1.002) discard;

    vec3 norm = normalize(vNormal);
    vec3 lightDir3 = normalize(vec3((uMouse.x - 0.5) * 1.4 + 0.35, (uMouse.y - 0.5) * 1.4 + 0.52, 0.92));
    bool isUnderside = (!gl_FrontFacing) || (norm.z < 0.0);

    vec3 col;
    float spinFlash = 0.0;

    if (isUnderside) {
        vec3 baseStone = vec3(0.07, 0.052, 0.042);
        float backDiff = max(0.0, dot(-norm, lightDir3));
        float backGlint = pow(backDiff, 6.0) * 0.24;
        float rimRing = smoothstep(0.80, 0.98, r);
        col = baseStone + vec3(0.08, 0.05, 0.035) * backDiff + uAccent * (rimRing * 0.08 + backGlint * 0.45);
    } else {
        vec2 uvCenter = vec2(uCropCenter.x, 1.0 - uCropCenter.y);
        vec2 uv = uvCenter + vDiscPos * uCropRadius;
        uv = clamp(uv, vec2(0.002), vec2(0.998));

        vec3 texColor = texture2D(uTex, uv).rgb;

        // Subtle sculptural bevel on raised crust rim (0.84 -> 1.0)
        float crustShade = smoothstep(0.84, 1.0, r);
        texColor = mix(texColor, vec3(0.075, 0.055, 0.045), crustShade * 0.62);

        // Specular flash driven by dynamic piece normal while spinning into place
        float ndl = max(0.0, dot(norm, lightDir3));
        float flightAmount = clamp(1.0 - smoothstep(0.85, 1.0, vPieceEase) + uPeel * 1.2, 0.0, 1.0);
        spinFlash = pow(ndl, 10.0) * flightAmount * 0.65;

        // Post-silence glossy sheen sweep across the settled plate
        float sweepDiag = vDiscPos.x * 0.72 + vDiscPos.y * 0.69;
        float sweepLine = mix(-1.35, 1.35, clamp(uSheenSweep, 0.0, 1.0));
        float sweepGlint = exp(-pow((sweepDiag - sweepLine) / 0.22, 2.0)) * uSheenAlpha;
        float baseSpecular = pow(max(0.0, dot(norm.xy + vDiscPos * 0.14, lightDir3.xy)), 3.0)
            * (0.14 + uHover * 0.12) * smoothstep(0.95, 1.0, uForm);

        float wedgeFlash = readWedgeFlash(vWedgeIdx);
        texColor += mix(uAccent, vec3(1.0, 0.9, 0.7), 0.55) * (wedgeFlash * 0.42 + spinFlash);
        texColor += vec3(1.0, 0.94, 0.87) * (sweepGlint * 0.34 + baseSpecular);

        float rimHighlight = smoothstep(0.88, 0.96, r) * (1.0 - smoothstep(0.96, 1.0, r));
        texColor += mix(uAccent, vec3(1.0, 0.86, 0.68), 0.45) * rimHighlight * (0.28 + uHover * 0.35 + vWedgeLift * 0.32);

        col = texColor;
    }

    // Wedge seams computed cleanly from polar radii (vPolar.xy) & 45-deg wedge angles (vPolar.zw)
    float r0 = vPolar.x;
    float r1 = vPolar.y;
    float a0 = vPolar.z;
    float span = vPolar.w;

    float dInnerR = abs(r - r0);
    float dOuterR = abs(r - r1);
    float ringSeamDist = (r0 <= 0.001) ? dOuterR : min(dInnerR, dOuterR);

    float theta = atan(vDiscPos.y, vDiscPos.x);
    float dAng0 = abs(wrappedAngleDiff(theta, a0)) * max(0.05, r);
    float dAng1 = abs(wrappedAngleDiff(theta, a0 + span)) * max(0.05, r);
    float wedgeSeamDist = min(dAng0, dAng1);

    float wedgeSeamMask = 1.0 - smoothstep(0.0, 0.015, wedgeSeamDist);
    float ringSeamMask = 1.0 - smoothstep(0.0, 0.011, ringSeamDist);

    float flightTrail = (1.0 - smoothstep(0.82, 1.0, vPieceEase)) * 1.25 + uPeel * 1.4;
    float liftGlow = vWedgeLift * 1.15;
    float wedgeFlashGlow = readWedgeFlash(vWedgeIdx) * 0.85;

    float activeWedgeHeat = max(uSeamHeat * 0.95, max(flightTrail, max(liftGlow, wedgeFlashGlow)));
    float activeRingHeat = max(uSeamHeat * 0.55, max(flightTrail * 0.85, wedgeFlashGlow * 0.6));

    float totalSeamGlow = clamp(wedgeSeamMask * activeWedgeHeat + ringSeamMask * activeRingHeat, 0.0, 1.5);
    vec3 moltenSeam = mix(uAccent, vec3(1.0, 0.88, 0.64), smoothstep(0.32, 1.05, totalSeamGlow));
    col += moltenSeam * totalSeamGlow * (isUnderside ? 0.7 : 1.0);

    float discAlpha = (1.0 - smoothstep(0.985, 1.002, r)) * clamp(vPieceAlpha, 0.0, 1.0);
    gl_FragColor = vec4(col * discAlpha, discAlpha);
}
`;

// ============================================================================
// GLSL SHADERS — CHEESE-PULL ADDITIVE STRANDS (Pizza Only on Lift)
// ============================================================================

const CHEESE_VERT_GLSL = `
attribute vec2 aNdc;
attribute vec2 aUv;
varying vec2 vUv;

void main() {
    vUv = aUv;
    gl_Position = vec4(aNdc, -0.15, 1.0);
}
`;

const CHEESE_FRAG_GLSL = `
precision highp float;

varying vec2 vUv;
uniform float uAlpha;

void main() {
    if (uAlpha <= 0.004) discard;
    float edgeDist = abs(vUv.y - 0.5) * 2.0;
    float widthTapering = 0.52 + 0.48 * pow(abs(vUv.x - 0.5) * 2.0, 1.4);
    float core = exp(-pow(edgeDist / max(0.18, widthTapering), 2.0));
    float endFade = smoothstep(0.0, 0.14, vUv.x) * smoothstep(1.0, 0.86, vUv.x);
    float a = core * (0.55 + 0.45 * endFade) * uAlpha * 0.82;
    if (a <= 0.002) discard;

    vec3 col = mix(vec3(1.0, 0.58, 0.22), vec3(1.0, 0.94, 0.72), core * (0.45 + 0.55 * (1.0 - endFade)));
    gl_FragColor = vec4(col * a, a);
}
`;

// ============================================================================
// 8-WEDGE x 4-RING GEOMETRY BUILDER
// Radii: [0, .35, .62, .84, 1], 8 wedges (45 deg), ceil(span*14) arc segs
// Attributes: aLocal(2), aCenter(2), aTiming(4), aPolar(4), aRand(2), aWedge(1)
// ============================================================================

function seededNoise(a, b, c) {
    const val = Math.sin((a + 1) * 127.1 + (b + 1) * 311.7 + (c + 1) * 74.7) * 43758.5453;
    return val - Math.floor(val);
}

function buildPlateShardsGeometry() {
    // 15 floats per vertex = 60 bytes stride
    const STRIDE_FLOATS = 15;
    const vertices = [];
    const indices = [];

    const globalOffset = seededNoise(9, 4, 2) * Math.PI * 2;
    const span = (Math.PI * 2) / WEDGE_COUNT; // PI/4 (45 deg)
    const segs = Math.max(4, Math.ceil(span * 14)); // 11 segments along arc

    function pushVertex(lx, ly, cx, cy, timing, polar, rand, wedgeIdx) {
        const idx = vertices.length / STRIDE_FLOATS;
        vertices.push(
            lx, ly,
            cx, cy,
            timing[0], timing[1], timing[2], timing[3],
            polar[0], polar[1], polar[2], polar[3],
            rand[0], rand[1],
            wedgeIdx
        );
        return idx;
    }

    for (let w = 0; w < WEDGE_COUNT; w += 1) {
        const a0 = globalOffset + w * span;
        const aMid = a0 + span * 0.5;
        const wedgeStartU = w * 0.07; // Wedge i starts at i * 0.07 (0.00 .. 0.49)

        for (let r = 0; r < RINGS_COUNT; r += 1) {
            const r0 = RING_RADII[r];
            const r1 = RING_RADII[r + 1];
            const rMid = r === 0 ? r1 * 0.55 : (r0 + r1) * 0.5;

            const cx = Math.cos(aMid) * rMid;
            const cy = Math.sin(aMid) * rMid;

            // Rim ring (r=3) lands first (+0.000), center tip (r=0) lands last (+0.055)
            // Target startU = wedgeStartU + ringLag (max = 0.49 + 0.055 = 0.545) -> delay = startU / 0.55 <= 1.0
            const ringLag = (1 - r / 3) * 0.052;
            const jitter = seededNoise(w, r, 1) * 0.005;
            const delay = Math.min(0.995, (wedgeStartU + ringLag + jitter) / 0.55);

            const spinAxisAngle = seededNoise(w, r, 2) * Math.PI * 2;
            const spinSign = seededNoise(w, r, 3) >= 0.5 ? 1 : -1;
            const spinAmount = spinSign * (3.0 + seededNoise(w, r, 4) * 6.0); // +-3..9 rad
            const startDepth = seededNoise(w, r, 5) < 0.35
                ? 2.0
                : -(3.0 + seededNoise(w, r, 6) * 2.0); // +2 or -3..-5

            const timing = [delay, spinAxisAngle, spinAmount, startDepth];
            const polar = [r0, r1, a0, span];
            const rand = [seededNoise(w, r, 7), seededNoise(w, r, 8)];

            if (r === 0) {
                const tipIdx = pushVertex(0, 0, cx, cy, timing, polar, rand, w);
                const arcStartIdx = tipIdx + 1;
                for (let k = 0; k <= segs; k += 1) {
                    const ang = a0 + (span * k) / segs;
                    pushVertex(Math.cos(ang) * r1, Math.sin(ang) * r1, cx, cy, timing, polar, rand, w);
                }
                for (let k = 0; k < segs; k += 1) {
                    indices.push(tipIdx, arcStartIdx + k, arcStartIdx + k + 1);
                }
            } else {
                const base = vertices.length / STRIDE_FLOATS;
                for (let k = 0; k <= segs; k += 1) {
                    const ang = a0 + (span * k) / segs;
                    const ca = Math.cos(ang);
                    const sa = Math.sin(ang);
                    pushVertex(ca * r0, sa * r0, cx, cy, timing, polar, rand, w);
                    pushVertex(ca * r1, sa * r1, cx, cy, timing, polar, rand, w);
                }
                for (let k = 0; k < segs; k += 1) {
                    const i0 = base + k * 2;
                    const o0 = i0 + 1;
                    const i1 = i0 + 2;
                    const o1 = i0 + 3;
                    indices.push(i0, o0, o1);
                    indices.push(i0, o1, i1);
                }
            }
        }
    }

    const vertexData = new Float32Array(vertices);
    const vertexCount = vertexData.length / STRIDE_FLOATS;
    return {
        vertexData,
        indices,
        vertexCount,
        indexCount: indices.length,
        shardCount: TOTAL_PIECES,
        strideFloats: STRIDE_FLOATS,
        strideBytes: STRIDE_FLOATS * 4,
        globalOffset,
        wedgeSpan: span
    };
}

// ============================================================================
// WEBGL HELPERS & TEXTURE PIPELINE (1024x1024 Crop + decode + POT Guard)
// ============================================================================

function compileShader(gl, type, source, name = "shader") {
    const shader = gl.createShader(type);
    if (!shader) {
        const msg = `[HeroGL] createShader failed for ${name}`;
        console.error(msg);
        throw new Error(msg);
    }
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    const log = gl.getShaderInfoLog(shader);
    if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
        console.error(`[HeroGL] Shader compile error (${name}):`, log || "(empty log)");
        gl.deleteShader(shader);
        throw new Error(`WebGL shader compile error (${name}): ${log}`);
    }
    if (log && log.trim()) {
        console.warn(`[HeroGL] Shader warning (${name}):`, log);
    }
    return shader;
}

function createProgram(gl, vertSrc, fragSrc, name = "program") {
    const vert = compileShader(gl, gl.VERTEX_SHADER, vertSrc, `${name}:vert`);
    const frag = compileShader(gl, gl.FRAGMENT_SHADER, fragSrc, `${name}:frag`);
    const program = gl.createProgram();
    if (!program) {
        gl.deleteShader(vert);
        gl.deleteShader(frag);
        throw new Error(`[HeroGL] createProgram failed (${name})`);
    }
    gl.attachShader(program, vert);
    gl.attachShader(program, frag);
    gl.linkProgram(program);
    const log = gl.getProgramInfoLog(program);
    gl.deleteShader(vert);
    gl.deleteShader(frag);

    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
        console.error(`[HeroGL] Program link error (${name}):`, log || "(empty log)");
        gl.deleteProgram(program);
        throw new Error(`WebGL program link error (${name}): ${log}`);
    }
    if (log && log.trim()) {
        console.warn(`[HeroGL] Program link warning (${name}):`, log);
    }
    return program;
}

function isPowerOfTwo(value) {
    return value > 0 && (value & (value - 1)) === 0;
}

function hexToRgb01(hex) {
    const clean = (hex || "#ff6a1f").replace("#", "");
    if (clean.length !== 6) return [1.0, 0.416, 0.122];
    const num = parseInt(clean, 16);
    if (Number.isNaN(num)) return [1.0, 0.416, 0.122];
    return [
        ((num >> 16) & 255) / 255,
        ((num >> 8) & 255) / 255,
        (num & 255) / 255
    ];
}

function createProceduralFallbackCanvas(accentHex) {
    const c = document.createElement("canvas");
    c.width = 512;
    c.height = 512;
    const ctx = c.getContext("2d");
    const grad = ctx.createRadialGradient(256, 256, 24, 256, 256, 256);
    grad.addColorStop(0, accentHex || "#ff6a1f");
    grad.addColorStop(0.55, "#5c2714");
    grad.addColorStop(0.88, "#1c1410");
    grad.addColorStop(1, "#0c0907");
    ctx.fillStyle = grad;
    ctx.fillRect(0, 0, 512, 512);
    return c;
}

function cropImageTo1024Canvas(img) {
    const canvas = document.createElement("canvas");
    canvas.width = TEXTURE_CROP_SIZE;
    canvas.height = TEXTURE_CROP_SIZE;
    const ctx = canvas.getContext("2d");
    const sw = img.naturalWidth || img.width || TEXTURE_CROP_SIZE;
    const sh = img.naturalHeight || img.height || TEXTURE_CROP_SIZE;
    const side = Math.min(sw, sh);
    const sx = Math.max(0, (sw - side) * 0.5);
    const sy = Math.max(0, (sh - side) * 0.5);
    ctx.drawImage(img, sx, sy, side, side, 0, 0, TEXTURE_CROP_SIZE, TEXTURE_CROP_SIZE);
    return canvas;
}

function createDecodedDishLoader(dishConfigs, onDishReady) {
    const sources = new Map();

    dishConfigs.forEach((cfg) => {
        const placeholder = createProceduralFallbackCanvas(cfg.accentHex);
        sources.set(cfg.key, {
            source: placeholder,
            width: placeholder.width,
            height: placeholder.height,
            isFallback: true
        });

        if (!cfg.unsplashId) return;

        const img = new Image();
        img.crossOrigin = "anonymous";
        const url = `https://images.unsplash.com/photo-${cfg.unsplashId}?w=1024&h=1024&q=84&auto=format&fit=crop`;

        const finalize = async () => {
            try {
                if (typeof img.decode === "function") {
                    await img.decode();
                }
                const cropCanvas = cropImageTo1024Canvas(img);
                sources.set(cfg.key, {
                    source: cropCanvas,
                    width: cropCanvas.width,
                    height: cropCanvas.height,
                    isFallback: false
                });
                onDishReady?.(cfg.key);
            } catch (err) {
                console.warn(`[HeroGL] Image decode skipped for ${cfg.key}:`, err?.message || err);
            }
        };

        img.onload = () => finalize();
        img.onerror = () => console.warn(`[HeroGL] Failed to load CORS image for dish "${cfg.key}"`);
        img.src = url;
    });

    return sources;
}

function expandIndexedToNonIndexed(geometry) {
    const { vertexData, indices, strideFloats } = geometry;
    const expanded = new Float32Array(indices.length * strideFloats);
    for (let i = 0; i < indices.length; i += 1) {
        const srcOffset = indices[i] * strideFloats;
        expanded.set(vertexData.subarray(srcOffset, srcOffset + strideFloats), i * strideFloats);
    }
    return expanded;
}

// ============================================================================
// SHARED PROJECTION MATH & INVERSE CURSOR POLAR HELPER (No Raycasting)
// ============================================================================

export function projectLocalToViewport(lx, ly, lz, state) {
    const width = Math.max(1, state.width);
    const height = Math.max(1, state.height);
    const aspect = width / height;

    const angleY = state.tiltY;
    const cy = Math.cos(angleY);
    const sy = Math.sin(angleY);
    const x1 = lx * cy + lz * sy;
    const z1 = -lx * sy + lz * cy;
    const y1 = ly;

    const angleX = BASE_TILT_X + state.tiltX;
    const cx = Math.cos(angleX);
    const sx = Math.sin(angleX);
    const y2 = y1 * cx + z1 * sx;
    const z2 = -y1 * sx + z1 * cx;
    const x2 = x1;

    const worldZ = z2 + state.lift;
    const denom = Math.max(0.55, CAM_Z - worldZ);
    const scaleFactor = (CAM_Z / denom) * (1 + (state.bump || 0));

    const ndcX = state.centerNdcX + (x2 * scaleFactor * state.radiusNdcY) / aspect;
    const ndcY = state.centerNdcY + (y2 * scaleFactor * state.radiusNdcY);

    return {
        ndcX,
        ndcY,
        uvX: ndcX * 0.5 + 0.5,
        uvY: ndcY * 0.5 + 0.5,
        screenX: (ndcX * 0.5 + 0.5) * width,
        screenY: (0.5 - ndcY * 0.5) * height
    };
}

function pickHoveredWedgePolar(cursorNdcX, cursorNdcY, state, geometry) {
    const aspect = Math.max(0.5, state.width / Math.max(1, state.height));
    const radiusNdcY = Math.max(0.05, state.radiusNdcY);

    // Map NDC delta into approximate local disc coordinates (accounting for base foreshortening cos(-0.46))
    const rawX = ((cursorNdcX - state.centerNdcX) * aspect) / radiusNdcY;
    const rawY = (cursorNdcY - state.centerNdcY) / (radiusNdcY * Math.max(0.45, Math.cos(BASE_TILT_X + state.tiltX)));
    const dist = Math.hypot(rawX, rawY);
    if (dist > 1.08) {
        return { wedge: -1, dist };
    }

    const angle = Math.atan2(rawY, rawX);
    const rel = ((angle - geometry.globalOffset) % (Math.PI * 2) + Math.PI * 2) % (Math.PI * 2);
    const wedge = Math.floor(rel / geometry.wedgeSpan) % WEDGE_COUNT;
    return { wedge, dist };
}

function buildCheesePullGeometry(outArray, wedgeIdx, liftAmt, neighborLift, geometry, state) {
    if (liftAmt <= 0.05 || wedgeIdx < 0) return 0;

    const a0 = geometry.globalOffset + wedgeIdx * geometry.wedgeSpan;
    const a1 = a0 + geometry.wedgeSpan;
    const midA = (a0 + a1) * 0.5;
    const tiltRad = 0.10472 * liftAmt;
    const radialOut = 0.042 * liftAmt;
    const radSamples = [0.46, 0.68, 0.88];

    const boundaries = [
        { angle: a0, sideSign: -1 },
        { angle: a1, sideSign: 1 }
    ];

    let vertOffset = 0;

    for (let b = 0; b < boundaries.length; b += 1) {
        const ang = boundaries[b].angle;
        const ca = Math.cos(ang);
        const sa = Math.sin(ang);

        for (let rIdx = 0; rIdx < radSamples.length; rIdx += 1) {
            const rad = radSamples[rIdx];
            const baseLx = ca * rad;
            const baseLy = sa * rad;

            // Neighbor point (partially lifted) vs main lifted slice point (tilted +6 deg, +0.12 Z, radial pop)
            const liftZMain = 0.12 * liftAmt + Math.sin(tiltRad) * rad;
            const liftXMain = baseLx + Math.cos(midA) * radialOut;
            const liftYMain = baseLy + Math.sin(midA) * radialOut;

            const nLift = neighborLift * 0.35;
            const liftZNeigh = 0.05 * nLift;

            const pA = projectLocalToViewport(baseLx, baseLy, liftZNeigh, state);
            const pB = projectLocalToViewport(liftXMain, liftYMain, liftZMain, state);

            const dx = pB.ndcX - pA.ndcX;
            const dy = pB.ndcY - pA.ndcY;
            const len = Math.max(0.0001, Math.hypot(dx, dy));
            const nx = (-dy / len) * 0.0055 * (1.0 - liftAmt * 0.25);
            const ny = (dx / len) * 0.0055 * (1.0 - liftAmt * 0.25);

            // Quad = 2 triangles (6 vertices x 4 floats: aNdc(2), aUv(2))
            const ax0 = pA.ndcX - nx;
            const ay0 = pA.ndcY - ny;
            const ax1 = pA.ndcX + nx;
            const ay1 = pA.ndcY + ny;
            const bx0 = pB.ndcX - nx;
            const by0 = pB.ndcY - ny;
            const bx1 = pB.ndcX + nx;
            const by1 = pB.ndcY + ny;

            outArray.set([
                ax0, ay0, 0, 0,
                ax1, ay1, 0, 1,
                bx1, by1, 1, 1,
                ax0, ay0, 0, 0,
                bx1, by1, 1, 1,
                bx0, by0, 1, 0
            ], vertOffset);
            vertOffset += 24;
        }
    }

    return vertOffset / 4; // 36 vertices max
}

// ============================================================================
// DEBUG OVERLAY (?debug ONLY — removed cleanly otherwise, toggled by KeyD)
// ============================================================================

function setupDebugOverlay(getSnapshot) {
    document.querySelectorAll("[data-hero-gl-debug]").forEach((el) => el.remove());

    const params = new URLSearchParams(window.location.search);
    if (!params.has("debug")) {
        return {
            update: () => {},
            destroy: () => {}
        };
    }

    const panel = document.createElement("aside");
    panel.className = "hero-gl-debug";
    panel.setAttribute("data-hero-gl-debug", "");
    panel.innerHTML = `
        <div class="hero-gl-debug-head">
            <span>HERO GL DEBUG</span>
            <span>[D]</span>
        </div>
        <div class="hero-gl-debug-row"><span class="hero-gl-debug-key">fps</span><span data-dbg-fps>60</span></div>
        <div class="hero-gl-debug-row"><span class="hero-gl-debug-key">uForm</span><span data-dbg-form>0.000</span></div>
        <div class="hero-gl-debug-row"><span class="hero-gl-debug-key">state</span><span data-dbg-state>idle</span></div>
        <div class="hero-gl-debug-row"><span class="hero-gl-debug-key">shards</span><span data-dbg-shards>${TOTAL_PIECES}</span></div>
        <div class="hero-gl-debug-row"><span class="hero-gl-debug-key">tex</span><span data-dbg-tex>512x512</span></div>
    `;
    document.body.appendChild(panel);

    const fpsEl = panel.querySelector("[data-dbg-fps]");
    const formEl = panel.querySelector("[data-dbg-form]");
    const stateEl = panel.querySelector("[data-dbg-state]");
    const shardsEl = panel.querySelector("[data-dbg-shards]");
    const texEl = panel.querySelector("[data-dbg-tex]");

    let visible = true;
    let lastRenderText = "";

    const onKeyDown = (e) => {
        if (e.metaKey || e.ctrlKey || e.altKey) return;
        const tag = (e.target?.tagName || "").toUpperCase();
        if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT" || e.target?.isContentEditable) return;
        if (e.code === "KeyD") {
            visible = !visible;
            panel.hidden = !visible;
        }
    };
    document.addEventListener("keydown", onKeyDown);

    return {
        update: (fps) => {
            if (!visible) return;
            const snap = getSnapshot();
            const sig = `${fps}|${snap.form.toFixed(3)}|${snap.phase}|${snap.shards}|${snap.texSize}|${snap.dish}`;
            if (sig === lastRenderText) return;
            lastRenderText = sig;
            if (fpsEl) fpsEl.textContent = String(fps);
            if (formEl) formEl.textContent = snap.form.toFixed(3);
            if (stateEl) stateEl.textContent = snap.phase;
            if (shardsEl) shardsEl.textContent = `${snap.shards}`;
            if (texEl) texEl.textContent = `${snap.texSize} (${snap.dish})`;
        },
        destroy: () => {
            document.removeEventListener("keydown", onKeyDown);
            panel.remove();
        }
    };
}

// ============================================================================
// CONTROLLER BOOTSTRAP & SINGLE GSAP TICKER LOOP
// ============================================================================

function readDishConfigs(heroSection) {
    const tabs = [...heroSection.querySelectorAll("[data-hero-dish-tab]")];
    return tabs.map((tab) => {
        const key = tab.dataset.heroDishTab || "ribeye";
        const def = DEFAULT_DISH_META[key] || DEFAULT_DISH_META.ribeye;
        return {
            key,
            unsplashId: tab.dataset.unsplashId || def.unsplashId,
            accentHex: tab.dataset.accent || def.accentHex,
            accentRgb: hexToRgb01(tab.dataset.accent || def.accentHex),
            cropX: Number(tab.dataset.cropX ?? def.cropX),
            cropY: Number(tab.dataset.cropY ?? def.cropY),
            cropR: Number(tab.dataset.cropR ?? def.cropR)
        };
    });
}

function initHeroWebGL() {
    const heroSection = document.querySelector("[data-hero-section]");
    const fireCanvas = document.getElementById("hero-fire-canvas");
    const plateCanvas = document.getElementById("hero-plate-canvas");
    const plateFrame = heroSection?.querySelector(".hero-plate-frame");
    const labelsHost = heroSection?.querySelector("[data-hero-gl-labels]");

    if (!heroSection || !fireCanvas || !plateCanvas) return;

    const dishConfigs = readDishConfigs(heroSection);
    if (dishConfigs.length === 0) {
        heroSection.classList.remove("hero-webgl-active");
        heroSection.classList.add("hero-webgl-fallback");
        setupDebugOverlay(() => ({ form: 1, phase: "fallback", shards: 0, texSize: "img", dish: "none" }));
        return;
    }

    const enableFallback = (reason) => {
        if (reason) console.warn("[HeroGL] Enabling round image fallback:", reason);
        heroSection.classList.remove("hero-webgl-active");
        heroSection.classList.add("hero-webgl-fallback");
    };

    const ctxOptions = {
        alpha: true,
        premultipliedAlpha: true,
        depth: true,
        antialias: true,
        powerPreference: "high-performance"
    };

    const gl1 = fireCanvas.getContext("webgl2", ctxOptions) || fireCanvas.getContext("webgl", ctxOptions);
    const gl2 = plateCanvas.getContext("webgl2", ctxOptions) || plateCanvas.getContext("webgl", ctxOptions);

    if (!gl1 || !gl2) {
        enableFallback("WebGL context unavailable");
        setupDebugOverlay(() => ({ form: 1, phase: "fallback", shards: 0, texSize: "img", dish: dishConfigs[0].key }));
        return;
    }

    const activeTabEl = heroSection.querySelector("[data-hero-dish-tab].active");
    const initialKey = activeTabEl?.dataset?.heroDishTab || dishConfigs[0].key;
    let currentConfig = dishConfigs.find((d) => d.key === initialKey) || dishConfigs[0];

    const wedgeFlash = new Float32Array(WEDGE_COUNT);
    const landedWedges = new Uint8Array(WEDGE_COUNT);
    const peeledWedges = new Uint8Array(WEDGE_COUNT);
    const cheeseVerts = new Float32Array(36 * 4);

    const state = {
        width: 1200,
        height: 700,
        dpr: 1,
        heroLeft: 0,
        heroTop: 0,
        centerNdcX: 0.35,
        centerNdcY: 0.08,
        radiusNdcY: 0.32,
        plateRadiusPx: 165,
        phase: "idle", // "idle" | "assembling" | "shown" | "exploding"
        form: 0,
        peel: 0,
        bump: 0,
        explode: 0,
        seamHeat: 1,
        sheenSweep: 0,
        sheenAlpha: 0,
        tiltX: 0,
        tiltY: 0,
        lift: 0,
        hover: 0,
        liftWedge: -1,
        liftAmount: 0,
        hoverWedge: -1,
        hoverAmount: 0,
        targetHoverWedge: -1,
        idleTimer: 0,
        lastIdleWedge: -1,
        targetMouseX: 0.65,
        targetMouseY: 0.46,
        mouseX: 0.65,
        mouseY: 0.46,
        pointerInside: false,
        accentR: currentConfig.accentRgb[0],
        accentG: currentConfig.accentRgb[1],
        accentB: currentConfig.accentRgb[2],
        elapsed: 0,
        cycleTimer: 0,
        fireIntensity: 1.0,
        heroVisible: true,
        scrollPaused: false,
        boundsDirty: false,
        contextLost: false,
        texWidth: 512,
        texHeight: 512,
        uploadedKey: ""
    };

    const geometry = buildPlateShardsGeometry();
    let fxController = null;
    let dishSources = null;
    const hasGsap = typeof window.gsap !== "undefined";
    let sheenTl = null;
    let idleTl = null;
    let activeTween = null;

    let gpu = {
        fireProgram: null,
        plateProgram: null,
        cheeseProgram: null,
        uFire: null,
        uPlate: null,
        uCheese: null,
        quadBuf: null,
        plateVbo: null,
        plateIbo: null,
        cheeseVbo: null,
        useIndexed: true,
        indexType: 0,
        drawCount: 0,
        plateTexture: null
    };

    function resetAssemblyTracking() {
        landedWedges.fill(0);
        peeledWedges.fill(0);
        wedgeFlash.fill(0);
        state.bump = 0;
        state.seamHeat = 1;
        state.sheenSweep = 0;
        state.sheenAlpha = 0;
        state.liftAmount = 0;
        state.hoverAmount = 0;
        state.liftWedge = -1;
        state.idleTimer = 0;
        if (sheenTl) {
            sheenTl.kill();
            sheenTl = null;
        }
        if (idleTl) {
            idleTl.kill();
            idleTl = null;
        }
    }

    function triggerSilenceAndSheen() {
        if (!hasGsap) {
            state.seamHeat = 0.04;
            state.sheenSweep = 1;
            state.sheenAlpha = 0;
            return;
        }
        if (sheenTl) sheenTl.kill();
        const tl = window.gsap.timeline();
        // 120 ms silence after last wedge lands, then sheen sweep + cooling seams
        tl.to(state, { seamHeat: 0.04, duration: 0.85, ease: "power2.out" }, 0.12);
        tl.fromTo(
            state,
            { sheenSweep: 0, sheenAlpha: 0 },
            { sheenSweep: 1, sheenAlpha: 1, duration: 0.42, ease: "power1.inOut" },
            0.12
        );
        tl.to(state, { sheenAlpha: 0, duration: 0.45, ease: "power2.out" }, 0.56);
        sheenTl = tl;
    }

    function triggerIdleWedgeLift() {
        if (!hasGsap || state.phase !== "shown" || state.hoverAmount > 0.12) return;
        let nextW = Math.floor(Math.random() * WEDGE_COUNT);
        if (nextW === state.lastIdleWedge) nextW = (nextW + 3) % WEDGE_COUNT;
        state.lastIdleWedge = nextW;
        state.liftWedge = nextW;

        if (idleTl) idleTl.kill();
        const tl = window.gsap.timeline();
        tl.to(state, { liftAmount: 1, duration: 0.55, ease: "power2.out" });
        tl.to(state, { liftAmount: 1, duration: IDLE_LIFT_HOLD_S });
        tl.to(state, { liftAmount: 0, duration: 0.55, ease: "power2.inOut" });
        idleTl = tl;
    }

    function uploadPlateTexture(key) {
        if (!gl2 || gl2.isContextLost() || !gpu.plateTexture || !dishSources) return;
        const entry = dishSources.get(key) || dishSources.values().next().value;
        if (!entry?.source) return;

        gl2.activeTexture(gl2.TEXTURE0);
        gl2.bindTexture(gl2.TEXTURE_2D, gpu.plateTexture);
        gl2.pixelStorei(gl2.UNPACK_FLIP_Y_WEBGL, true);
        gl2.texParameteri(gl2.TEXTURE_2D, gl2.TEXTURE_WRAP_S, gl2.CLAMP_TO_EDGE);
        gl2.texParameteri(gl2.TEXTURE_2D, gl2.TEXTURE_WRAP_T, gl2.CLAMP_TO_EDGE);
        gl2.texImage2D(gl2.TEXTURE_2D, 0, gl2.RGBA, gl2.RGBA, gl2.UNSIGNED_BYTE, entry.source);

        const pot = isPowerOfTwo(entry.width) && isPowerOfTwo(entry.height);
        if (pot) {
            gl2.texParameteri(gl2.TEXTURE_2D, gl2.TEXTURE_MIN_FILTER, gl2.LINEAR_MIPMAP_LINEAR);
            gl2.texParameteri(gl2.TEXTURE_2D, gl2.TEXTURE_MAG_FILTER, gl2.LINEAR);
            gl2.generateMipmap(gl2.TEXTURE_2D);
        } else {
            gl2.texParameteri(gl2.TEXTURE_2D, gl2.TEXTURE_MIN_FILTER, gl2.LINEAR);
            gl2.texParameteri(gl2.TEXTURE_2D, gl2.TEXTURE_MAG_FILTER, gl2.LINEAR);
        }

        state.texWidth = entry.width;
        state.texHeight = entry.height;
        state.uploadedKey = key;
    }

    function initGpuResources() {
        const fireProgram = createProgram(gl1, FIRE_VERT_GLSL, FIRE_FRAG_GLSL, "hero-fire");
        const plateProgram = createProgram(gl2, PLATE_VERT_GLSL, PLATE_FRAG_GLSL, "hero-plate");
        const cheeseProgram = createProgram(gl2, CHEESE_VERT_GLSL, CHEESE_FRAG_GLSL, "hero-cheese");

        const quadBuf = gl1.createBuffer();
        gl1.bindBuffer(gl1.ARRAY_BUFFER, quadBuf);
        gl1.bufferData(gl1.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, -1, 1, 1, -1, 1, 1]), gl1.STATIC_DRAW);

        const uFire = {
            aPos: gl1.getAttribLocation(fireProgram, "aPos"),
            uTime: gl1.getUniformLocation(fireProgram, "uTime"),
            uRes: gl1.getUniformLocation(fireProgram, "uRes"),
            uMouse: gl1.getUniformLocation(fireProgram, "uMouse"),
            uAccent: gl1.getUniformLocation(fireProgram, "uAccent"),
            uPlateScreen: gl1.getUniformLocation(fireProgram, "uPlateScreen"),
            uExplode: gl1.getUniformLocation(fireProgram, "uExplode"),
            uLift: gl1.getUniformLocation(fireProgram, "uLift"),
            uFireIntensity: gl1.getUniformLocation(fireProgram, "uFireIntensity")
        };

        const uPlate = {
            aLocal: gl2.getAttribLocation(plateProgram, "aLocal"),
            aCenter: gl2.getAttribLocation(plateProgram, "aCenter"),
            aTiming: gl2.getAttribLocation(plateProgram, "aTiming"),
            aPolar: gl2.getAttribLocation(plateProgram, "aPolar"),
            aRand: gl2.getAttribLocation(plateProgram, "aRand"),
            aWedge: gl2.getAttribLocation(plateProgram, "aWedge"),
            uRes: gl2.getUniformLocation(plateProgram, "uRes"),
            uCenterNdc: gl2.getUniformLocation(plateProgram, "uCenterNdc"),
            uRadiusNdcY: gl2.getUniformLocation(plateProgram, "uRadiusNdcY"),
            uForm: gl2.getUniformLocation(plateProgram, "uForm"),
            uPeel: gl2.getUniformLocation(plateProgram, "uPeel"),
            uTiltX: gl2.getUniformLocation(plateProgram, "uTiltX"),
            uTiltY: gl2.getUniformLocation(plateProgram, "uTiltY"),
            uLift: gl2.getUniformLocation(plateProgram, "uLift"),
            uBump: gl2.getUniformLocation(plateProgram, "uBump"),
            uLiftWedge: gl2.getUniformLocation(plateProgram, "uLiftWedge"),
            uLiftAmount: gl2.getUniformLocation(plateProgram, "uLiftAmount"),
            uHoverWedge: gl2.getUniformLocation(plateProgram, "uHoverWedge"),
            uHoverAmount: gl2.getUniformLocation(plateProgram, "uHoverAmount"),
            uTex: gl2.getUniformLocation(plateProgram, "uTex"),
            uCropCenter: gl2.getUniformLocation(plateProgram, "uCropCenter"),
            uCropRadius: gl2.getUniformLocation(plateProgram, "uCropRadius"),
            uAccent: gl2.getUniformLocation(plateProgram, "uAccent"),
            uHover: gl2.getUniformLocation(plateProgram, "uHover"),
            uSeamHeat: gl2.getUniformLocation(plateProgram, "uSeamHeat"),
            uSheenSweep: gl2.getUniformLocation(plateProgram, "uSheenSweep"),
            uSheenAlpha: gl2.getUniformLocation(plateProgram, "uSheenAlpha"),
            uTime: gl2.getUniformLocation(plateProgram, "uTime"),
            uMouse: gl2.getUniformLocation(plateProgram, "uMouse"),
            uWedgeFlash: gl2.getUniformLocation(plateProgram, "uWedgeFlash")
        };

        const uCheese = {
            aNdc: gl2.getAttribLocation(cheeseProgram, "aNdc"),
            aUv: gl2.getAttribLocation(cheeseProgram, "aUv"),
            uAlpha: gl2.getUniformLocation(cheeseProgram, "uAlpha")
        };

        const canUseIndexed = geometry.vertexCount < 65535;
        const plateVbo = gl2.createBuffer();
        gl2.bindBuffer(gl2.ARRAY_BUFFER, plateVbo);

        let plateIbo = null;
        let drawCount = geometry.indexCount;
        if (canUseIndexed) {
            gl2.bufferData(gl2.ARRAY_BUFFER, geometry.vertexData, gl2.STATIC_DRAW);
            plateIbo = gl2.createBuffer();
            gl2.bindBuffer(gl2.ELEMENT_ARRAY_BUFFER, plateIbo);
            gl2.bufferData(gl2.ELEMENT_ARRAY_BUFFER, new Uint16Array(geometry.indices), gl2.STATIC_DRAW);
        } else {
            const expanded = expandIndexedToNonIndexed(geometry);
            gl2.bufferData(gl2.ARRAY_BUFFER, expanded, gl2.STATIC_DRAW);
            drawCount = expanded.length / geometry.strideFloats;
        }

        const cheeseVbo = gl2.createBuffer();
        gl2.bindBuffer(gl2.ARRAY_BUFFER, cheeseVbo);
        gl2.bufferData(gl2.ARRAY_BUFFER, cheeseVerts.byteLength, gl2.DYNAMIC_DRAW);

        const plateTexture = gl2.createTexture();

        gpu = {
            fireProgram,
            plateProgram,
            cheeseProgram,
            uFire,
            uPlate,
            uCheese,
            quadBuf,
            plateVbo,
            plateIbo,
            cheeseVbo,
            useIndexed: canUseIndexed,
            indexType: gl2.UNSIGNED_SHORT,
            drawCount,
            plateTexture
        };

        if (!dishSources) {
            dishSources = createDecodedDishLoader(dishConfigs, (readyKey) => {
                if (readyKey === currentConfig.key && !state.contextLost) {
                    uploadPlateTexture(readyKey);
                }
            });
        }
        uploadPlateTexture(currentConfig.key);
    }

    try {
        initGpuResources();
    } catch (err) {
        enableFallback(err?.message || "Shader init failed");
        setupDebugOverlay(() => ({ form: 1, phase: "fallback", shards: 0, texSize: "img", dish: currentConfig.key }));
        return;
    }

    heroSection.classList.remove("hero-webgl-fallback");
    heroSection.classList.add("hero-webgl-active");

    function measureBounds() {
        const heroRect = heroSection.getBoundingClientRect();
        state.heroLeft = heroRect.left;
        state.heroTop = heroRect.top;
        state.width = Math.max(1, heroRect.width);
        state.height = Math.max(1, heroRect.height);
        state.dpr = Math.min(DPR_CAP, window.devicePixelRatio || 1);
        state.boundsDirty = false;

        fireCanvas.width = Math.max(1, Math.floor(state.width * state.dpr * 0.5));
        fireCanvas.height = Math.max(1, Math.floor(state.height * state.dpr * 0.5));
        gl1.viewport(0, 0, fireCanvas.width, fireCanvas.height);

        plateCanvas.width = Math.max(1, Math.floor(state.width * state.dpr));
        plateCanvas.height = Math.max(1, Math.floor(state.height * state.dpr));
        gl2.viewport(0, 0, plateCanvas.width, plateCanvas.height);

        if (plateFrame) {
            const pRect = plateFrame.getBoundingClientRect();
            const frameCx = (pRect.left - heroRect.left) + pRect.width * 0.5;
            const frameCy = (pRect.top - heroRect.top) + pRect.height * 0.5;
            const frameR = Math.max(40, pRect.width * 0.5);

            state.centerNdcX = (frameCx / state.width) * 2 - 1;
            state.centerNdcY = 1 - (frameCy / state.height) * 2;
            state.plateRadiusPx = frameR;
            state.radiusNdcY = (frameR * 2) / state.height;
        }
    }

    const labelAnchors = [
        { lx: -0.96, ly: 0.68, lz: 0.08 },
        { lx: 0.98, ly: 0.42, lz: 0.06 },
        { lx: -0.84, ly: -0.78, lz: 0.1 }
    ];
    let labelNodes = [];

    function syncLabelText() {
        if (!labelsHost) return;
        const rawLang = window.BrasaApp?.getLang?.() || "en";
        const lang = DISH_TELEMETRY[rawLang] ? rawLang : "en";
        const texts = DISH_TELEMETRY[lang]?.[currentConfig.key] || DISH_TELEMETRY.en.ribeye;

        if (labelNodes.length === 0) {
            labelsHost.innerHTML = texts.map((txt, idx) => `
                <div class="hero-gl-tag" data-gl-label-idx="${idx}">
                    <span class="hero-gl-tag-dot"></span>
                    <span data-gl-label-text>${txt}</span>
                </div>
            `).join("");
            labelNodes = [...labelsHost.querySelectorAll("[data-gl-label-idx]")];
        } else {
            labelNodes.forEach((node, idx) => {
                const span = node.querySelector("[data-gl-label-text]");
                if (span && texts[idx]) span.textContent = texts[idx];
            });
        }
    }

    function updateProjectedLabels(formAlpha) {
        if (labelNodes.length === 0) return;
        const fade = Math.max(0, Math.min(1, (formAlpha - 0.62) * 2.6));
        for (let i = 0; i < labelNodes.length; i += 1) {
            const anchor = labelAnchors[i];
            const projected = projectLocalToViewport(anchor.lx, anchor.ly, anchor.lz, state);
            const node = labelNodes[i];
            node.style.transform = `translate3d(${projected.screenX.toFixed(1)}px, ${projected.screenY.toFixed(1)}px, 0) translate(-50%, -50%)`;
            node.style.opacity = String(fade.toFixed(3));
        }
    }

    function playAssembleAnimation() {
        if (state.phase === "assembling" || state.phase === "exploding") return;
        state.phase = "assembling";
        state.form = 0;
        state.peel = 0;
        resetAssemblyTracking();

        if (hasGsap) {
            if (activeTween) activeTween.kill();
            activeTween = window.gsap.to(state, {
                form: 1,
                duration: 1.7,
                ease: "none",
                onComplete: () => {
                    state.form = 1;
                    state.phase = "shown";
                    triggerSilenceAndSheen();
                    console.info(`[HeroGL] Assembly complete (${currentConfig.key}): uForm = ${state.form.toFixed(3)}`);
                }
            });
        } else {
            state.form = 1;
            state.phase = "shown";
            state.seamHeat = 0.04;
        }
    }

    function switchDishWithExplosion(nextKey) {
        if (state.phase === "assembling" || state.phase === "exploding") return;
        const nextCfg = dishConfigs.find((d) => d.key === nextKey);
        if (!nextCfg) return;

        if (!hasGsap) {
            currentConfig = nextCfg;
            uploadPlateTexture(nextCfg.key);
            syncLabelText();
            state.form = 1;
            state.peel = 0;
            state.phase = "shown";
            return;
        }

        if (activeTween) activeTween.kill();
        state.phase = "exploding";
        peeledWedges.fill(0);

        const tl = window.gsap.timeline({
            onComplete: () => {
                state.form = 1;
                state.peel = 0;
                state.phase = "shown";
                triggerSilenceAndSheen();
                console.info(`[HeroGL] Cycle assembly complete (${currentConfig.key}): uForm = ${state.form.toFixed(3)}`);
            }
        });

        tl.to(state, { peel: 1, duration: 0.62, ease: "none" });
        tl.add(() => {
            currentConfig = nextCfg;
            uploadPlateTexture(nextCfg.key);
            syncLabelText();
            state.form = 0;
            state.peel = 0;
            resetAssemblyTracking();
            state.phase = "assembling";
        });
        tl.to(state, { form: 1, duration: 1.7, ease: "none" });
        activeTween = tl;
    }

    measureBounds();
    syncLabelText();
    if (!fxController) {
        playAssembleAnimation();
    }

    heroSection.addEventListener("pointermove", (e) => {
        state.targetMouseX = Math.max(0, Math.min(1, (e.clientX - state.heroLeft) / state.width));
        state.targetMouseY = Math.max(0, Math.min(1, 1 - (e.clientY - state.heroTop) / state.height));
        state.pointerInside = true;
    }, { passive: true });

    heroSection.addEventListener("pointerleave", () => {
        state.pointerInside = false;
        state.targetHoverWedge = -1;
        state.targetMouseX = 0.65;
        state.targetMouseY = 0.46;
    });

    const resizeObserver = typeof ResizeObserver !== "undefined"
        ? new ResizeObserver(() => measureBounds())
        : null;
    resizeObserver?.observe(heroSection);
    if (plateFrame) resizeObserver?.observe(plateFrame);
    window.addEventListener("resize", measureBounds, { passive: true });
    window.addEventListener("scroll", () => {
        state.boundsDirty = true;
    }, { passive: true });

    if (typeof IntersectionObserver !== "undefined") {
        const io = new IntersectionObserver((entries) => {
            state.heroVisible = Boolean(entries[0]?.isIntersecting);
        }, { threshold: 0.02 });
        io.observe(heroSection);
    }

    window.addEventListener("brasa:heroDishChanged", (e) => {
        const nextKey = e?.detail?.key;
        state.cycleTimer = 0;
        if (fxController) return;
        if (nextKey && nextKey !== currentConfig.key) {
            switchDishWithExplosion(nextKey);
        }
    });

    window.addEventListener("brasa:lang", () => {
        if (!fxController) syncLabelText();
    });

    const replayBtn = heroSection.querySelector("[data-hero-replay]");
    replayBtn?.addEventListener("click", () => {
        if (fxController) return;
        if (state.phase === "assembling" || state.phase === "exploding") return;
        state.cycleTimer = 0;
        playAssembleAnimation();
    });

    const onContextLost = (e) => {
        e.preventDefault();
        state.contextLost = true;
        enableFallback("WebGL context lost");
    };
    const onContextRestored = () => {
        try {
            state.contextLost = false;
            initGpuResources();
            if (fxController?.reinitSubPasses) {
                fxController.reinitSubPasses(gl2);
            }
            measureBounds();
            heroSection.classList.remove("hero-webgl-fallback");
            heroSection.classList.add("hero-webgl-active");
            if (fxController?.replay) {
                fxController.replay();
            } else {
                state.phase = "idle";
                playAssembleAnimation();
            }
            console.info("[HeroGL] WebGL context restored.");
        } catch (err) {
            enableFallback(err?.message || "Context restore failed");
        }
    };

    fireCanvas.addEventListener("webglcontextlost", onContextLost);
    plateCanvas.addEventListener("webglcontextlost", onContextLost);
    fireCanvas.addEventListener("webglcontextrestored", onContextRestored);
    plateCanvas.addEventListener("webglcontextrestored", onContextRestored);

    const debugHud = setupDebugOverlay(() => ({
        form: state.form,
        phase: state.phase,
        shards: geometry.shardCount,
        texSize: `${state.texWidth}x${state.texHeight}`,
        dish: state.uploadedKey || currentConfig.key
    }));

    window.BrasaHeroGL = {
        projectPoint: (lx, ly, lz) => projectLocalToViewport(lx, ly, lz, state),
        replay: () => (fxController?.replay ? fxController.replay() : replayBtn?.click()),
        canSwitch: () => {
            if (state.contextLost || heroSection.classList.contains("hero-webgl-fallback")) return true;
            return state.phase === "shown" || state.phase === "idle";
        },
        setPhase: (nextPhase) => { state.phase = nextPhase; },
        resetAssembly: () => resetAssemblyTracking(),
        resetPeel: () => peeledWedges.fill(0),
        triggerSilenceAndSheen: () => triggerSilenceAndSheen(),
        setPaused: (paused) => { state.scrollPaused = Boolean(paused); },
        enableFallback: (reason) => enableFallback(reason),
        getState: () => ({
            activeDish: currentConfig.key,
            phase: state.phase,
            form: state.form,
            peel: state.peel,
            tiltX: state.tiltX,
            tiltY: state.tiltY,
            lift: state.lift,
            fireIntensity: state.fireIntensity,
            shardCount: geometry.shardCount,
            texWidth: state.texWidth,
            texHeight: state.texHeight
        }),
        attachFxController: (controller) => {
            fxController = controller;
            if (activeTween) {
                activeTween.kill();
                activeTween = null;
            }
            state.phase = "idle";
            resetAssemblyTracking();
            labelNodes = [];
            return {
                gl2,
                heroSection,
                plateCanvas,
                plateFrame,
                labelsHost,
                state,
                dishConfigs,
                projectPoint: (lx, ly, lz) => projectLocalToViewport(lx, ly, lz, state),
                resetAssembly: () => resetAssemblyTracking(),
                resetPeel: () => peeledWedges.fill(0),
                triggerSilenceAndSheen: () => triggerSilenceAndSheen(),
                setDishImmediate: (nextKey) => {
                    const cfg = dishConfigs.find((d) => d.key === nextKey);
                    if (cfg) {
                        currentConfig = cfg;
                        uploadPlateTexture(cfg.key);
                    }
                },
                getCurrentConfig: () => currentConfig,
                compileProgram: (vSrc, fSrc, label) => createProgram(gl2, vSrc, fSrc, label),
                enableFallback: (reason) => enableFallback(reason)
            };
        }
    };
    window.dispatchEvent(new CustomEvent("brasa:heroGlReady", { detail: window.BrasaHeroGL }));

    let lastTimeMs = performance.now();
    let fpsAccumulator = 0;
    let fpsFrames = 0;
    let displayedFps = 60;

    function processWedgeEvents(dt) {
        // Decay landing flashes smoothly
        for (let w = 0; w < WEDGE_COUNT; w += 1) {
            if (wedgeFlash[w] > 0) {
                wedgeFlash[w] = Math.max(0, wedgeFlash[w] - dt * 3.6);
            }
        }

        // Detect per-wedge landing during assembly: flash + 120ms plate bump (1.02->1) + rim ember sparks
        if (state.phase === "assembling" && state.form > 0) {
            for (let w = 0; w < WEDGE_COUNT; w += 1) {
                if (landedWedges[w]) continue;
                const landThreshold = Math.min(1, w * 0.07 + 0.45);
                if (state.form >= landThreshold) {
                    landedWedges[w] = 1;
                    wedgeFlash[w] = 1.0;

                    if (hasGsap) {
                        state.bump = 0.02;
                        window.gsap.to(state, { bump: 0, duration: 0.12, ease: "power2.out", overwrite: "auto" });
                    }
                    if (fxController?.emitRimSparks) {
                        const midA = geometry.globalOffset + (w + 0.5) * geometry.wedgeSpan;
                        const rimPt = projectLocalToViewport(Math.cos(midA) * 0.96, Math.sin(midA) * 0.96, 0.05, state);
                        fxController.emitRimSparks(rimPt.uvX, rimPt.uvY, Math.cos(midA), Math.sin(midA));
                    }
                }
            }
        }

        // Emit subtle rim sparks as wedges peel away clockwise
        if (state.phase === "exploding" && state.peel > 0) {
            for (let cw = 0; cw < WEDGE_COUNT; cw += 1) {
                const w = (WEDGE_COUNT - cw) % WEDGE_COUNT;
                if (peeledWedges[w]) continue;
                const peelStart = cw * 0.075 + 0.05;
                if (state.peel >= peelStart) {
                    peeledWedges[w] = 1;
                    if (fxController?.emitRimSparks) {
                        const midA = geometry.globalOffset + (w + 0.5) * geometry.wedgeSpan;
                        const rimPt = projectLocalToViewport(Math.cos(midA) * 0.92, Math.sin(midA) * 0.92, 0.12, state);
                        fxController.emitRimSparks(rimPt.uvX, rimPt.uvY, Math.cos(midA), Math.sin(midA));
                    }
                }
            }
        }

        // Idle slice lift every 2.2s when shown and pointer is not lifting a wedge
        if (state.phase === "shown" && state.targetHoverWedge < 0) {
            state.idleTimer += dt;
            if (state.idleTimer >= IDLE_LIFT_INTERVAL_S) {
                state.idleTimer = 0;
                triggerIdleWedgeLift();
            }
        } else if (state.targetHoverWedge >= 0) {
            state.idleTimer = 0;
            if (idleTl) {
                idleTl.kill();
                idleTl = null;
            }
            state.liftAmount = Math.max(0, state.liftAmount - dt * 5);
        }
    }

    function renderFrame(timeSec, deltaMs) {
        const nowWallMs = performance.now();
        const dt = Math.min(0.05, Math.max(0.001, (deltaMs || 16.6) * 0.001));
        if (document.hidden || !state.heroVisible || state.scrollPaused || state.contextLost) {
            lastTimeMs = nowWallMs;
            return;
        }

        if (state.boundsDirty) {
            const heroRect = heroSection.getBoundingClientRect();
            state.heroLeft = heroRect.left;
            state.heroTop = heroRect.top;
            state.boundsDirty = false;
        }

        fpsAccumulator += dt;
        fpsFrames += 1;
        if (fpsAccumulator >= 0.4) {
            displayedFps = Math.max(1, Math.round(fpsFrames / fpsAccumulator));
            fpsAccumulator = 0;
            fpsFrames = 0;
        }

        state.elapsed += dt;

        if (fxController?.onTick) {
            fxController.onTick(dt, nowWallMs, currentConfig);
        } else {
            const modalOrDrawerOpen = Boolean(document.querySelector(".brasa-modal-backdrop.open, .cart-drawer.open"));
            if (!state.pointerInside && !modalOrDrawerOpen && state.phase === "shown") {
                state.cycleTimer += dt;
                if (state.cycleTimer >= AUTO_CYCLE_SECONDS) {
                    state.cycleTimer = 0;
                    const keys = dishConfigs.map((d) => d.key);
                    const idx = keys.indexOf(currentConfig.key);
                    const nextKey = keys[(idx + 1) % keys.length];
                    heroSection.querySelector(`[data-hero-dish-tab="${nextKey}"]`)?.click();
                }
            }
        }

        const lerp = 1 - Math.exp(-dt * 9.5);
        state.mouseX += (state.targetMouseX - state.mouseX) * lerp;
        state.mouseY += (state.targetMouseY - state.mouseY) * lerp;

        const targetR = currentConfig.accentRgb[0];
        const targetG = currentConfig.accentRgb[1];
        const targetB = currentConfig.accentRgb[2];
        state.accentR += (targetR - state.accentR) * lerp;
        state.accentG += (targetG - state.accentG) * lerp;
        state.accentB += (targetB - state.accentB) * lerp;

        const plateNdcX = state.centerNdcX;
        const plateNdcY = state.centerNdcY;
        const cursorNdcX = state.mouseX * 2 - 1;
        const cursorNdcY = state.mouseY * 2 - 1;

        const dx = Math.max(-1.2, Math.min(1.2, cursorNdcX - plateNdcX));
        const dy = Math.max(-1.2, Math.min(1.2, cursorNdcY - plateNdcY));
        const distToPlate = Math.hypot(dx * (state.width / state.height), dy);

        const targetHover = state.pointerInside ? Math.max(0, Math.min(1, 1 - (distToPlate - 0.15) * 1.45)) : 0;
        state.hover += (targetHover - state.hover) * lerp;

        if (state.pointerInside && state.phase === "shown") {
            const polarPick = pickHoveredWedgePolar(cursorNdcX, cursorNdcY, state, geometry);
            state.targetHoverWedge = polarPick.wedge;
        } else {
            state.targetHoverWedge = -1;
        }

        if (state.targetHoverWedge >= 0) {
            state.hoverWedge = state.targetHoverWedge;
            state.hoverAmount += (1 - state.hoverAmount) * Math.min(1, dt * 8);
        } else {
            state.hoverAmount += (0 - state.hoverAmount) * Math.min(1, dt * 6.5);
        }

        const targetTiltY = state.pointerInside
            ? Math.max(-CURSOR_TILT_MAX, Math.min(CURSOR_TILT_MAX, dx * 0.35))
            : Math.sin(state.elapsed * 0.55) * 0.05;
        const targetTiltX = state.pointerInside
            ? Math.max(-CURSOR_TILT_MAX, Math.min(CURSOR_TILT_MAX, dy * 0.35))
            : Math.cos(state.elapsed * 0.45) * 0.04;
        state.tiltX += (targetTiltX - state.tiltX) * lerp;
        state.tiltY += (targetTiltY - state.tiltY) * lerp;

        const targetLift = state.hover * 0.2 + Math.sin(state.elapsed * 1.35) * 0.018;
        state.lift += (targetLift - state.lift) * lerp;

        processWedgeEvents(dt);

        const projectedCenter = projectLocalToViewport(0, 0, 0, state);
        const radiusUv = state.plateRadiusPx / state.height;

        // Draw Canvas 1 (Half-res FBM fire + plate shadow + accent glow)
        gl1.useProgram(gpu.fireProgram);
        gl1.bindBuffer(gl1.ARRAY_BUFFER, gpu.quadBuf);
        if (gpu.uFire.aPos >= 0) {
            gl1.enableVertexAttribArray(gpu.uFire.aPos);
            gl1.vertexAttribPointer(gpu.uFire.aPos, 2, gl1.FLOAT, false, 0, 0);
        }
        gl1.uniform1f(gpu.uFire.uTime, state.elapsed);
        gl1.uniform2f(gpu.uFire.uRes, fireCanvas.width, fireCanvas.height);
        gl1.uniform2f(gpu.uFire.uMouse, state.mouseX, state.mouseY);
        gl1.uniform3f(gpu.uFire.uAccent, state.accentR, state.accentG, state.accentB);
        gl1.uniform4f(
            gpu.uFire.uPlateScreen,
            projectedCenter.uvX,
            projectedCenter.uvY,
            radiusUv,
            Math.max(0, Math.min(1, state.form * (1 - state.peel)))
        );
        gl1.uniform1f(gpu.uFire.uExplode, state.peel > 0 ? state.peel : state.explode);
        gl1.uniform1f(gpu.uFire.uLift, state.lift);
        gl1.uniform1f(gpu.uFire.uFireIntensity, state.fireIntensity);
        gl1.drawArrays(gl1.TRIANGLES, 0, 6);

        // Draw Canvas 2 (Depth test + premultiplied alpha strictly reset before wedges)
        gl2.enable(gl2.DEPTH_TEST);
        gl2.depthMask(true);
        gl2.depthFunc(gl2.LEQUAL);
        gl2.enable(gl2.BLEND);
        gl2.blendFunc(gl2.ONE, gl2.ONE_MINUS_SRC_ALPHA);
        gl2.clearColor(0, 0, 0, 0);
        gl2.clear(gl2.COLOR_BUFFER_BIT | gl2.DEPTH_BUFFER_BIT);

        gl2.useProgram(gpu.plateProgram);
        gl2.bindBuffer(gl2.ARRAY_BUFFER, gpu.plateVbo);
        if (gpu.useIndexed && gpu.plateIbo) {
            gl2.bindBuffer(gl2.ELEMENT_ARRAY_BUFFER, gpu.plateIbo);
        }

        const stride = geometry.strideBytes;
        if (gpu.uPlate.aLocal >= 0) {
            gl2.enableVertexAttribArray(gpu.uPlate.aLocal);
            gl2.vertexAttribPointer(gpu.uPlate.aLocal, 2, gl2.FLOAT, false, stride, 0);
        }
        if (gpu.uPlate.aCenter >= 0) {
            gl2.enableVertexAttribArray(gpu.uPlate.aCenter);
            gl2.vertexAttribPointer(gpu.uPlate.aCenter, 2, gl2.FLOAT, false, stride, 8);
        }
        if (gpu.uPlate.aTiming >= 0) {
            gl2.enableVertexAttribArray(gpu.uPlate.aTiming);
            gl2.vertexAttribPointer(gpu.uPlate.aTiming, 4, gl2.FLOAT, false, stride, 16);
        }
        if (gpu.uPlate.aPolar >= 0) {
            gl2.enableVertexAttribArray(gpu.uPlate.aPolar);
            gl2.vertexAttribPointer(gpu.uPlate.aPolar, 4, gl2.FLOAT, false, stride, 32);
        }
        if (gpu.uPlate.aRand >= 0) {
            gl2.enableVertexAttribArray(gpu.uPlate.aRand);
            gl2.vertexAttribPointer(gpu.uPlate.aRand, 2, gl2.FLOAT, false, stride, 48);
        }
        if (gpu.uPlate.aWedge >= 0) {
            gl2.enableVertexAttribArray(gpu.uPlate.aWedge);
            gl2.vertexAttribPointer(gpu.uPlate.aWedge, 1, gl2.FLOAT, false, stride, 56);
        }

        gl2.activeTexture(gl2.TEXTURE0);
        gl2.bindTexture(gl2.TEXTURE_2D, gpu.plateTexture);
        gl2.uniform1i(gpu.uPlate.uTex, 0);

        gl2.uniform2f(gpu.uPlate.uRes, plateCanvas.width, plateCanvas.height);
        gl2.uniform2f(gpu.uPlate.uCenterNdc, state.centerNdcX, state.centerNdcY);
        gl2.uniform1f(gpu.uPlate.uRadiusNdcY, state.radiusNdcY);
        gl2.uniform1f(gpu.uPlate.uForm, state.form);
        gl2.uniform1f(gpu.uPlate.uPeel, state.peel);
        gl2.uniform1f(gpu.uPlate.uTiltX, state.tiltX);
        gl2.uniform1f(gpu.uPlate.uTiltY, state.tiltY);
        gl2.uniform1f(gpu.uPlate.uLift, state.lift);
        gl2.uniform1f(gpu.uPlate.uBump, state.bump);
        gl2.uniform1f(gpu.uPlate.uLiftWedge, state.liftWedge);
        gl2.uniform1f(gpu.uPlate.uLiftAmount, state.liftAmount);
        gl2.uniform1f(gpu.uPlate.uHoverWedge, state.hoverWedge);
        gl2.uniform1f(gpu.uPlate.uHoverAmount, state.hoverAmount);
        gl2.uniform2f(gpu.uPlate.uCropCenter, currentConfig.cropX, currentConfig.cropY);
        gl2.uniform1f(gpu.uPlate.uCropRadius, currentConfig.cropR);
        gl2.uniform3f(gpu.uPlate.uAccent, state.accentR, state.accentG, state.accentB);
        gl2.uniform1f(gpu.uPlate.uHover, state.hover);
        gl2.uniform1f(gpu.uPlate.uSeamHeat, state.seamHeat);
        gl2.uniform1f(gpu.uPlate.uSheenSweep, state.sheenSweep);
        gl2.uniform1f(gpu.uPlate.uSheenAlpha, state.sheenAlpha);
        gl2.uniform1f(gpu.uPlate.uTime, state.elapsed);
        gl2.uniform2f(gpu.uPlate.uMouse, state.mouseX, state.mouseY);
        gl2.uniform1fv(gpu.uPlate.uWedgeFlash, wedgeFlash);

        if (gpu.useIndexed) {
            gl2.drawElements(gl2.TRIANGLES, gpu.drawCount, gpu.indexType, 0);
        } else {
            gl2.drawArrays(gl2.TRIANGLES, 0, gpu.drawCount);
        }

        // Optional Pizza-only additive glowing cheese-pull strands on active wedge lift
        if (currentConfig.key === "pizza" && state.phase === "shown") {
            const activeWedge = state.hoverAmount > state.liftAmount ? state.hoverWedge : state.liftWedge;
            const activeLift = Math.max(state.hoverAmount, state.liftAmount);
            if (activeLift > 0.08 && activeWedge >= 0) {
                const vertCount = buildCheesePullGeometry(
                    cheeseVerts,
                    activeWedge,
                    activeLift,
                    state.hoverAmount,
                    geometry,
                    state
                );
                if (vertCount > 0) {
                    gl2.disable(gl2.DEPTH_TEST);
                    gl2.depthMask(false);
                    gl2.blendFunc(gl2.ONE, gl2.ONE);
                    gl2.useProgram(gpu.cheeseProgram);
                    gl2.bindBuffer(gl2.ARRAY_BUFFER, gpu.cheeseVbo);
                    gl2.bufferSubData(gl2.ARRAY_BUFFER, 0, cheeseVerts.subarray(0, vertCount * 4));
                    if (gpu.uCheese.aNdc >= 0) {
                        gl2.enableVertexAttribArray(gpu.uCheese.aNdc);
                        gl2.vertexAttribPointer(gpu.uCheese.aNdc, 2, gl2.FLOAT, false, 16, 0);
                    }
                    if (gpu.uCheese.aUv >= 0) {
                        gl2.enableVertexAttribArray(gpu.uCheese.aUv);
                        gl2.vertexAttribPointer(gpu.uCheese.aUv, 2, gl2.FLOAT, false, 16, 8);
                    }
                    gl2.uniform1f(gpu.uCheese.uAlpha, Math.min(1, activeLift) * (1 - activeLift * 0.22));
                    gl2.drawArrays(gl2.TRIANGLES, 0, vertCount);
                }
            }
        }

        if (fxController?.onPostPlateDraw) {
            fxController.onPostPlateDraw(gl2, state, currentConfig);
        } else {
            updateProjectedLabels(state.form);
        }

        gl2.depthMask(true);
        gl2.enable(gl2.DEPTH_TEST);
        gl2.blendFunc(gl2.ONE, gl2.ONE_MINUS_SRC_ALPHA);

        debugHud.update(displayedFps);
    }

    if (hasGsap && window.gsap?.ticker) {
        window.gsap.ticker.add(renderFrame);
    } else {
        const rafTick = (now) => {
            const delta = now - lastTimeMs;
            lastTimeMs = now;
            renderFrame(now * 0.001, delta);
            window.requestAnimationFrame(rafTick);
        };
        window.requestAnimationFrame(rafTick);
    }
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initHeroWebGL);
} else {
    initHeroWebGL();
}
