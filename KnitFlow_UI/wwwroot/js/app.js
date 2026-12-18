/**
 * Güldaş Triko - Ortak Arayüz JavaScript'i
 *
 * Bu dosya VERİ İÇERMEZ. Tüm veriler backend (ASP.NET Core MVC + MSSQL) tarafından
 * Razor ile HTML olarak basılır. Burada yalnızca arayüz davranışları vardır:
 *   1. Sidebar aç/kapa (mobil)
 *   2. Alt panel (Bottom Sheet) aç/kapa + data-* değerlerini form alanlarına doldurma
 *   3. Uzun basma (long-press) algılayıcı
 *   4. Basit istemci tarafı filtreleme (data-filter-*)
 *   5. Eksik / fazla adet farkı göstergesi
 *   6. Onay isteyen formlar
 *   7. Kurumsal site: üst menü, mobil menü, kaydırınca görünme
 */

document.addEventListener("DOMContentLoaded", () => {
    initCustomDatePickers();
    initSidebar();
    initSheets();
    initLongPress();
    initClientFilters();
    initQtyDiff();
    initConfirmForms();
    initSiteNav();
    initReveal();
});

/* ---------------------------------------------------------------
 * 7a. Kurumsal site üst menü + mobil tam ekran menü
 * ------------------------------------------------------------- */
function initSiteNav() {
    const nav = document.getElementById("siteNav");
    if (!nav) return;

    const onScroll = () => nav.classList.toggle("scrolled", window.scrollY > 8);
    onScroll();
    window.addEventListener("scroll", onScroll, { passive: true });

    const toggle = document.getElementById("navToggle");
    const menu = document.getElementById("mobileMenu");
    if (!toggle || !menu) return;

    const setOpen = open => {
        document.body.classList.toggle("nav-open", open);
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
        toggle.setAttribute("aria-label", open ? "Menüyü kapat" : "Menüyü aç");
    };
    toggle.addEventListener("click", () => setOpen(!document.body.classList.contains("nav-open")));
    menu.querySelectorAll("a").forEach(a => a.addEventListener("click", () => setOpen(false)));
    window.addEventListener("resize", () => { if (window.innerWidth >= 992) setOpen(false); });
    document.addEventListener("keydown", e => { if (e.key === "Escape") setOpen(false); });
}

/* ---------------------------------------------------------------
 * 7b. Kaydırınca yumuşak görünme (.reveal)
 * ------------------------------------------------------------- */
function initReveal() {
    const items = document.querySelectorAll(".reveal");
    if (!items.length) return;
    if (!("IntersectionObserver" in window)) {
        items.forEach(el => el.classList.add("in"));
        return;
    }
    const io = new IntersectionObserver(entries => {
        entries.forEach(entry => {
            if (!entry.isIntersecting) return;
            entry.target.classList.add("in");
            io.unobserve(entry.target);
        });
    }, { threshold: 0.12, rootMargin: "0px 0px -40px 0px" });
    items.forEach(el => io.observe(el));
}

/* ---------------------------------------------------------------
 * 1. Sidebar (mobilde sol menü)
 * ------------------------------------------------------------- */
function initSidebar() {
    const toggle = document.getElementById("sidebarToggle");
    const sidebar = document.getElementById("sidebar");
    if (!toggle || !sidebar) return;

    const backdrop = document.createElement("div");
    backdrop.className = "sidebar-backdrop";
    document.body.appendChild(backdrop);

    const close = () => { sidebar.classList.remove("show"); backdrop.classList.remove("show"); };
    toggle.addEventListener("click", () => {
        sidebar.classList.toggle("show");
        backdrop.classList.toggle("show");
    });
    backdrop.addEventListener("click", close);
}

/* ---------------------------------------------------------------
 * 2. Alt Panel (Bottom Sheet)
 *
 * Kullanım:
 *   <div class="bottom-sheet" id="sheetFinish"> ... </div>
 *   Sheet.open("sheetFinish", { bagId: "BAG-101-03", plannedQty: 50 });
 *
 * Panel içindeki şu öğeler otomatik doldurulur:
 *   [data-fill="bagId"]  -> input ise value, değilse textContent
 * ------------------------------------------------------------- */
const Sheet = {
    backdrop: null,

    ensureBackdrop() {
        if (this.backdrop) return this.backdrop;
        this.backdrop = document.createElement("div");
        this.backdrop.className = "bottom-sheet-backdrop";
        this.backdrop.addEventListener("click", () => this.closeAll());
        document.body.appendChild(this.backdrop);
        return this.backdrop;
    },

    open(id, data = {}) {
        const sheet = document.getElementById(id);
        if (!sheet) return;
        this.closeAll(true);

        Object.keys(data).forEach(key => {
            sheet.querySelectorAll(`[data-fill="${key}"]`).forEach(el => {
                if (el.matches("input, textarea, select")) el.value = data[key];
                else el.textContent = data[key];
            });
            sheet.querySelectorAll(`input[type="radio"][value="${data[key]}"]`).forEach(radio => {
                radio.checked = true;
            });
        });

        // Gerçek adet alanı varsa farkı yeniden hesapla
        sheet.querySelectorAll("[data-qty-actual]").forEach(updateQtyDiff);

        const backdrop = this.ensureBackdrop();
        backdrop.style.display = "block";
        requestAnimationFrame(() => {
            backdrop.classList.add("show");
            sheet.classList.add("show");
            sheet.scrollTop = 0;
        });
    },

    closeAll(instant = false) {
        document.querySelectorAll(".bottom-sheet.show").forEach(s => s.classList.remove("show"));
        if (!this.backdrop) return;
        this.backdrop.classList.remove("show");
        if (instant) this.backdrop.style.display = "none";
        else setTimeout(() => { if (this.backdrop) this.backdrop.style.display = "none"; }, 250);
    }
};

function initSheets() {
    // data-sheet-close olan butonlar paneli kapatır
    document.addEventListener("click", e => {
        if (e.target.closest("[data-sheet-close]")) Sheet.closeAll();
    });

    // data-sheet-open="sheetId" olan öğeler tıklanınca paneli açar.
    // Öğenin tüm data-* değerleri panele aktarılır (data-bag-id -> bagId).
    document.addEventListener("click", e => {
        const trigger = e.target.closest("[data-sheet-open]");
        if (!trigger) return;
        e.preventDefault();
        e.stopPropagation();
        Sheet.open(trigger.dataset.sheetOpen, collectData(trigger));
    });
}

/* Bir öğenin (ve varsa en yakın data-bag-id / data-user-id taşıyan satırın) data-* değerlerini toplar */
function collectData(el) {
    const row = el.closest("[data-bag-id], [data-user-id]");
    return Object.assign({}, row ? row.dataset : {}, el.dataset);
}

/* ---------------------------------------------------------------
 * 3. Uzun Basma (Long-press)
 *
 * <tr data-longpress="sheetActions-Bekliyor" data-bag-id="..." ...>
 * Satıra 600ms basılı tutulunca ilgili panel açılır.
 * data-longpress değeri satırın durumuna göre backend tarafından basılır.
 * ------------------------------------------------------------- */
function initLongPress() {
    document.querySelectorAll("[data-longpress]").forEach(el => {
        LongPress.init(el, () => Sheet.open(el.dataset.longpress, collectData(el)));
    });
}

const LongPress = {
    init(element, callback, duration = 600) {
        let timer = null;
        let fired = false;

        const start = e => {
            if (e.type === "mousedown" && e.button !== 0) return;
            if (e.target.closest("button, a, input")) return; // butonlar normal tıklansın
            fired = false;
            element.classList.add("pressing");
            timer = setTimeout(() => {
                fired = true;
                element.classList.remove("pressing");
                if (navigator.vibrate) navigator.vibrate(30);
                callback(e, element);
            }, duration);
        };
        const cancel = () => {
            clearTimeout(timer);
            timer = null;
            element.classList.remove("pressing");
        };

        element.addEventListener("touchstart", start, { passive: true });
        element.addEventListener("touchend", cancel);
        element.addEventListener("touchmove", cancel);
        element.addEventListener("mousedown", start);
        element.addEventListener("mouseup", cancel);
        element.addEventListener("mouseleave", cancel);
        element.addEventListener("contextmenu", e => e.preventDefault());
        element.addEventListener("click", e => { if (fired) e.preventDefault(); });
    }
};

/* ---------------------------------------------------------------
 * 4. İstemci tarafı filtreleme
 *
 * Butonlar: <button data-filter-group="bags" data-filter-value="Siyah|M|PRT-01">
 *           <button data-filter-group="bags" data-filter-value="*">Tümü</button>
 * Satırlar: <tr data-filter-item="bags" data-filter-key="Siyah|M|PRT-01">
 *
 * Arama:    <input data-search-target="ordersTable">
 *           <table id="ordersTable"> satırların metninde arar.
 * ------------------------------------------------------------- */
function initClientFilters() {
    document.querySelectorAll("[data-filter-group]").forEach(btn => {
        btn.addEventListener("click", () => {
            const group = btn.dataset.filterGroup;
            const value = btn.dataset.filterValue;

            document.querySelectorAll(`[data-filter-group="${group}"]`).forEach(b => {
                b.classList.toggle("active", b === btn);
            });
            document.querySelectorAll(`select[data-filter-select="${group}"]`).forEach(s => {
                s.value = value;
            });
            document.querySelectorAll(`[data-filter-item="${group}"]`).forEach(item => {
                item.classList.toggle("d-none", value !== "*" && item.dataset.filterKey !== value);
            });
        });
    });

    document.querySelectorAll("select[data-filter-select]").forEach(select => {
        select.addEventListener("change", () => {
            const group = select.dataset.filterSelect;
            const value = select.value;
            document.querySelectorAll(`[data-filter-group="${group}"]`).forEach(b => {
                b.classList.toggle("active", b.dataset.filterValue === value);
            });
            document.querySelectorAll(`[data-filter-item="${group}"]`).forEach(item => {
                item.classList.toggle("d-none", value !== "*" && item.dataset.filterKey !== value);
            });
        });
    });

    document.querySelectorAll("[data-search-target]").forEach(input => {
        const targetId = input.dataset.searchTarget;
        const table = document.getElementById(targetId);
        input.addEventListener("input", () => {
            const q = input.value.toLocaleLowerCase("tr-TR").trim();
            if (table) {
                table.querySelectorAll("tbody tr").forEach(tr => {
                    const hit = tr.textContent.toLocaleLowerCase("tr-TR").includes(q);
                    tr.classList.toggle("search-hidden", !hit);
                });
            }
            document.querySelectorAll(`[data-search-group="${targetId}"]`).forEach(card => {
                const hit = card.textContent.toLocaleLowerCase("tr-TR").includes(q);
                card.classList.toggle("search-hidden", !hit);
            });
        });
    });
}

/* ---------------------------------------------------------------
 * 5. Eksik / Fazla adet göstergesi
 *
 * <input data-qty-actual data-qty-planned-from="plannedQtyInput" ...>
 * <span data-qty-diff></span>   (aynı form içinde)
 * ------------------------------------------------------------- */
function initQtyDiff() {
    document.querySelectorAll("[data-qty-actual]").forEach(input => {
        input.addEventListener("input", () => updateQtyDiff(input));
        updateQtyDiff(input);
    });

    // +/- adım butonları: <button data-qty-step="1" data-qty-for="actualQty">
    document.addEventListener("click", e => {
        const btn = e.target.closest("[data-qty-step]");
        if (!btn) return;
        const input = document.getElementById(btn.dataset.qtyFor);
        if (!input) return;
        const next = Math.max(0, (parseInt(input.value, 10) || 0) + parseInt(btn.dataset.qtyStep, 10));
        input.value = next;
        updateQtyDiff(input);
    });
}

function updateQtyDiff(input) {
    const form = input.closest("form") || input.parentElement;
    const plannedEl = form.querySelector("[data-qty-planned]");
    const diffEl = form.querySelector("[data-qty-diff]");
    if (!plannedEl || !diffEl) return;

    const planned = parseInt(plannedEl.value ?? plannedEl.textContent, 10) || 0;
    const actual = parseInt(input.value, 10) || 0;
    const diff = actual - planned;

    diffEl.className = "qty-diff";
    if (diff === 0) {
        diffEl.textContent = "Planlanan adet";
        diffEl.classList.add("qty-diff-equal");
    } else if (diff > 0) {
        diffEl.textContent = `+${diff} adet fazla`;
        diffEl.classList.add("qty-diff-over");
    } else {
        diffEl.textContent = `${diff} adet eksik`;
        diffEl.classList.add("qty-diff-under");
    }

    // Fark varsa açıklama alanını öne çıkar
    const note = form.querySelector("[data-qty-note]");
    if (note) note.classList.toggle("d-none", diff === 0);
}

/* ---------------------------------------------------------------
 * 6. Onay isteyen formlar / butonlar
 * <form data-confirm="Silmek istediğinize emin misiniz?">
 * ------------------------------------------------------------- */
function initConfirmForms() {
    document.addEventListener("submit", e => {
        const msg = e.target.dataset.confirm;
        if (msg && !confirm(msg)) e.preventDefault();
    });
}

/* ---------------------------------------------------------------
 * 8. Özel Tarih Seçici Takvim (Ekran Dışına Taşmayan & Çerçeveli)
 * Projedeki tüm <input type="date"> elemanlarını otomatik dönüştürür.
 * Hem Dapper/SQL (YYYY-MM-DD) hem de JS (.value) ile %100 uyumludur.
 * ------------------------------------------------------------- */
function initCustomDatePickers() {
    const dateInputs = document.querySelectorAll('input[type="date"]');
    if (!dateInputs.length) return;

    const MONTHS_TR = [
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    ];
    const WEEKDAYS_TR = ["Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pa"];
    const nativeValueDesc = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, "value");

    function isoToTR(iso) {
        if (!iso || !/^\d{4}-\d{2}-\d{2}$/.test(iso)) return "";
        const [y, m, d] = iso.split("-");
        return `${d}.${m}.${y}`;
    }

    function dateToIso(y, m, d) {
        return `${y}-${String(m + 1).padStart(2, "0")}-${String(d).padStart(2, "0")}`;
    }

    // Tekil, çerçeveli açılır takvim kutusu oluştur
    const popover = document.createElement("div");
    popover.className = "kf-datepicker-popover";
    popover.innerHTML = `
        <div class="kf-dp-header">
            <button type="button" class="kf-dp-nav-btn" data-dp-nav="-1" title="Önceki Ay">
                <i class="bi bi-chevron-left"></i>
            </button>
            <div class="kf-dp-title" id="kfDpTitle">Ekim 2026</div>
            <button type="button" class="kf-dp-nav-btn" data-dp-nav="1" title="Sonraki Ay">
                <i class="bi bi-chevron-right"></i>
            </button>
        </div>
        <div class="kf-dp-weekdays">
            ${WEEKDAYS_TR.map(w => `<span>${w}</span>`).join("")}
        </div>
        <div class="kf-dp-days" id="kfDpDays"></div>
        <div class="kf-dp-footer">
            <button type="button" class="kf-dp-action-btn clear-btn" id="kfDpClear">Temizle</button>
            <button type="button" class="kf-dp-action-btn" id="kfDpToday">Bugün</button>
        </div>
    `;
    document.body.appendChild(popover);

    const titleEl = popover.querySelector("#kfDpTitle");
    const daysEl = popover.querySelector("#kfDpDays");
    const clearBtn = popover.querySelector("#kfDpClear");
    const todayBtn = popover.querySelector("#kfDpToday");

    let activeInput = null;
    let viewYear = 2026;
    let viewMonth = 9; // 0-indexed (9 = Ekim)

    function getTodayIso() {
        const now = new Date();
        return dateToIso(now.getFullYear(), now.getMonth(), now.getDate());
    }

    function renderCalendar() {
        titleEl.textContent = `${MONTHS_TR[viewMonth]} ${viewYear}`;
        daysEl.innerHTML = "";

        const firstDayOfMonth = new Date(viewYear, viewMonth, 1);
        // Pazartesi = 0 ... Pazar = 6
        const startOffset = (firstDayOfMonth.getDay() + 6) % 7;
        const daysInMonth = new Date(viewYear, viewMonth + 1, 0).getDate();
        const daysInPrevMonth = new Date(viewYear, viewMonth, 0).getDate();

        const selectedIso = activeInput ? activeInput.value : "";
        const todayIso = getTodayIso();

        // Önceki ayın sarkan günleri
        for (let i = startOffset - 1; i >= 0; i--) {
            const d = daysInPrevMonth - i;
            const prevDate = new Date(viewYear, viewMonth - 1, d);
            const iso = dateToIso(prevDate.getFullYear(), prevDate.getMonth(), prevDate.getDate());
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "kf-dp-day other-month";
            btn.textContent = d;
            btn.addEventListener("click", e => {
                e.stopPropagation();
                selectIsoDate(iso);
            });
            daysEl.appendChild(btn);
        }

        // Bu ayın günleri
        for (let d = 1; d <= daysInMonth; d++) {
            const iso = dateToIso(viewYear, viewMonth, d);
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "kf-dp-day";
            if (iso === todayIso) btn.classList.add("today");
            if (iso === selectedIso) btn.classList.add("selected");
            btn.textContent = d;
            btn.addEventListener("click", e => {
                e.stopPropagation();
                selectIsoDate(iso);
            });
            daysEl.appendChild(btn);
        }

        // Sonraki ayın günleri (toplam 42 hücre = 6 satır sabit boy)
        const totalCells = startOffset + daysInMonth;
        const trailing = (7 - (totalCells % 7)) % 7;
        for (let d = 1; d <= trailing; d++) {
            const nextDate = new Date(viewYear, viewMonth + 1, d);
            const iso = dateToIso(nextDate.getFullYear(), nextDate.getMonth(), nextDate.getDate());
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "kf-dp-day other-month";
            btn.textContent = d;
            btn.addEventListener("click", e => {
                e.stopPropagation();
                selectIsoDate(iso);
            });
            daysEl.appendChild(btn);
        }
    }

    function positionPopover(input) {
        const rect = input.getBoundingClientRect();
        const vw = document.documentElement.clientWidth || window.innerWidth;
        const vh = document.documentElement.clientHeight || window.innerHeight;
        const popW = Math.min(268, vw - 20);
        popover.style.width = `${popW}px`;

        const popH = popover.offsetHeight || 295;

        // Yatayda telefon/ekran dışına taşmasını kesin olarak engelle
        let left = rect.left;
        if (left + popW > vw - 10) {
            left = vw - popW - 10;
        }
        if (left < 10) {
            left = 10;
        }

        // Dikeyde altta yer yoksa inputun üstüne aç, yine sığmazsa ekran içine sabitle
        let top = rect.bottom + 6;
        if (top + popH > vh - 10) {
            if (rect.top - popH - 6 >= 10) {
                top = rect.top - popH - 6;
            } else {
                top = Math.max(10, vh - popH - 10);
            }
        }

        popover.style.left = `${Math.round(left)}px`;
        popover.style.top = `${Math.round(top)}px`;
    }

    function openForInput(input) {
        activeInput = input;
        const currentIso = input.value;
        if (currentIso && /^\d{4}-\d{2}-\d{2}$/.test(currentIso)) {
            const [y, m] = currentIso.split("-").map(Number);
            viewYear = y;
            viewMonth = m - 1;
        } else {
            const now = new Date();
            viewYear = now.getFullYear();
            viewMonth = now.getMonth();
        }
        renderCalendar();
        popover.classList.add("show");
        positionPopover(input);
    }

    function closePopover() {
        popover.classList.remove("show");
        activeInput = null;
    }

    function selectIsoDate(iso) {
        if (!activeInput) return;
        const target = activeInput;
        target.value = iso;
        target.dispatchEvent(new Event("input", { bubbles: true }));
        target.dispatchEvent(new Event("change", { bubbles: true }));
        closePopover();
    }

    popover.querySelectorAll("[data-dp-nav]").forEach(btn => {
        btn.addEventListener("click", e => {
            e.stopPropagation();
            const delta = parseInt(btn.dataset.dpNav, 10);
            const next = new Date(viewYear, viewMonth + delta, 1);
            viewYear = next.getFullYear();
            viewMonth = next.getMonth();
            renderCalendar();
        });
    });

    clearBtn.addEventListener("click", e => {
        e.stopPropagation();
        selectIsoDate("");
    });

    todayBtn.addEventListener("click", e => {
        e.stopPropagation();
        selectIsoDate(getTodayIso());
    });

    // Her bir input[type="date"] elemanını dönüştür
    dateInputs.forEach(input => {
        const initialIso = input.getAttribute("value") || input.value || "";
        const fieldName = input.getAttribute("name") || "";

        // Görsel sarmalayıcı + takvim ikonu
        const wrapper = document.createElement("div");
        wrapper.className = "kf-date-wrapper";
        input.parentNode.insertBefore(wrapper, input);
        wrapper.appendChild(input);

        const icon = document.createElement("i");
        icon.className = "bi bi-calendar3 kf-date-icon";
        wrapper.appendChild(icon);

        // Backend (Dapper / ASP.NET Core) form post/get için gizli ISO input
        let hiddenInput = null;
        if (fieldName) {
            hiddenInput = document.createElement("input");
            hiddenInput.type = "hidden";
            hiddenInput.name = fieldName;
            hiddenInput.value = initialIso;
            wrapper.appendChild(hiddenInput);
            input.removeAttribute("name");
        }

        // Tarayıcının çerçevesiz/taşan yerel takvimini devre dışı bırak
        input.type = "text";
        input.readOnly = true;
        input.autocomplete = "off";
        input.placeholder = input.getAttribute("placeholder") || "gg.aa.yyyy";
        input.classList.add("kf-date-input");

        // JS tarafında input.value okunduğunda/yazıldığında YYYY-MM-DD ile çalışmaya devam etsin,
        // ekranda ise gg.aa.yyyy olarak görünsün
        Object.defineProperty(input, "value", {
            configurable: true,
            enumerable: true,
            get() {
                return this.dataset.isoValue || "";
            },
            set(val) {
                const cleanIso = val ? String(val).trim() : "";
                this.dataset.isoValue = cleanIso;
                if (hiddenInput) hiddenInput.value = cleanIso;
                nativeValueDesc.set.call(this, isoToTR(cleanIso));
            }
        });

        input.value = initialIso;

        input.addEventListener("click", e => {
            e.stopPropagation();
            if (activeInput === input && popover.classList.contains("show")) {
                closePopover();
            } else {
                openForInput(input);
            }
        });
    });

    // Dışarı tıklanınca, ESC basılınca veya ekran boyutu değişince kapat / yeniden konumlandır
    document.addEventListener("click", e => {
        if (!popover.classList.contains("show")) return;
        if (!popover.contains(e.target) && (!activeInput || !activeInput.contains(e.target))) {
            closePopover();
        }
    });

    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && popover.classList.contains("show")) {
            closePopover();
        }
    });

    window.addEventListener("resize", () => {
        if (popover.classList.contains("show") && activeInput) {
            positionPopover(activeInput);
        }
    });

    window.addEventListener("scroll", () => {
        if (popover.classList.contains("show") && activeInput) {
            positionPopover(activeInput);
        }
    }, true);
}

