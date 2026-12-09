/* ============================================================
   SOMER - Dark / Light Theme Toggle (Production Ready)
   ============================================================ */
(function () {
    'use strict';

    const THEME_KEY = 'somer-theme';
    const COLOR_KEY = 'somer-color';
    const html = document.documentElement;

    /* ---------- حفظ الألوان المخصصة ---------- */
    const COLOR_PALETTES = {
        blue: ['#244ba7', '#173b8e'],
        purple: ['#7c3aed', '#5b21b6'],
        green: ['#059669', '#047857'],
        orange: ['#ea580c', '#c2410c'],
        red: ['#dc2626', '#b91c1c'],
        pink: ['#ec4899', '#db2777']
    };

    function getSavedTheme() {
        try {
            const saved = localStorage.getItem(THEME_KEY);
            if (saved === 'dark' || saved === 'light') return saved;
            return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
        } catch (e) {
            return 'light';
        }
    }

    function applyTheme(theme) {
        html.setAttribute('data-theme', theme);
        html.style.colorScheme = theme === 'dark' ? 'dark' : 'light';

        // تحديث meta theme-color (شريط الحالة في الجوال)
        const meta = document.querySelector('meta[name="theme-color"]');
        if (meta) {
            meta.setAttribute('content', theme === 'dark' ? '#0f1419' : '#ffffff');
        }

        // تحديث أيقونة كل الأزرار
        document.querySelectorAll('[data-theme-toggle]').forEach(btn => {
            const icon = btn.querySelector('i');
            if (icon) {
                icon.className = theme === 'dark' ? 'fas fa-sun' : 'fas fa-moon';
            }
            btn.setAttribute('aria-pressed', theme === 'dark' ? 'true' : 'false');
            btn.setAttribute('title', theme === 'dark' ? 'الوضع الفاتح' : 'الوضع المظلم');
        });
    }

    function applyColor(colorKey) {
        const palette = COLOR_PALETTES[colorKey];
        if (!palette) return;

        if (html.getAttribute('data-theme') === 'dark') {
            // في الوضع المظلم نستخدم ألوان أفتح قليلاً
            html.style.setProperty('--somer-primary', lightenColor(palette[0], 30));
            html.style.setProperty('--somer-primary-dark', lightenColor(palette[1], 20));
        } else {
            html.style.setProperty('--somer-primary', palette[0]);
            html.style.setProperty('--somer-primary-dark', palette[1]);
        }
    }

    function lightenColor(hex, percent) {
        const num = parseInt(hex.replace('#', ''), 16);
        const amt = Math.round(2.55 * percent);
        const R = Math.min(255, (num >> 16) + amt);
        const G = Math.min(255, ((num >> 8) & 0x00FF) + amt);
        const B = Math.min(255, (num & 0x0000FF) + amt);
        return '#' + (0x1000000 + R * 0x10000 + G * 0x100 + B).toString(16).slice(1);
    }

    /* ---------- التطبيق الفوري (قبل الرسم) ---------- */
    applyTheme(getSavedTheme());
    const savedColor = localStorage.getItem(COLOR_KEY);
    if (savedColor) applyColor(savedColor);

    /* ---------- دالة التبديل العامة ---------- */
    window.toggleTheme = function () {
        const current = html.getAttribute('data-theme') || 'light';
        const next = current === 'dark' ? 'light' : 'dark';

        // تأثير انتقال ناعم
        html.classList.add('theme-transitioning');
        applyTheme(next);

        try { localStorage.setItem(THEME_KEY, next); } catch (e) { }

        // إعادة تطبيق اللون بعد تغيير الثيم
        const color = localStorage.getItem(COLOR_KEY);
        if (color) applyColor(color);

        // مزامنة checkbox في الإعدادات
        const cb = document.getElementById('darkModeToggle');
        if (cb) cb.checked = (next === 'dark');

        // إخفاء تأثير الانتقال لاحقاً
        setTimeout(() => html.classList.remove('theme-transitioning'), 300);

        // إرسال للسيرفر (اختياري وصامت)
        try {
            fetch('/Account/SaveTheme', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ theme: next })
            }).catch(() => { });
        } catch (e) { }

        window.dispatchEvent(new CustomEvent('somer-theme-changed', { detail: { theme: next } }));
    };

    window.applyColorTheme = function (colorKey) {
        applyColor(colorKey);
        try { localStorage.setItem(COLOR_KEY, colorKey); } catch (e) { }
    };

    /* ---------- مزامنة بين التبويبات ---------- */
    window.addEventListener('storage', (e) => {
        if (e.key === THEME_KEY && e.newValue) {
            applyTheme(e.newValue);
        }
        if (e.key === COLOR_KEY && e.newValue) {
            applyColor(e.newValue);
        }
    });

    /* ---------- تحديث الأيقونات عند الجاهزية ---------- */
    document.addEventListener('DOMContentLoaded', () => {
        applyTheme(html.getAttribute('data-theme') || 'light');
    });

    /* ---------- مراقبة تغيير تفضيل النظام ---------- */
    const mq = window.matchMedia('(prefers-color-scheme: dark)');
    mq.addEventListener?.('change', (e) => {
        if (!localStorage.getItem(THEME_KEY)) {
            applyTheme(e.matches ? 'dark' : 'light');
        }
    });
})();