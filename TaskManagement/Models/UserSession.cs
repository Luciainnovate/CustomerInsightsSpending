namespace TaskManagement.Models
{
    public class UserSession
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public string Jti { get; set; } = null!; // JWT ID
        public string RefreshTokenHash { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
    }
}
