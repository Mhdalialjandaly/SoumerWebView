namespace Models
{
    public class ChatViewModel
    {
        public List<ConversationDto> Conversations { get; set; } = new();
        public ConversationDto ActiveConversation { get; set; }
        public List<MessageDto> Messages { get; set; } = new();
        public string CurrentUserId { get; set; }
        public string CurrentUserName { get; set; }
    }
}