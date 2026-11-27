using System.Security.Cryptography;
using System.Text;

namespace TaskManagement.Services
{
    public interface ITokenService
    {
        string GenerateResetToken();
        string HashToken(string token);
    }
   
}
