using Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SoumerMVCView.Models.Requests;
using SoumerMVCView.Services.Conversation;
using System.Collections.Concurrent;

namespace SoumerMVCView.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly IChatService _chatService;
        private readonly ILogger<ChatHub> _logger;

        // userId -> HashSet<connectionIds>
        private static readonly ConcurrentDictionary<string, HashSet<string>> _userConnections = new();
        // userId -> lastSeen
        private static readonly ConcurrentDictionary<string, DateTime> _lastSeen = new();

        public ChatHub(IChatService chatService, ILogger<ChatHub> logger)
        {
            _chatService = chatService;
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId))
            {
                Context.Abort();
                return;
            }

            _userConnections.AddOrUpdate(
                userId,
                _ => new HashSet<string> { Context.ConnectionId },
                (_, set) => { lock (set) { set.Add(Context.ConnectionId); } return set; });

            await Clients.Others.SendAsync("UserOnline", userId);

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var userId = Context.UserIdentifier;
            if (!string.IsNullOrEmpty(userId))
            {
                if (_userConnections.TryGetValue(userId, out var set))
                {
                    lock (set) { set.Remove(Context.ConnectionId); }
                    if (set.Count == 0)
                    {
                        _userConnections.TryRemove(userId, out _);
                        _lastSeen[userId] = DateTime.UtcNow;
                        await Clients.Others.SendAsync("UserOffline", userId, DateTime.UtcNow);
                    }
                }
            }
            await base.OnDisconnectedAsync(exception);
        }

        public static bool IsUserOnline(string userId)
            => _userConnections.ContainsKey(userId);

        public static DateTime? GetLastSeen(string userId)
            => _lastSeen.TryGetValue(userId, out var dt) ? dt : null;

        public async Task JoinConversation(int conversationId)
        {
            var userId = Context.UserIdentifier;
            if (!await _chatService.UserIsParticipantAsync(conversationId, userId))
                return;

            await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation-{conversationId}");
        }

        public async Task LeaveConversation(int conversationId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conversation-{conversationId}");
        }

        // ✅ الدالة الوحيدة — تستقبل DTO واحد
        public async Task<object> SendMessage(SendMessageRequest req)
        {
            if (req == null) return null;

            var senderId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(senderId)) return null;

            try
            {
                if (!await _chatService.UserIsParticipantAsync(req.ConversationId, senderId))
                    return null;

                if (string.IsNullOrWhiteSpace(req.Content) && string.IsNullOrEmpty(req.AttachmentUrl))
                    return null;

                var messageDto = await _chatService.SaveMessageAsync(
                    req.ConversationId,
                    senderId,
                    req.Content?.Trim() ?? "",
                    (MessageType)req.Type,
                    req.AttachmentUrl,
                    req.AttachmentName,
                    req.AttachmentSize,
                    req.ReplyToMessageId);

                // 1. بثّ للجميع في غرفة المحادثة (المرسل + المستقبل)
                await Clients.Group($"conversation-{req.ConversationId}")
                    .SendAsync("ReceiveMessage", messageDto);

                // 2. إعلام المشاركين الآخرين (لتحديث القائمة الجانبية)
                try
                {
                    var participantIds = await _chatService.GetParticipantIdsAsync(req.ConversationId);
                    var others = participantIds.Where(id => id != senderId).ToList();
                    if (others.Count > 0)
                    {
                        await Clients.Users(others)
                            .SendAsync("ConversationUpdated", req.ConversationId, messageDto);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Notify participants failed for conv {Id}", req.ConversationId);
                }

                return messageDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendMessage failed for conv {Id} from {Sender}", req.ConversationId, senderId);
                throw;
            }
        }

        public async Task Typing(int conversationId, bool isTyping)
        {
            var userId = Context.UserIdentifier;
            if (!await _chatService.UserIsParticipantAsync(conversationId, userId)) return;

            await Clients.OthersInGroup($"conversation-{conversationId}")
                .SendAsync("UserTyping", conversationId, userId, isTyping);
        }

        public async Task MarkAsRead(int conversationId)
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId)) return;
            if (!await _chatService.UserIsParticipantAsync(conversationId, userId)) return;

            await _chatService.MarkConversationReadAsync(conversationId, userId);
            await Clients.Group($"conversation-{conversationId}")
                .SendAsync("MessagesRead", conversationId, userId);
        }
    }
}