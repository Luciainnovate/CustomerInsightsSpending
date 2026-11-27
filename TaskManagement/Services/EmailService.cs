using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using TaskManagement.Services;

public class EmailService : IEmailService
{
    public Task SendPasswordResetEmailAsync(string email, string resetLink)
    {
        // Replace with real email sending logic or an asynchronous call.
        return Task.CompletedTask;
    }
}