using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Models
{
    public class PasswordResetToken
    {
        [Key] // <-- ON PROPERTY, NOT CLASS
        public int TokenId { get; set; }

        public int UserId { get; set; }
        public string TokenHash { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
    }
}