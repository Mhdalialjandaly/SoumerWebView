using AutoMapper;
using DataAccess.Base;
using DataAccess.Entities;
using DataAccess.IRepositories;
using Microsoft.EntityFrameworkCore;
using Models;

namespace DataAccess.Repositories
{
    public class ConversationRepository :BaseRepository<ConversationDto, Conversation>, IConversationRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        public ConversationRepository(IMapper mapper, ApplicationDbContext context) : base(mapper, context)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<ConversationDto>> GetUserConversationsAsync(string userId)
        {
            var conversations = await _context.ConversationParticipants
                .Where(p => p.UserId == userId && p.IsArchived == false)
                .Include(p => p.Conversation)
                    .ThenInclude(c => c.Participants)
                        .ThenInclude(cp => cp.User)
                .Include(p => p.Conversation)
                    .ThenInclude(c => c.Messages.OrderByDescending(m => m.SentAt).Take(1))
                .OrderByDescending(p => p.Conversation.LastMessageAt ?? p.Conversation.CreatedAt)
                .ToListAsync();

            var result = new List<ConversationDto>();
            foreach (var participant in conversations)
            {
                var conv = participant.Conversation;
                if (conv == null) continue;

                var otherParticipant = conv.IsGroup
                    ? null
                    : conv.Participants.FirstOrDefault(x => x.UserId != userId)?.User;

                var lastMessage = conv.Messages.OrderByDescending(m => m.SentAt).FirstOrDefault();

                var unreadCount = await _context.Messages
                    .Where(m => m.ConversationId == conv.Id
                                && m.SenderId != userId
                                && (participant.LastReadAt == null || m.SentAt > participant.LastReadAt)
                                && !m.IsDeleted)
                    .CountAsync();

                result.Add(new ConversationDto
                {
                    Id = conv.Id,
                    Title = conv.IsGroup ? conv.Title : otherParticipant?.FullName,
                    IsGroup = conv.IsGroup,
                    OtherUserId = otherParticipant?.Id,
                    OtherUserName = otherParticipant?.FullName ?? "محادثة جماعية",
                    OtherUserAvatar = otherParticipant?.AvatarUrl,
                    OtherUserInitial = (otherParticipant?.FullName ?? "?").Substring(0, 1),
                    LastMessage = lastMessage?.Content ?? "لا رسائل بعد",
                    LastMessageAt = lastMessage?.SentAt ?? conv.LastMessageAt,
                    LastMessageIsMine = lastMessage?.SenderId == userId,
                    UnreadCount = unreadCount
                });
            }

            return result;
        }

        public async Task<ConversationDto> GetOrCreateDirectAsync(string userId1, string userId2)
        {
            // ابحث عن محادثة موجودة بين المستخدمين
            var existing = await _context.Conversations
                .Where(c => !c.IsGroup && !c.DeletedAt.HasValue)
                .Where(c => c.Participants.Count == 2
                    && c.Participants.Any(p => p.UserId == userId1)
                    && c.Participants.Any(p => p.UserId == userId2))
                .Include(c => c.Participants)
                .FirstOrDefaultAsync();

            if (existing != null) return _mapper.Map<ConversationDto>(existing);

            // أنشئ محادثة جديدة
            var conversation = new Conversation
            {
                IsGroup = false,
                CreatedByUserId = userId1,
                CreatedAt = DateTime.UtcNow,
                LastMessageAt = DateTime.UtcNow
            };
            _context.Conversations.Add(conversation);
            await _context.SaveChangesAsync();

            _context.ConversationParticipants.AddRange(
                new ConversationParticipant
                {
                    ConversationId = conversation.Id,
                    UserId = userId1,
                    JoinedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                },
                new ConversationParticipant
                {
                    ConversationId = conversation.Id,
                    UserId = userId2,
                    JoinedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });

            await _context.SaveChangesAsync();
            return _mapper.Map<ConversationDto>(conversation);
        }

        public async Task<bool> UserIsParticipantAsync(int conversationId, string userId)
        {
            return await _context.ConversationParticipants
                .AnyAsync(p => p.ConversationId == conversationId && p.UserId == userId);
        }

        public async Task<ConversationDto> GetWithParticipantsAsync(int conversationId)
        {
            var conv = await _context.Conversations
                .Include(c => c.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (conv == null) return null;
            return _mapper.Map<ConversationDto>(conv);
        }
        public async Task<int> GetUnreadCountAsync(int conversationId, string userId)
        {
            var participant = await _context.ConversationParticipants
                .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId);

            if (participant == null) return 0;

            return await _context.Messages
                .Where(m => m.ConversationId == conversationId
                            && m.SenderId != userId
                            && (participant.LastReadAt == null || m.SentAt > participant.LastReadAt)
                            && !m.IsDeleted)
                .CountAsync();
        }

        public async Task MarkAsReadAsync(int conversationId, string userId)
        {
            var participant = await _context.ConversationParticipants
                .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId);

            if (participant == null) return;
            participant.LastReadAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<ConversationParticipant> AddParticipantAsync(ConversationParticipant participant)
        {
            _context.ConversationParticipants.Add(participant);
            await _context.SaveChangesAsync();
            return participant;
        }

    }
}