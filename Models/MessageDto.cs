using Core.Enums;

namespace Models
{
    public class MessageDto
    {
        public int Id { get; set; }
        public int ConversationId { get; set; }
        public string SenderId { get; set; }
        public string SenderName { get; set; }
        public string SenderAvatar { get; set; }
        public string Content { get; set; }
        public MessageType Type { get; set; }
        public string AttachmentUrl { get; set; }
        public string AttachmentName { get; set; }
        public long? AttachmentSize { get; set; }
        public DateTime SentAt { get; set; }
        public bool IsMine { get; set; }
        public bool IsRead { get; set; }
        public int? ReplyToMessageId { get; set; }
        public string ReplyToContent { get; set; }
        public string ReplyToSenderName { get; set; }
    }
}