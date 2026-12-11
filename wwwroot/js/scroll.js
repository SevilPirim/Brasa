// File: wwwroot/js/scroll.js
// Stage 5C smooth scroll & ScrollTrigger choreography:
// - Lenis 1.1.13 (lerp: 0.1, virtualScroll exponential easing rate 6, programmatic: false)
// - history.scrollRestoration = "manual" + undo foreign scrolls during first 3 s
// - Keyboard navigation via e.code: KeyS (smooth cruise toggle), Equal/NumpadAdd (+), Minus/NumpadSubtract (-)
// - Sticky 340vh Fire-to-Plate: growing clip-path circles, temp dial scrub (20->900->480->56), 3-part progress bar
// - Chef's Counter parallax, CTA clip-path reveal, giant footer word slide, hero WebGL render skip offscreen
// - Background img.decode() preloading for jank-free transitions

const FOREIGN_SCROLL_GUARD_MS = 3000;
const VIRTUAL_EASING_RATE = 6;

export async function preloadAndDecodeImages(urls) {
    const unique = [...new Set((urls || []).filter(Boolean))];
    const jobs = unique.map(async (src) => {
        const img = new Image();
        img.decoding = "async";
        img.src = src;
        if (typeof img.decode === "function") {
            await img.decode();
        }
    });
    await Promise.allSettled(jobs);
}

function gatherPreloadUrls() {
    const urls = [];
    document.querySelectorAll("[data-hero-dish-tab][data-unsplash-id]").forEach((tab) => {
        urls.push(`https://images.unsplash.com/photo-${tab.dataset.unsplashId}?w=900&h=900&q=82&auto=format&fit=crop`);
    });
    document.querySelectorAll(".process-photo, .counter-photo-img, [data-about-primary-img], [data-about-secondary-img]").forEach((img) => {
        if (img.src) urls.push(img.src);
    });
    return urls;
}

function initScrollExperience() {
    if ("scrollRestoration" in window.history) {
        window.history.scrollRestoration = "manual";
    }

    const prefersReducedMotion = Boolean(
        window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches
    );

    const hasGsap = typeof window.gsap !== "undefined" && typeof window.ScrollTrigger !== "undefined";
    const hasLenis = typeof window.Lenis !== "undefined";

    if (hasGsap) {
        window.gsap.registerPlugin(window.ScrollTrigger);
        window.BrasaMotionActive = true;
    }

    // Foreign scroll protection during initial 3 seconds after load
    const bootWallMs = performance.now();
    let userScrolled = false;
    let isLenisScrolling = false;
    let cruiseActive = false;
    let cruiseRate = 1.0;

    if (window.scrollY > 0 && !window.location.hash) {
        window.scrollTo(0, 0);
    }

    let lenis = null;
    if (hasLenis && !prefersReducedMotion) {
        lenis = new window.Lenis({
            lerp: 0.1,
            smoothWheel: true,
            syncTouch: false,
            easing: (t) => (t >= 1 ? 1 : 1 - Math.exp(-VIRTUAL_EASING_RATE * t)),
            virtualScroll: () => {
                // Pause page scroll smoothly while modal, cart, account, or search overlay is open
                if (window.BrasaOverlays?.hasAnyBlockingOpen?.()
                    || document.querySelector(".brasa-modal-backdrop.open, .cart-drawer.open, .acc-backdrop.open, .acc-drawer-backdrop.open, .acc-drawer.open, .search-backdrop.open")) {
                    return false;
                }
                userScrolled = true;
                cruiseActive = false;
                return true;
            }
        });

        window.BrasaLenis = lenis;

        lenis.on("scroll", () => {
            isLenisScrolling = true;
            if (hasGsap) window.ScrollTrigger.update();
        });
    }

    const markUserInput = () => {
        userScrolled = true;
    };
    window.addEventListener("wheel", markUserInput, { passive: true });
    window.addEventListener("touchstart", markUserInput, { passive: true });
    window.addEventListener("pointerdown", markUserInput, { passive: true });

    window.addEventListener("scroll", () => {
        const withinGuard = (performance.now() - bootWallMs) <= FOREIGN_SCROLL_GUARD_MS;
        if (withinGuard && !userScrolled && !isLenisScrolling && window.scrollY > 2) {
            if (lenis) {
                lenis.scrollTo(0, { immediate: true, force: true, programmatic: false });
            }
            window.scrollTo(0, 0);
        }
        isLenisScrolling = false;
    }, { passive: true });

    function scrollToTarget(target, offsetPx = -72) {
        userScrolled = true;
        if (lenis) {
            lenis.scrollTo(target, {
                offset: offsetPx,
                lerp: 0.1,
                programmatic: false
            });
            return;
        }
        if (typeof target === "number") {
            window.scrollTo({ top: target, behavior: prefersReducedMotion ? "auto" : "smooth" });
        } else if (target && typeof target.scrollIntoView === "function") {
            target.scrollIntoView({ behavior: prefersReducedMotion ? "auto" : "smooth", block: "start" });
        }
    }

    // Wire anchor links cleanly to Lenis
    document.querySelectorAll('a[href^="#"]').forEach((anchor) => {
        anchor.addEventListener("click", (e) => {
            const href = anchor.getAttribute("href");
            if (!href || href === "#") return;
            const targetEl = document.querySelector(href);
            if (!targetEl) return;
            e.preventDefault();
            cruiseActive = false;
            scrollToTarget(targetEl, -72);
        });
    });

    // Keyboard shortcuts using e.code: KeyS (cruise toggle), Equal/NumpadAdd (+), Minus/NumpadSubtract (-)
    document.addEventListener("keydown", (e) => {
        if (e.metaKey || e.ctrlKey || e.altKey) return;
        const tag = (e.target?.tagName || "").toUpperCase();
        if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT" || e.target?.isContentEditable) return;
        if (window.BrasaOverlays?.hasAnyBlockingOpen?.()
            || document.querySelector(".brasa-modal-backdrop.open, .cart-drawer.open, .acc-backdrop.open, .acc-drawer-backdrop.open, .acc-drawer.open, .search-backdrop.open")) return;

        if (e.code === "KeyS") {
            e.preventDefault();
            userScrolled = true;
            cruiseActive = !cruiseActive;
            if (!lenis && cruiseActive) {
                window.scrollBy({ top: window.innerHeight * 0.8, behavior: "smooth" });
                cruiseActive = false;
            }
        } else if (e.code === "Equal" || e.code === "NumpadAdd") {
            e.preventDefault();
            userScrolled = true;
            if (cruiseActive) {
                cruiseRate = Math.min(3.5, cruiseRate + 0.5);
            } else {
                const nextY = Math.min(
                    document.documentElement.scrollHeight - window.innerHeight,
                    window.scrollY + window.innerHeight * 0.8
                );
                scrollToTarget(nextY, 0);
            }
        } else if (e.code === "Minus" || e.code === "NumpadSubtract") {
            e.preventDefault();
            userScrolled = true;
            if (cruiseActive) {
                cruiseRate = Math.max(0.5, cruiseRate - 0.5);
            } else {
                const prevY = Math.max(0, window.scrollY - window.innerHeight * 0.8);
                scrollToTarget(prevY, 0);
            }
        }
    });

    // Synchronize Lenis + auto-cruise inside unified GSAP ticker loop
    if (hasGsap && lenis) {
        window.gsap.ticker.add((timeSec, deltaMs) => {
            if (cruiseActive) {
                const dt = Math.min(0.05, (deltaMs || 16.6) * 0.001);
                const maxScroll = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
                const next = Math.min(maxScroll, lenis.scroll + dt * 210 * cruiseRate);
                lenis.scrollTo(next, { immediate: false, lerp: 0.1, programmatic: false });
                if (next >= maxScroll - 2) {
                    cruiseActive = false;
                }
            }
            lenis.raf(timeSec * 1000);
        });
        window.gsap.ticker.lagSmoothing(0);
    }

    // ------------------------------------------------------------------------
    // ScrollTrigger Animations (340vh Fire-to-Plate, Parallax, CTA, Footer, Hero Skip)
    // ------------------------------------------------------------------------
    if (hasGsap) {
        const ScrollTrigger = window.ScrollTrigger;

        // 1. Hero render skip when scrolled out
        const heroSection = document.querySelector("[data-hero-section]");
        if (heroSection) {
            ScrollTrigger.create({
                trigger: heroSection,
                start: "top top",
                end: "bottom top",
                onLeave: () => window.BrasaHeroGL?.setPaused?.(true),
                onEnterBack: () => window.BrasaHeroGL?.setPaused?.(false)
            });
        }

        // 2. Sticky 340vh "From fire to plate" section is driven by process.js
        // 3. Chef's Counter photo parallax
        const counterWrap = document.querySelector("[data-counter-parallax-wrap]");
        const counterImg = document.querySelector("[data-counter-parallax-img]");
        if (counterWrap && counterImg && !prefersReducedMotion) {
            window.gsap.fromTo(
                counterImg,
                { yPercent: -10, scale: 1.08 },
                {
                    yPercent: 10,
                    scale: 1.08,
                    ease: "none",
                    scrollTrigger: {
                        trigger: counterWrap,
                        start: "top bottom",
                        end: "bottom top",
                        scrub: true
                    }
                }
            );
        }

        // 4. CTA clip-path reveal
        const ctaReveal = document.querySelector("[data-cta-reveal]");
        if (ctaReveal && !prefersReducedMotion) {
            window.gsap.fromTo(
                ctaReveal,
                { clipPath: "inset(12% 7% 12% 7% round 24px)", opacity: 0.25, y: 24 },
                {
                    clipPath: "inset(0% 0% 0% 0% round 0px)",
                    opacity: 1,
                    y: 0,
                    ease: "power2.out",
                    scrollTrigger: {
                        trigger: ctaReveal,
                        start: "top 86%",
                        end: "top 44%",
                        scrub: 0.6
                    }
                }
            );
        }

        // 5. Giant footer word slide
        const footerWrap = document.querySelector("[data-footer-word-wrap]");
        const footerWord = document.querySelector("[data-footer-giant-word]");
        if (footerWrap && footerWord && !prefersReducedMotion) {
            window.gsap.fromTo(
                footerWord,
                { xPercent: -8, yPercent: 28, opacity: 0.14 },
                {
                    xPercent: 0,
                    yPercent: 0,
                    opacity: 0.92,
                    ease: "none",
                    scrollTrigger: {
                        trigger: footerWrap,
                        start: "top bottom",
                        end: "bottom bottom",
                        scrub: true
                    }
                }
            );
        }

        // Re-measure ScrollTrigger cleanly when language or menu async renders change document height
        window.addEventListener("brasa:lang", () => {
            window.setTimeout(() => ScrollTrigger.refresh(), 120);
        });
    }

    // Eager img.decode() preloading during idle slot
    const scheduleDecode = window.requestIdleCallback || ((cb) => window.setTimeout(cb, 250));
    scheduleDecode(() => {
        preloadAndDecodeImages(gatherPreloadUrls());
    });
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initScrollExperience);
} else {
    initScrollExperience();
}
