using TaskManagement.DTOs.Users;

namespace TaskManagement.DTOs.Auth
{
    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime Expiration { get; set; }
        public string Jti { get; set; } = null!; // add
        public string? RefreshToken { get; set; } // add for session
        public int SessionId { get; set; } // add
        public UserResponse User { get; set; } = new();
    }
}