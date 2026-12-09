using Core.Enums;
using Models;

namespace SoumerMVCView.Services.Conversation
{
    public interface IChatService
    {
        Task<List<ConversationDto>> GetUserConversationsAsync(string userId);
        Task<ConversationDto> GetOrCreateDirectConversationAsync(string userId1, string userId2);
        Task<List<MessageDto>> GetMessagesAsync(int conversationId, string userId, int skip = 0, int take = 50);
        Task<MessageDto> SaveMessageAsync(int conversationId, string senderId, string content,
            MessageType type = MessageType.Text, string attachmentUrl = null,
            string attachmentName = null, long? attachmentSize = null, int? replyToMessageId = null);
        Task MarkConversationReadAsync(int conversationId, string userId);
        Task<bool> UserIsParticipantAsync(int conversationId, string userId);
        Task<ConversationDto> GetConversationWithParticipantsAsync(int conversationId);
        Task<List<object>> SearchUsersAsync(string query, string excludeUserId);
        Task<List<string>> GetParticipantIdsAsync(int conversationId);
        Task<int> GetTotalUnreadCountAsync(string userId);
    }
}