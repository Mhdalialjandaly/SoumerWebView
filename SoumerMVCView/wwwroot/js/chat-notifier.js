(function () {
    'use strict';

    // لا تعمل داخل صفحة الدردشة — chat.js يتولى ذلك
    if (document.querySelector('.chat-app')) return;

    const chatBtn = document.querySelector('.somer-chat-btn');
    const badge = chatBtn?.querySelector('.somer-chat-badge');
    if (!chatBtn || !badge) return;

    let currentCount = 0;

    function setBadge(count) {
        currentCount = Math.max(0, count | 0);
        if (currentCount > 0) {
            badge.textContent = currentCount > 99 ? '99+' : currentCount;
            badge.hidden = false;
            // إعادة تفعيل الأنيميشن
            badge.style.animation = 'none';
            void badge.offsetWidth;
            badge.style.animation = '';
        } else {
            badge.hidden = true;
        }
    }

    async function fetchUnreadCount() {
        try {
            const res = await fetch('/Chat/GetUnreadCount', { credentials: 'same-origin' });
            if (!res.ok) return;
            const data = await res.json();
            if (data.success) setBadge(data.count);
        } catch (e) { /* صامت */ }
    }

    // اجلب العدد فوراً
    fetchUnreadCount();

    // احتياطي: كل 45 ثانية
    setInterval(fetchUnreadCount, 45000);

    // اتصال SignalR لاستقبال الإشعارات الفورية
    let connection = null;

    async function initSignalR() {
        if (typeof signalR === 'undefined') return;

        connection = new signalR.HubConnectionBuilder()
            .withUrl('/hubs/chat')
            .withAutomaticReconnect([0, 3000, 8000, 15000])
            .configureLogging(signalR.LogLevel.None)
            .build();

        // أي رسالة جديدة تصل للمستخدم
        connection.on('ConversationUpdated', function () {
            setBadge(currentCount + 1);
        });

        try {
            await connection.start();
            console.log('[Notifier] SignalR connected');
        } catch (e) {
            setTimeout(initSignalR, 5000);
        }
    }

    initSignalR();
})();