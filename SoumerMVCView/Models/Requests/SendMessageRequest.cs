namespace SoumerMVCView.Models.Requests
{
    public class SendMessageRequest
    {
        public int ConversationId { get; set; }
        public string Content { get; set; }
        public int Type { get; set; } = 0;
        public string AttachmentUrl { get; set; }
        public string AttachmentName { get; set; }
        public long? AttachmentSize { get; set; }
        public int? ReplyToMessageId { get; set; }
    }
}