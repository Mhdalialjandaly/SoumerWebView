using Core;

namespace DataAccess.Entities
{
    public class Conversation : IEntity
    {
        public Conversation()
        {
            Participants = new HashSet<ConversationParticipant>();
            Messages = new HashSet<Message>();
        }

        public int Id { get; set; }
        public string Title { get; set; }        // اختياري للمجموعات
        public bool IsGroup { get; set; }
        public string CreatedByUserId { get; set; }
        public DateTime? LastMessageAt { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        public DateTime? ModifiedAt { get; set; }
        public string ModifiedBy { get; set; }
        public string DeletedBy { get; set; }

        public virtual ICollection<ConversationParticipant> Participants { get; set; }
        public virtual ICollection<Message> Messages { get; set; }
    }
}