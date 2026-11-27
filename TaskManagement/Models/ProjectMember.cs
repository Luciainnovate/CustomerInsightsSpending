namespace TaskManagement.Models
{
    public class ProjectMember
    {
        public int ProjectMemberId { get; set; }

        public int ProjectId { get; set; }

        public int UserId { get; set; }
    }
}