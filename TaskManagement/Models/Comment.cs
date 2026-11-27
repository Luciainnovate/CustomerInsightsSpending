namespace TaskManagement.Models
{
    public class Comment
    {
        public int CommentId { get; set; }

        public int TaskItemId { get; set; }

        public int UserId { get; set; }

        public string Content { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}