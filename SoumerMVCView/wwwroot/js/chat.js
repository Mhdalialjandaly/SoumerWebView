/* ============================================
   Chat Full-Screen Layout Adapter
   يحسب ارتفاع الهيدر وشريط التنقل تلقائياً
 /* ============================================
   Chat Full-Screen Layout Adapter
   يحسب ارتفاع الهيدر وشريط التنقل الفعليين
   ============================================ */
(function setupChatFullScreen() {
    const chatApp = document.querySelector('.chat-app');
    if (!chatApp) return;

    document.body.classList.add('chat-page-mode');

    function updateChatHeights() {
        const header = document.querySelector('.somer-app-header');
        const bottomNav = document.querySelector('.somer-bottom-navigation');
        const vh = window.visualViewport?.height || window.innerHeight;

        // --- ارتفاع الهيدر ---
        let headerH = 88;
        if (header) {
            const r = header.getBoundingClientRect();
            if (r.height > 0) headerH = Math.ceil(r.height);
        }

        // --- المسافة من أعلى الشريط العائم إلى أسفل الشاشة (بما فيها هامش فاصل) ---
        let navFootprint = 100; // fallback آمن
        if (bottomNav) {
            const r = bottomNav.getBoundingClientRect();
            // تحقق أن الشريط فعلاً مقعّد في أسفل الشاشة
            if (r.height > 0 && r.top > 0 && r.top < vh) {
                const fromBottom = vh - r.top;
                // نضيف 10px هامشًا مرئيًا بين الحقل والشريط
                navFootprint = Math.ceil(fromBottom) + 10;
            }
        }

        // حدود أمان
        if (navFootprint < 60) navFootprint = 60;
        if (navFootprint > 160) navFootprint = 160;

        document.documentElement.style.setProperty('--chat-header-h', headerH + 'px');
        document.documentElement.style.setProperty('--chat-nav-h', navFootprint + 'px');
    }

    // تطبيق أولي (فوراً وبعد الرسم)
    updateChatHeights();
    requestAnimationFrame(updateChatHeights);
    setTimeout(updateChatHeights, 150);
    setTimeout(updateChatHeights, 400);

    // أحداث تغيير الحجم
    window.addEventListener('resize', updateChatHeights);
    window.addEventListener('orientationchange', () => setTimeout(updateChatHeights, 250));
    window.addEventListener('load', updateChatHeights);

    // معالجة تغيّر viewport (شريط عنوان المتصفح / لوحة المفاتيح)
    if (window.visualViewport) {
        window.visualViewport.addEventListener('resize', updateChatHeights);
        window.visualViewport.addEventListener('scroll', updateChatHeights);
    }

    // مراقبة تغيّر أحجام الهيدر/الشريط (ResizeObserver)
    if (window.ResizeObserver) {
        const ro = new ResizeObserver(updateChatHeights);
        const header = document.querySelector('.somer-app-header');
        const bottomNav = document.querySelector('.somer-bottom-navigation');
        if (header) ro.observe(header);
        if (bottomNav) ro.observe(bottomNav);
    }

    // فحص دوري خفيف لالتقاط أي تغيير مفاجئ
    let lastH = 0;
    setInterval(() => {
        const cur = window.innerHeight;
        if (lastH && Math.abs(cur - lastH) > 20) {
            lastH = cur;
            updateChatHeights();
        } else if (!lastH) {
            lastH = cur;
        }
    }, 500);
})();
(function () {
    'use strict';

    const root = document.querySelector('.chat-app');
    if (!root) return;

    const currentUserId = root.dataset.currentUser;
    const conversationId = document.getElementById('chatMessages')?.dataset.conversationId;

    /* ============================
       Toast
       ============================ */
    function showToast(msg, isError = false) {
        const t = document.getElementById('chatToast');
        if (!t) return;
        t.textContent = msg;
        t.style.background = isError ? '#dc2626' : '#10b981';
        t.hidden = false;
        clearTimeout(t._timeout);
        t._timeout = setTimeout(() => { t.hidden = true; }, 3000);
    }

    /* ============================
       SignalR Connection
       ============================ */
    let connection = null;
    let typingTimeout = null;
    let isCurrentlyTyping = false;

    async function initSignalR() {
        connection = new signalR.HubConnectionBuilder()
            .withUrl('/hubs/chat')
            .withAutomaticReconnect([0, 2000, 5000, 10000])
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        connection.on('ReceiveMessage', onReceiveMessage);
        connection.on('UserTyping', onUserTyping);
        connection.on('MessagesRead', onMessagesRead);
        connection.on('UserOnline', onUserOnline);
        connection.on('UserOffline', onUserOffline);
        connection.on('ConversationUpdated', onConversationUpdated);

        try {
            await connection.start();
            console.log('SignalR connected');
            if (conversationId) {
                await connection.invoke('JoinConversation', parseInt(conversationId));
            }
        } catch (err) {
            console.error('SignalR failed:', err);
            setTimeout(initSignalR, 5000);
        }

        connection.onreconnected(async () => {
            if (conversationId) {
                await connection.invoke('JoinConversation', parseInt(conversationId));
            }
        });
    }

    /* ============================
       Receiving Messages
       ============================ */
    function onReceiveMessage(msg) {
        if (!conversationId || msg.conversationId !== parseInt(conversationId)) {
            updateSidebarPreview(msg);
            return;
        }
        appendMessage(msg);
        scrollToBottom();

        if (msg.senderId !== currentUserId) {
            connection.invoke('MarkAsRead', parseInt(conversationId))
                .then(() => refreshHeaderBadge())
                .catch(() => { });
        }
    }

    function updateSidebarPreview(msg) {
        const item = document.querySelector(`.conversation-item[data-conversation-id="${msg.conversationId}"]`);
        if (!item) return;
        const preview = item.querySelector('.conv-preview');
        const time = item.querySelector('.conv-time');
        if (preview) preview.textContent = msg.content || msg.attachmentName || 'مرفق';
        if (time) time.textContent = new Date(msg.sentAt).toLocaleTimeString('ar-EG', { hour: '2-digit', minute: '2-digit' });
    }

    function appendMessage(msg) {
        const container = document.getElementById('chatMessages');
        if (!container) return;
        const isMine = msg.senderId === currentUserId;

        const div = document.createElement('div');
        div.className = `message ${isMine ? 'mine' : 'theirs'}`;
        div.dataset.messageId = msg.id;

        let innerHtml = '';
        if (!isMine) {
            let avatarContent = '';
            if (msg.senderAvatar) {
                const initial = (msg.senderName || '').substring(0, 1);
                avatarContent = `<img src="${escapeHtml(msg.senderAvatar)}" alt=""
                onerror="this.style.display='none';this.nextElementSibling.style.display='grid';">
                <span style="display:none" class="msg-avatar-initial">${escapeHtml(initial)}</span>`;
            } else if (msg.senderName) {
                avatarContent = `<span class="msg-avatar-initial">${escapeHtml(msg.senderName.substring(0, 1))}</span>`;
            } else {
                avatarContent = `<i class="fa-solid fa-user msg-avatar-icon"></i>`;
            }
            innerHtml += `<div class="msg-avatar">${avatarContent}</div>`;
        }

        let bubble = '<div class="msg-bubble">';
        if (msg.replyToMessageId) {
            bubble += `<div class="msg-reply"><strong>${escapeHtml(msg.replyToMessageName || msg.replyToSenderName || '')}</strong><small>${escapeHtml(msg.replyToContent || '')}</small></div>`;
        }

        if (msg.type === 1 && msg.attachmentUrl) {
            bubble += `<a href="${escapeHtml(msg.attachmentUrl)}" target="_blank" class="msg-image"><img src="${escapeHtml(msg.attachmentUrl)}" loading="lazy"></a>`;
        } else if (msg.type === 2 && msg.attachmentUrl) {
            bubble += `<a href="${escapeHtml(msg.attachmentUrl)}" target="_blank" class="msg-file"><i class="fa-solid fa-file"></i><span>${escapeHtml(msg.attachmentName || 'ملف')}</span></a>`;
        } else {
            bubble += `<p>${escapeHtml(msg.content || '')}</p>`;
        }

        const timeStr = new Date(msg.sentAt).toLocaleTimeString('ar-EG', { hour: '2-digit', minute: '2-digit' });
        bubble += `<div class="msg-meta"><span class="msg-time">${timeStr}</span>`;
        if (isMine) {
            bubble += `<span class="msg-check"><i class="fa-solid fa-check"></i></span>`;
        }
        bubble += '</div></div>';

        div.innerHTML = innerHtml + bubble;
        container.appendChild(div);
    }

    function onMessagesRead(convId, userId) {
        if (!conversationId || convId !== parseInt(conversationId)) return;
        if (userId === currentUserId) return;

        document.querySelectorAll('.message.mine .msg-check').forEach(chk => {
            chk.classList.add('read');
            chk.querySelector('i').className = 'fa-solid fa-check-double';
        });
    }

    function onUserTyping(convId, userId, isTyping) {
        if (!conversationId || convId !== parseInt(conversationId)) return;
        if (userId === currentUserId) return;

        const indicator = document.getElementById('typingIndicator');
        if (indicator) indicator.hidden = !isTyping;
    }

    function onUserOnline(userId) {
        document.querySelectorAll(`.conv-status-dot[data-user-id="${userId}"]`)
            .forEach(dot => dot.classList.add('online'));

        const status = document.querySelector(`.chat-online-status[data-user-id="${userId}"]`);
        if (status) {
            status.classList.add('online');
            const txt = status.querySelector('.status-text');
            if (txt) txt.textContent = 'متصل الآن';
        }
    }

    function onUserOffline(userId, lastSeen) {
        document.querySelectorAll(`.conv-status-dot[data-user-id="${userId}"]`)
            .forEach(dot => dot.classList.remove('online'));

        const status = document.querySelector(`.chat-online-status[data-user-id="${userId}"]`);
        if (status) {
            status.classList.remove('online');
            const txt = status.querySelector('.status-text');
            if (txt) {
                const t = lastSeen ? new Date(lastSeen) : null;
                txt.textContent = t
                    ? `آخر ظهور ${t.toLocaleTimeString('ar-EG', { hour: '2-digit', minute: '2-digit' })}`
                    : 'غير متصل';
            }
        }
    }

    function onUserOffline(userId, lastSeen) {
        document.querySelectorAll(`.conv-status-dot[data-user-id="${userId}"]`).forEach(dot => dot.classList.remove('online'));
        const status = document.querySelector(`.chat-online-status[data-user-id="${userId}"]`);
        if (status) {
            status.classList.remove('online');
            const txt = status.querySelector('span');
            if (txt) {
                const t = lastSeen ? new Date(lastSeen) : null;
                txt.textContent = t ? `آخر ظهور ${t.toLocaleTimeString('ar-EG', { hour: '2-digit', minute: '2-digit' })}` : 'غير متصل';
            }
        }
    }

    function onConversationUpdated(convId, msg) {
        if (!conversationId || convId !== parseInt(conversationId)) {
            updateSidebarPreview(msg);
            refreshHeaderBadge();
        }
    }

    /* ============================
       Sending Messages
       ============================ */
    const input = document.getElementById('messageInput');
    const sendBtn = document.getElementById('sendBtn');
    const attachBtn = document.getElementById('attachBtn');
    const fileInput = document.getElementById('fileInput');

    async function sendMessage() {
        if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
            showToast('الاتصال بالخادم غير جاهز', true);
            return;
        }
        if (!conversationId) {
            showToast('لم يتم اختيار محادثة', true);
            return;
        }
        if (!input) return;

        const content = input.value.trim();
        if (!content) return;

        const originalValue = input.value;
        input.value = '';
        input.style.height = 'auto';

        try {
            await connection.invoke('SendMessage', {
                conversationId: parseInt(conversationId),
                content: content,
                type: 0
            });
            await connection.invoke('Typing', parseInt(conversationId), false).catch(() => { });
            isCurrentlyTyping = false;
        } catch (err) {
            console.error('Send failed:', err);
            showToast('فشل إرسال الرسالة: ' + (err?.message || 'خطأ'), true);
            input.value = originalValue;
            input.style.height = Math.min(input.scrollHeight, 120) + 'px';
        }
    }

    if (input) {
        input.addEventListener('keydown', e => {
            if (e.key === 'Enter' && !e.shiftKey) {
                e.preventDefault();
                sendMessage();
            }
        });

        input.addEventListener('input', async () => {
            input.style.height = 'auto';
            input.style.height = Math.min(input.scrollHeight, 120) + 'px';

            if (!connection || connection.state !== signalR.HubConnectionState.Connected) return;
            if (!conversationId) return;

            if (!isCurrentlyTyping && input.value.trim()) {
                isCurrentlyTyping = true;
                await connection.invoke('Typing', parseInt(conversationId), true).catch(() => { });
            }

            clearTimeout(typingTimeout);
            typingTimeout = setTimeout(async () => {
                if (isCurrentlyTyping) {
                    isCurrentlyTyping = false;
                    await connection.invoke('Typing', parseInt(conversationId), false).catch(() => { });
                }
            }, 2000);
        });
    }

    sendBtn?.addEventListener('click', sendMessage);

    /* ============================
       Attachments
       ============================ */
    attachBtn?.addEventListener('click', () => fileInput?.click());

    fileInput?.addEventListener('change', async () => {
        const file = fileInput.files[0];
        if (!file) return;
        if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
            showToast('الاتصال بالخادم غير جاهز', true);
            return;
        }

        const fd = new FormData();
        fd.append('file', file);

        try {
            const res = await fetch('/Chat/UploadAttachment', { method: 'POST', body: fd });
            const data = await res.json();
            if (!data.success) {
                showToast(typeof data === 'string' ? data : 'فشل رفع الملف', true);
                return;
            }

            const isImage = /\.(jpg|jpeg|png|gif|webp)$/i.test(data.name);
            const type = isImage ? 1 : 2;

            await connection.invoke('SendMessage', {
                conversationId: parseInt(conversationId),
                content: data.name,
                type: type,
                attachmentUrl: data.url,
                attachmentName: data.name,
                attachmentSize: data.size
            });
        } catch (err) {
            console.error('Upload failed:', err);
            showToast('فشل رفع الملف', true);
        }
        fileInput.value = '';
    });

    /* ============================
       Scroll helpers
       ============================ */
    function scrollToBottom(smooth = true) {
        const container = document.getElementById('chatMessages');
        if (container) {
            container.scrollTo({ top: container.scrollHeight, behavior: smooth ? 'smooth' : 'auto' });
        }
    }

    function escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    /* ============================
       Conversation Search
       ============================ */
    const convSearch = document.getElementById('conversationSearch');
    convSearch?.addEventListener('input', function () {
        const term = this.value.toLowerCase().trim();
        document.querySelectorAll('.conversation-item').forEach(item => {
            const name = item.querySelector('.conv-name')?.textContent.toLowerCase() || '';
            item.style.display = (!term || name.includes(term)) ? '' : 'none';
        });
    });

    /* ============================
       New Chat / User Search
       ============================ */
    const newChatBtn = document.getElementById('newChatBtn');
    const newChatBtnMain = document.getElementById('newChatBtnMain');
    const userSearchPanel = document.getElementById('userSearchPanel');
    const closeUserSearch = document.getElementById('closeUserSearch');
    const userSearchInput = document.getElementById('userSearchInput');
    const userSearchResults = document.getElementById('userSearchResults');
    let searchTimer;

    function openUserSearch() {
        if (userSearchPanel) userSearchPanel.hidden = false;
        userSearchInput?.focus();
    }
    function closeUserSearchPanel() {
        if (userSearchPanel) userSearchPanel.hidden = true;
        if (userSearchResults) userSearchResults.innerHTML = '';
        if (userSearchInput) userSearchInput.value = '';
    }

    newChatBtn?.addEventListener('click', openUserSearch);
    newChatBtnMain?.addEventListener('click', openUserSearch);
    closeUserSearch?.addEventListener('click', closeUserSearchPanel);

    userSearchInput?.addEventListener('input', function () {
        clearTimeout(searchTimer);
        const q = this.value.trim();
        if (q.length < 2) { if (userSearchResults) userSearchResults.innerHTML = ''; return; }

        searchTimer = setTimeout(async () => {
            try {
                const res = await fetch(`/Chat/SearchUsers?query=${encodeURIComponent(q)}`);
                const data = await res.json();
                renderUserResults(data.users || []);
            } catch { showToast('فشل البحث', true); }
        }, 350);
    });

    function renderUserResults(users) {
        if (!userSearchResults) return;
        if (!users.length) {
            userSearchResults.innerHTML = '<div style="padding:16px;text-align:center;color:var(--somer-text-muted);font-size:.8rem;">لا توجد نتائج</div>';
            return;
        }
        userSearchResults.innerHTML = users.map(u => `
            <div class="user-result" data-user-id="${escapeHtml(u.id)}">
                <div class="user-result-avatar">
                    ${u.avatarUrl
                ? `<img src="${escapeHtml(u.avatarUrl)}" alt="" onerror="this.style.display='none';this.nextElementSibling.style.display='grid';"><span style="display:none">${escapeHtml(u.initial || '?')}</span>`
                : escapeHtml(u.initial || '?')}
                </div>
                <div class="user-result-info">
                    <strong>${escapeHtml(u.fullName || u.userName)}</strong>
                    <small>${escapeHtml(u.email || '')}</small>
                </div>
            </div>
        `).join('');

        userSearchResults.querySelectorAll('.user-result').forEach(el => {
            el.addEventListener('click', () => startConversation(el.dataset.userId));
        });
    }
    async function refreshHeaderBadge() {
        const badge = document.querySelector('.somer-chat-badge');
        if (!badge) return;
        try {
            const res = await fetch('/Chat/GetUnreadCount', { credentials: 'same-origin' });
            const data = await res.json();
            if (data.success) {
                if (data.count > 0) {
                    badge.textContent = data.count > 99 ? '99+' : data.count;
                    badge.hidden = false;
                } else {
                    badge.hidden = true;
                }
            }
        } catch { /* صامت */ }
    }
    async function startConversation(userId) {
        try {
            const res = await fetch('/Chat/StartConversation', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ userId })
            });
            const data = await res.json();
            if (data.success) {
                window.location.href = `/Chat/Index?conversationId=${data.conversationId}`;
            } else {
                showToast('فشل بدء المحادثة', true);
            }
        } catch { showToast('خطأ في الاتصال', true); }
    }

    /* ============================
       Mobile back
       ============================ */
    document.getElementById('chatBackBtn')?.addEventListener('click', () => {
        root.classList.remove('chat-open');
    });

    if (conversationId && window.innerWidth < 900) {
        root.classList.add('chat-open');
    }

    /* ============================
       Load more
       ============================ */
    const loadMoreBtn = document.getElementById('loadMoreBtn');

    if (loadMoreBtn) {
        loadMoreBtn.addEventListener('click', async () => {
            const firstMsg = document.querySelector('.chat-messages .message');
            if (!firstMsg) return;

            const skip = document.querySelectorAll('.chat-messages .message').length;
            try {
                const res = await fetch(`/Chat/GetMessages?conversationId=${conversationId}&skip=${skip}&take=30`);
                const data = await res.json();
                if (data.success && data.messages.length) {
                    const container = document.getElementById('chatMessages');
                    const fragment = document.createDocumentFragment();
                    data.messages.reverse().forEach(msg => {
                        const tmp = document.createElement('div');
                        tmp.innerHTML = buildMessageHtml(msg);
                        fragment.appendChild(tmp.firstChild);
                    });
                    container.insertBefore(fragment, firstMsg);
                } else {
                    loadMoreBtn.parentElement.hidden = true;
                }
            } catch { showToast('فشل تحميل الرسائل', true); }
        });
    }

    function buildMessageHtml(msg) {
        const isMine = msg.senderId === currentUserId;
        let html = '';
        if (!isMine) {
            const initial = (msg.senderName || '؟').substring(0, 1);
            html += `<div class="msg-avatar">`;
            html += msg.senderAvatar
                ? `<img src="${escapeHtml(msg.senderAvatar)}" alt="" onerror="this.style.display='none';this.nextElementSibling.style.display='grid';"><span style="display:none">${escapeHtml(initial)}</span>`
                : `<span>${escapeHtml(initial)}</span>`;
            html += `</div>`;
        }
        let bubble = '<div class="msg-bubble">';
        if (msg.type === 1 && msg.attachmentUrl) {
            bubble += `<a href="${escapeHtml(msg.attachmentUrl)}" target="_blank" class="msg-image"><img src="${escapeHtml(msg.attachmentUrl)}"></a>`;
        } else if (msg.type === 2 && msg.attachmentUrl) {
            bubble += `<a href="${escapeHtml(msg.attachmentUrl)}" target="_blank" class="msg-file"><i class="fa-solid fa-file"></i><span>${escapeHtml(msg.attachmentName || '')}</span></a>`;
        } else {
            bubble += `<p>${escapeHtml(msg.content || '')}</p>`;
        }
        const time = new Date(msg.sentAt).toLocaleTimeString('ar-EG', { hour: '2-digit', minute: '2-digit' });
        bubble += `<div class="msg-meta"><span class="msg-time">${time}</span></div></div>`;
        return `<div class="message ${isMine ? 'mine' : 'theirs'}" data-message-id="${msg.id}">${html}${bubble}</div>`;
    }

    /* ============================
       Init
       ============================ */
    initSignalR().then(async () => {
        scrollToBottom(false);

        const otherUserId = document.querySelector('.chat-online-status')?.dataset.userId;
        if (otherUserId) {
            try {
                const res = await fetch(`/Chat/CheckOnline?userId=${otherUserId}`);
                const data = await res.json();
                if (data.isOnline) onUserOnline(otherUserId);
            } catch { }
        }

        if (conversationId) {
            await connection.invoke('MarkAsRead', parseInt(conversationId)).catch(() => { });
            refreshHeaderBadge();
        }
    });
})();

/* Mobile back button */
const chatBackBtn = document.getElementById('chatBackBtn');
chatBackBtn?.addEventListener('click', () => {
    root.classList.remove('chat-open');
    // إخفاء المؤشر عند الرجوع
    const typing = document.getElementById('typingIndicator');
    if (typing) typing.hidden = true;
});

// عند فتح صفحة بها محادثة نشطة على الجوال — افتح لوحة المحادثة
if (conversationId && window.innerWidth <= 900) {
    root.classList.add('chat-open');
}

// عند تغيير حجم الشاشة — صمّم من جديد
window.addEventListener('resize', () => {
    if (window.innerWidth > 900) {
        root.classList.remove('chat-open');
    }
});