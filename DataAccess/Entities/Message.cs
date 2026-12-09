using Core;
using Core.Enums;

namespace DataAccess.Entities
{
    public class Message : IEntity
    {
        public Message()
        {
            Reads = new HashSet<MessageRead>();
        }

        public int Id { get; set; }
        public int ConversationId { get; set; }
        public string SenderId { get; set; }
        public string Content { get; set; }
        public MessageType Type { get; set; }
        public string AttachmentUrl { get; set; }
        public string AttachmentName { get; set; }
        public long? AttachmentSize { get; set; }
        public DateTime SentAt { get; set; }
        public bool IsDeleted { get; set; }
        public int? ReplyToMessageId { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public string ModifiedBy { get; set; }
        public string DeletedBy { get; set; }

        public virtual Conversation Conversation { get; set; }
        public virtual User Sender { get; set; }
        public virtual Message ReplyToMessage { get; set; }
        public virtual ICollection<MessageRead> Reads { get; set; }
    }
}