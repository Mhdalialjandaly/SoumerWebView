namespace Models
{
    public class ConversationDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public bool IsGroup { get; set; }

        // للعرض في القائمة
        public string OtherUserId { get; set; }
        public string OtherUserName { get; set; }
        public string OtherUserAvatar { get; set; }
        public string OtherUserInitial { get; set; }

        public string LastMessage { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public bool LastMessageIsMine { get; set; }
        public int UnreadCount { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastSeenAt { get; set; }

        public  List<ConversationParticipantDto> Participants { get; set; }
        public List<MessageDto> Messages { get; set; }
    }
}