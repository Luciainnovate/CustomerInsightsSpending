namespace TaskManagement.Models
{
    public class Project
    {
        public int ProjectId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public int OwnerId { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string Status { get; set; } = "New";

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    }
}