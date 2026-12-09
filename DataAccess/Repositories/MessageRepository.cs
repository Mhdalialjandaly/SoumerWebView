using AutoMapper;
using DataAccess.Base;
using DataAccess.Entities;
using DataAccess.IRepositories;
using Microsoft.EntityFrameworkCore;
using Models;

namespace DataAccess.Repositories
{
    public class MessageRepository : BaseRepository<MessageDto, Message>, IMessageRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        public MessageRepository(IMapper mapper, ApplicationDbContext context) : base(mapper, context)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<MessageDto>> GetMessagesAsync(int conversationId, int skip = 0, int take = 50)
        {
            return await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Reads)
                .Include(m => m.ReplyToMessage)
                    .ThenInclude(r => r.Sender)
                .Where(m => m.ConversationId == conversationId)
                .OrderByDescending(m => m.SentAt)
                .Skip(skip)
                .Take(take)
                .Select(m => _mapper.Map<MessageDto>(m))
                .ToListAsync();
        }

       
        public async Task MarkAsReadByUserAsync(int messageId, string userId)
        {
            var exists = await _context.MessageReads
                .AnyAsync(r => r.MessageId == messageId && r.UserId == userId);

            if (exists) return;

            _context.MessageReads.Add(new MessageRead
            {
                MessageId = messageId,
                UserId = userId,
                ReadAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }

    }
}