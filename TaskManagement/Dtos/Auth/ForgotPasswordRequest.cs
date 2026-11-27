using System.ComponentModel.DataAnnotations;

namespace TaskManagement.DTOs.Auth
{
    public class ForgotPasswordRequest
    {
        [Required][EmailAddress] public string Email { get; set; } = null!;
    }
}
