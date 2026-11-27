using System.Security.Cryptography;
using System.Text;

namespace TaskManagement.Services
{
    public class TokenService : ITokenService
    {
        public string GenerateResetToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        public string HashToken(string token) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
