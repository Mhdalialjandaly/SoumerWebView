using Core.Enums;
using DataAccess;
using DataAccess.IRepositories;
using Microsoft.EntityFrameworkCore;
using Models;

namespace SoumerMVCView.Services.Conversation
{
    public class ChatService : IChatService
    {
        private readonly IConversationRepository _conversationRepo;
        private readonly IMessageRepository _messageRepo;
        private readonly ApplicationDbContext _context;

        public ChatService(
            IConversationRepository conversationRepo,
            IMessageRepository messageRepo,
            ApplicationDbContext context)
        {
            _conversationRepo = conversationRepo;
            _messageRepo = messageRepo;
            _context = context;
        }

        public Task<List<ConversationDto>> GetUserConversationsAsync(string userId)
            => _conversationRepo.GetUserConversationsAsync(userId);

        public async Task<ConversationDto> GetOrCreateDirectConversationAsync(string userId1, string userId2)
        {
            var conv = await _conversationRepo.GetOrCreateDirectAsync(userId1, userId2);
            var other = await _context.Users.FindAsync(userId2);

            return new ConversationDto
            {
                Id = conv.Id,
                Title = other?.FullName,
                IsGroup = false,
                OtherUserId = other?.Id,
                OtherUserName = other?.FullName,
                OtherUserAvatar = other?.AvatarUrl,
                OtherUserInitial = (other?.FullName ?? "?").Substring(0, 1)
            };
        }

        public async Task<List<MessageDto>> GetMessagesAsync(int conversationId, string userId, int skip = 0, int take = 50)
        {
            var messages = await _messageRepo.GetMessagesAsync(conversationId, skip, take);

            return messages
                .OrderBy(m => m.SentAt)
                .Select(m => new MessageDto
                {
                    Id = m.Id,
                    ConversationId = m.ConversationId,
                    SenderId = m.SenderId,
                    SenderName = m.SenderName,
                    SenderAvatar = m.SenderAvatar,
                    Content = m.Content,
                    Type = m.Type,
                    AttachmentUrl = m.AttachmentUrl,
                    AttachmentName = m.AttachmentName,
                    AttachmentSize = m.AttachmentSize,
                    SentAt = m.SentAt,
                    IsMine = m.SenderId == userId,
                    IsRead = m.IsRead,
                    ReplyToMessageId = m.ReplyToMessageId,
                    ReplyToContent = m.ReplyToContent,
                    ReplyToSenderName = m.ReplyToSenderName
                })
                .ToList();
        }

        // ✅ الحل: نستخدم Entity مباشرة — لا AutoMapper ولا BaseRepository
        public async Task<MessageDto> SaveMessageAsync(
            int conversationId, string senderId, string content,
            MessageType type = MessageType.Text, string attachmentUrl = null,
            string attachmentName = null, long? attachmentSize = null, int? replyToMessageId = null)
        {
            var entity = new DataAccess.Entities.Message
            {
                ConversationId = conversationId,
                SenderId = senderId,
                Content = content ?? "",
                Type = (MessageType)(int)type,
                AttachmentUrl = attachmentUrl,
                AttachmentName = attachmentName,
                AttachmentSize = attachmentSize,
                ReplyToMessageId = replyToMessageId,
                SentAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            _context.Messages.Add(entity);
            await _context.SaveChangesAsync();

            // حدّث LastMessageAt
            var conv = await _context.Conversations.FindAsync(conversationId);
            if (conv != null)
            {
                conv.LastMessageAt = entity.SentAt;
                await _context.SaveChangesAsync();
            }

            // جلب اسم وأفاتار المرسل
            var sender = await _context.Users.FindAsync(senderId);

            return new MessageDto
            {
                Id = entity.Id,
                ConversationId = entity.ConversationId,
                SenderId = entity.SenderId,
                SenderName = sender?.FullName ?? "مستخدم",
                SenderAvatar = sender?.AvatarUrl,
                Content = entity.Content,
                Type = (Core.Enums.MessageType)(int)entity.Type,
                AttachmentUrl = entity.AttachmentUrl,
                AttachmentName = entity.AttachmentName,
                AttachmentSize = entity.AttachmentSize,
                SentAt = entity.SentAt,
                IsMine = false,
                IsRead = false,
                ReplyToMessageId = entity.ReplyToMessageId
            };
        }

        public Task MarkConversationReadAsync(int conversationId, string userId)
            => _conversationRepo.MarkAsReadAsync(conversationId, userId);

        public Task<bool> UserIsParticipantAsync(int conversationId, string userId)
            => _conversationRepo.UserIsParticipantAsync(conversationId, userId);

        public Task<ConversationDto> GetConversationWithParticipantsAsync(int conversationId)
            => _conversationRepo.GetWithParticipantsAsync(conversationId);

        public async Task<List<object>> SearchUsersAsync(string query, string excludeUserId)
        {
            var users = await _context.Users
                .Where(u => u.Id != excludeUserId
                    && (u.FullName.Contains(query) || u.Email.Contains(query) || u.UserName.Contains(query)))
                .Take(15)
                .Select(u => new
                {
                    id = u.Id,
                    userName = u.UserName,
                    fullName = u.FullName,
                    email = u.Email,
                    avatarUrl = u.AvatarUrl,
                    initial = u.FullName.Substring(0, 1)
                })
                .ToListAsync();

            return users.Cast<object>().ToList();
        }
        public async Task<int> GetTotalUnreadCountAsync(string userId)
        {
            return await _context.Messages
                .Where(m => !m.IsDeleted
                    && m.SenderId != userId
                    && m.Conversation.Participants.Any(p => p.UserId == userId
                        && !p.IsArchived
                        && (p.LastReadAt == null || m.SentAt > p.LastReadAt)))
                .CountAsync();
        }
        public Task<List<string>> GetParticipantIdsAsync(int conversationId)
            => _context.ConversationParticipants
                .Where(p => p.ConversationId == conversationId)
                .Select(p => p.UserId)
                .ToListAsync();
    }
}