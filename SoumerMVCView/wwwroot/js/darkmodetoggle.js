// ==========================================
// ميزة الوضع المظلم/الفاتح - تعمل على كل الصفحات
// ==========================================
(function () {
    const THEME_KEY = 'somer-theme';
    const html = document.documentElement;

    // 1. تطبيق الثيم المحفوظ فوراً (قبل الرسم لتجنب الوميض)
    function getSavedTheme() {
        try {
            return localStorage.getItem(THEME_KEY) ||
                (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
        } catch { return 'light'; }
    }

    function applyTheme(theme) {
        html.setAttribute('data-theme', theme);
        html.style.colorScheme = theme;
    }

    // تطبيق فوري
    applyTheme(getSavedTheme());

    // 2. دالة التبديل العامة
    window.toggleTheme = function () {
        const current = html.getAttribute('data-theme') || 'light';
        const next = current === 'dark' ? 'light' : 'dark';
        applyTheme(next);
        try {
            localStorage.setItem(THEME_KEY, next);
        } catch (e) { console.warn('Cannot save theme:', e); }

        // مزامنة مع checkbox في صفحة الإعدادات إن وجد
        const toggle = document.getElementById('darkModeToggle');
        if (toggle) toggle.checked = (next === 'dark');

        // تحديث أيقونة الزر إن وجد
        document.querySelectorAll('[data-theme-toggle]').forEach(btn => {
            const icon = btn.querySelector('i');
            if (icon) {
                icon.className = next === 'dark'
                    ? 'fas fa-sun'
                    : 'fas fa-moon';
            }
            btn.setAttribute('title', next === 'dark' ? 'الوضع الفاتح' : 'الوضع المظلم');
        });

        // مزامنة عبر التبويبات الأخرى
        window.dispatchEvent(new CustomEvent('somer-theme-changed', { detail: { theme: next } }));
    };

    // 3. مزامنة عند تغيير الثيم في تبويب آخر
    window.addEventListener('storage', (e) => {
        if (e.key === THEME_KEY && e.newValue) {
            applyTheme(e.newValue);
        }
    });

    // 4. تحديث أيقونات الأزرار عند التحميل
    document.addEventListener('DOMContentLoaded', () => {
        const current = html.getAttribute('data-theme') || 'light';
        document.querySelectorAll('[data-theme-toggle]').forEach(btn => {
            const icon = btn.querySelector('i');
            if (icon) {
                icon.className = current === 'dark' ? 'fas fa-sun' : 'fas fa-moon';
            }
        });
    });
})();