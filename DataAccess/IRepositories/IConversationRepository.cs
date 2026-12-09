using Core.Interface;
using DataAccess.Base;
using DataAccess.Entities;
using Models;

namespace DataAccess.IRepositories
{
    public interface IConversationRepository : IBaseRepository<ConversationDto, Conversation>, IInjectable
    {
        Task<List<ConversationDto>> GetUserConversationsAsync(string userId);
        Task<ConversationDto> GetOrCreateDirectAsync(string userId1, string userId2);
        Task<bool> UserIsParticipantAsync(int conversationId, string userId);
        Task<ConversationDto> GetWithParticipantsAsync(int conversationId);
        Task<int> GetUnreadCountAsync(int conversationId, string userId);
        Task MarkAsReadAsync(int conversationId, string userId);
        Task<ConversationParticipant> AddParticipantAsync(ConversationParticipant participant);
    }
}