namespace DataAccess.Entities
{
    public class MessageRead
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public string UserId { get; set; }
        public DateTime ReadAt { get; set; }

        public virtual Message Message { get; set; }
        public virtual User User { get; set; }
    }
}