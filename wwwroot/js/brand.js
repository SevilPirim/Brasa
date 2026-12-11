// File: wwwroot/js/brand.js
// Controls the animated BRASA inline SVG wordmark (nav 36px + 3x 108px footer variant):
// - Triggers staggered letter entrance (45ms step) -> ignition spark -> rosette flame ignite (600ms) + burst
// - Pauses all CSS keyframe loops via animation-play-state when tab is hidden or wordmark is off-screen
// - Respects prefers-reduced-motion: reduce

export function initBrandWordmark() {
    const logos = [...document.querySelectorAll("[data-brasa-logo]")];
    if (logos.length === 0) return;

    const prefersReduced = Boolean(
        window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches
    );

    const visibilityMap = new Map();
    logos.forEach((logo) => visibilityMap.set(logo, false));

    const updatePlayState = () => {
        const docHidden = Boolean(document.hidden);
        logos.forEach((logo) => {
            const visible = Boolean(visibilityMap.get(logo));
            const shouldPause = prefersReduced || docHidden || !visible;
            logo.classList.toggle("is-paused", shouldPause);
        });
    };

    updatePlayState();

    const triggerIntro = (logo) => {
        if (prefersReduced || logo.dataset.introPlayed === "1") {
            logo.classList.add("is-ready");
            return;
        }
        logo.dataset.introPlayed = "1";
        window.requestAnimationFrame(() => {
            logo.classList.add("is-intro");
        });
    };

    if (typeof IntersectionObserver !== "undefined") {
        const observer = new IntersectionObserver(
            (entries) => {
                entries.forEach((entry) => {
                    const el = entry.target;
                    const visible = Boolean(entry.isIntersecting);
                    visibilityMap.set(el, visible);
                    if (visible) {
                        triggerIntro(el);
                    }
                });
                updatePlayState();
            },
            { threshold: 0.02 }
        );

        logos.forEach((logo) => observer.observe(logo));
    } else {
        logos.forEach((logo) => {
            visibilityMap.set(logo, true);
            triggerIntro(logo);
        });
        updatePlayState();
    }

    document.addEventListener("visibilitychange", updatePlayState);
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initBrandWordmark);
} else {
    initBrandWordmark();
}
