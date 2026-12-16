/*
 * Soumer Notification System — نظام التنبيهات الموحّد
 * يعتمد على SweetAlert2 إن وُجد، وله Fallback خاص.
 * الاستخدام:
 *   SoumerNotify.success('تم الحفظ');
 *   SoumerNotify.error('فشل الاتصال');
 *   SoumerNotify.confirm({ title: '...', text: '...' }).then(ok => ...)
 *   SoumerNotify.dangerConfirm({ requireTyping: 'DELETE' }).then(ok => ...)
 */
(function (window, document) {
    'use strict';

    const C = {
        primary: '#210057',
        primaryDark: '#180040',
        danger: '#dc2626',
        success: '#10b981',
        warning: '#f59e0b',
        info: '#3b82f6'
    };

    const hasSwal = () => typeof window.Swal !== 'undefined';

    function escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    /* ============ Toast (غير معطِّل) ============ */
    function toast(message, type = 'success', opts = {}) {
        if (hasSwal()) {
            return Swal.fire({
                toast: true,
                position: opts.position || 'top-end',
                icon: type,
                title: message,
                showConfirmButton: false,
                timer: opts.timer || 3400,
                timerProgressBar: true,
                customClass: { popup: 'soumer-swal-toast' },
                didOpen: (el) => {
                    el.addEventListener('mouseenter', Swal.stopTimer);
                    el.addEventListener('mouseleave', Swal.resumeTimer);
                }
            });
        }
        showFallbackToast(message, type);
    }

    function showFallbackToast(message, type) {
        const existing = document.getElementById('soumer-fallback-toast');
        if (existing) existing.remove();

        const bg = { success: C.success, error: C.danger, warning: C.warning, info: C.info }[type] || C.success;
        const icon = { success: 'fa-circle-check', error: 'fa-circle-exclamation', warning: 'fa-triangle-exclamation', info: 'fa-circle-info' }[type] || 'fa-circle-check';

        if (!document.getElementById('soumer-notify-styles')) {
            const s = document.createElement('style');
            s.id = 'soumer-notify-styles';
            s.textContent = `
                @keyframes soumerToastIn {
                    from { opacity: 0; transform: translate(-50%, -20px); }
                    to   { opacity: 1; transform: translate(-50%, 0); }
                }
                .soumer-swal-toast { font-family: 'Tajawal','Cairo',sans-serif !important; direction: rtl; }
                .soumer-swal-popup { border-radius: 20px !important; font-family: 'Tajawal','Cairo',sans-serif !important; }
            `;
            document.head.appendChild(s);
        }

        const el = document.createElement('div');
        el.id = 'soumer-fallback-toast';
        el.style.cssText = `
            position: fixed; top: 20px; left: 50%; transform: translateX(-50%);
            display: flex; align-items: center; gap: 10px;
            padding: 14px 22px; border-radius: 14px;
            background: ${bg}; color: #fff;
            font: 700 0.9rem 'Tajawal', sans-serif;
            z-index: 999999; box-shadow: 0 12px 32px rgba(0,0,0,.25);
            animation: soumerToastIn .3s ease-out;
            direction: rtl; max-width: calc(100vw - 40px);
        `;
        el.innerHTML = `<i class="fas ${icon}"></i><span>${escapeHtml(message)}</span>`;
        document.body.appendChild(el);
        setTimeout(() => {
            el.style.opacity = '0';
            el.style.transition = 'opacity .3s';
            setTimeout(() => el.remove(), 300);
        }, 3400);
    }

    /* ============ Confirm Dialog ============ */
    function confirm(options = {}) {
        return new Promise((resolve) => {
            if (!hasSwal()) {
                resolve(window.confirm(options.text || options.title || 'تأكيد؟'));
                return;
            }
            Swal.fire({
                title: options.title || 'هل أنت متأكد؟',
                html: options.html || escapeHtml(options.text || ''),
                icon: options.icon || 'question',
                showCancelButton: true,
                confirmButtonText: options.confirmText || 'نعم',
                cancelButtonText: options.cancelText || 'إلغاء',
                confirmButtonColor: options.confirmColor || C.primary,
                cancelButtonColor: options.cancelColor || '#64748b',
                reverseButtons: true,
                focusCancel: true,
                customClass: { popup: 'soumer-swal-popup' }
            }).then(r => resolve(r.isConfirmed));
        });
    }

    /* ============ Danger Confirm (متعدد الخطوات) ============ */
    async function dangerConfirm(options = {}) {
        const step1 = await confirm({
            title: options.title || '⚠️ تحذير خطير',
            html: options.html || '<p>هذا الإجراء <strong>لا يمكن التراجع عنه</strong>.</p>',
            icon: 'warning',
            confirmText: options.confirmText || 'متابعة',
            cancelText: options.cancelText || 'إلغاء',
            confirmColor: C.danger
        });
        if (!step1) return false;

        if (options.requireTyping) {
            const word = options.requireTyping;
            const { value } = await Swal.fire({
                title: 'تأكيد نهائي',
                html: `اكتب <strong style="color:${C.danger}">${escapeHtml(word)}</strong> للتأكيد`,
                input: 'text',
                inputPlaceholder: word,
                showCancelButton: true,
                confirmButtonText: options.confirmText || 'تأكيد الحذف',
                cancelButtonText: 'إلغاء',
                confirmButtonColor: C.danger,
                cancelButtonColor: '#64748b',
                reverseButtons: true,
                inputValidator: (v) => (v && v.toUpperCase() === word.toUpperCase()) ? null : 'الكلمة غير مطابقة'
            });
            if (!value) return false;
        }
        return true;
    }

    /* ============ Loading ============ */
    function loading(title = 'جارٍ المعالجة...') {
        if (!hasSwal()) return;
        Swal.fire({
            title,
            allowOutsideClick: false,
            allowEscapeKey: false,
            didOpen: () => Swal.showLoading()
        });
    }
    function close() { if (hasSwal()) Swal.close(); }

    /* ============ Fetch + Notify ============ */
    async function request(url, opts = {}) {
        const {
            method = 'GET',
            headers = {},
            body = null,
            successMessage = null,
            errorMessage = 'حدث خطأ غير متوقع',
            showLoading = true
        } = opts;

        if (showLoading) loading();
        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            const h = { ...headers };
            if (token && !h['RequestVerificationToken']) h['RequestVerificationToken'] = token;
            if (body && !h['Content-Type']) h['Content-Type'] = 'application/json';

            const res = await fetch(url, {
                method, headers: h,
                body: body ? (typeof body === 'string' ? body : JSON.stringify(body)) : null,
                credentials: 'same-origin'
            });

            close();

            if (!res.ok) {
                let msg = errorMessage;
                try { const d = await res.json(); msg = d.message || d.error || msg; } catch { }
                toast(msg, 'error');
                return null;
            }

            const data = await res.json().catch(() => ({}));
            if (successMessage) toast(successMessage, 'success');
            return data;
        } catch (err) {
            close();
            console.error('[SoumerNotify]', err);
            toast(errorMessage, 'error');
            return null;
        }
    }

    window.SoumerNotify = {
        toast,
        success: (m, o) => toast(m, 'success', o),
        error: (m, o) => toast(m, 'error', o),
        warning: (m, o) => toast(m, 'warning', o),
        info: (m, o) => toast(m, 'info', o),
        confirm,
        dangerConfirm,
        loading,
        close,
        request
    };
})(window, document);