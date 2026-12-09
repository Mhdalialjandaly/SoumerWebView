using Core.Interface;
using DataAccess.Base;
using DataAccess.Entities;
using Models;

namespace DataAccess.IRepositories
{
    public interface IMessageRepository : IBaseRepository<MessageDto, Message>, IInjectable
    {
        Task<List<MessageDto>> GetMessagesAsync(int conversationId, int skip = 0, int take = 50);
        Task MarkAsReadByUserAsync(int messageId, string userId);
    }
}
