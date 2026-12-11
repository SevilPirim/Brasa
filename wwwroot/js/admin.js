// File: wwwroot/js/admin.js
document.addEventListener("DOMContentLoaded", () => {
    initSidebarToggle();
    initLangTabs();
    initImagePreviews();
    initAboutStatsEditor();
    initBulkCheckboxes();
});

function initBulkCheckboxes() {
    document.querySelectorAll("[data-select-all]").forEach((master) => {
        const selector = master.dataset.selectAll;
        if (!selector) return;
        const targets = () => Array.from(document.querySelectorAll(selector));

        master.addEventListener("change", () => {
            targets().forEach((cb) => {
                cb.checked = master.checked;
            });
        });
    });
}

function initSidebarToggle() {
    const sidebar = document.querySelector("[data-admin-sidebar]");
    const backdrop = document.querySelector("[data-sidebar-backdrop]");
    const toggleBtns = document.querySelectorAll("[data-sidebar-toggle]");

    if (!sidebar || !backdrop) return;

    const setOpen = (isOpen) => {
        sidebar.classList.toggle("open", isOpen);
        backdrop.classList.toggle("open", isOpen);
    };

    toggleBtns.forEach((btn) => {
        btn.addEventListener("click", () => setOpen(!sidebar.classList.contains("open")));
    });

    backdrop.addEventListener("click", () => setOpen(false));
}

function initLangTabs() {
    document.querySelectorAll("[data-lang-tabs]").forEach((group) => {
        const buttons = Array.from(group.querySelectorAll("[data-lang-tab]"));
        const panels = Array.from(group.querySelectorAll("[data-lang-panel]"));

        const activate = (lang) => {
            buttons.forEach((btn) => {
                btn.classList.toggle("active", btn.dataset.langTab === lang);
            });
            panels.forEach((panel) => {
                panel.classList.toggle("hidden", panel.dataset.langPanel !== lang);
            });
        };

        buttons.forEach((btn) => {
            btn.addEventListener("click", () => activate(btn.dataset.langTab));
        });

        let firstErrorLang = null;
        panels.forEach((panel) => {
            const hasError = panel.querySelector(".input-validation-error, .field-validation-error:not(:empty)");
            if (hasError) {
                const lang = panel.dataset.langPanel;
                const btn = buttons.find((b) => b.dataset.langTab === lang);
                if (btn) btn.classList.add("has-error");
                if (!firstErrorLang) firstErrorLang = lang;
            }
        });

        const defaultLang = document.body?.dataset?.adminLang === "en" ? "en" : "az";
        activate(firstErrorLang || defaultLang);
    });
}

function initImagePreviews() {
    document.querySelectorAll("[data-image-input]").forEach((input) => {
        const previewId = input.dataset.imageInput;
        const preview = document.getElementById(previewId);
        if (!preview) return;

        const update = () => {
            const raw = (input.value || "").trim();
            if (!raw) {
                preview.removeAttribute("src");
                preview.style.opacity = "0.25";
                return;
            }

            const resolved = (/^https?:\/\//i.test(raw) || raw.startsWith("/"))
                ? raw
                : `https://images.unsplash.com/photo-${raw}?w=900&q=80&auto=format&fit=crop`;

            preview.src = resolved;
            preview.style.opacity = "1";
        };

        input.addEventListener("input", update);
        update();
    });
}

function initAboutStatsEditor() {
    const container = document.querySelector("[data-stats-container]");
    const template = document.getElementById("about-stat-template");
    const addBtn = document.querySelector("[data-add-stat]");

    if (!container || !template || !addBtn) return;

    const reindex = () => {
        const rows = Array.from(container.querySelectorAll(".stat-row"));
        rows.forEach((row, index) => {
            const badge = row.querySelector("[data-stat-index]");
            if (badge) badge.textContent = `#${index + 1}`;

            row.querySelectorAll("[data-field]").forEach((field) => {
                const prop = field.dataset.field;
                field.name = `Stats[${index}].${prop}`;
                field.id = `Stats_${index}__${prop}`;
                if (prop === "SortOrder") {
                    field.value = String(index + 1);
                }
            });
        });
    };

    const bindRowActions = (row) => {
        const upBtn = row.querySelector("[data-move-up]");
        const downBtn = row.querySelector("[data-move-down]");
        const removeBtn = row.querySelector("[data-remove-stat]");

        if (upBtn) {
            upBtn.addEventListener("click", () => {
                const prev = row.previousElementSibling;
                if (prev) {
                    container.insertBefore(row, prev);
                    reindex();
                }
            });
        }

        if (downBtn) {
            downBtn.addEventListener("click", () => {
                const next = row.nextElementSibling;
                if (next) {
                    container.insertBefore(next, row);
                    reindex();
                }
            });
        }

        if (removeBtn) {
            removeBtn.addEventListener("click", () => {
                row.remove();
                reindex();
            });
        }
    };

    container.querySelectorAll(".stat-row").forEach(bindRowActions);
    reindex();

    addBtn.addEventListener("click", () => {
        const fragment = template.content.cloneNode(true);
        const newRow = fragment.querySelector(".stat-row");
        if (!newRow) return;
        container.appendChild(newRow);
        bindRowActions(newRow);
        reindex();
    });
}
