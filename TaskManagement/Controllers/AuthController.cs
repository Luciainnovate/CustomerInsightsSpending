using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Data;
using TaskManagement.DTOs.Auth;
using TaskManagement.DTOs.Users;
using TaskManagement.Models;
using TaskManagement.Services;
using System.Security.Claims;

namespace TaskManagement.Controllers
{
    // DTOs for this controller if you don't have them yet
    public class UpdateUserRequest
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;
    }

    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = null!;
        public string NewPassword { get; set; } = null!;
        public string ConfirmNewPassword { get; set; } = null!;
    }

    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher _hasher;
        private readonly JwtService _jwt;
        private readonly IEmailService _email;
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _config;

        public AuthController(ApplicationDbContext context, IPasswordHasher hasher,
            JwtService jwt, IEmailService email, ITokenService tokenService, IConfiguration config)
        {
            _context = context;
            _hasher = hasher;
            _jwt = jwt;
            _email = email;
            _tokenService = tokenService;
            _config = config;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (await _context.Users.AnyAsync(u => u.Email == req.Email))
                return Conflict(new { message = "Email already in use" });

            if (!await _context.Roles.AnyAsync(r => r.RoleId == req.RoleId))
                return BadRequest(new { message = "Invalid RoleId" });

            var user = new User
            {
                FirstName = req.FirstName,
                LastName = req.LastName,
                Email = req.Email,
                PasswordHash = _hasher.Hash(req.Password),
                RoleId = req.RoleId
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User registered successfully" });
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req)
        {
            var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Email == req.Email);
            if (user == null || !_hasher.Verify(req.Password, user.PasswordHash))
                return Unauthorized(new { message = "Invalid email or password" });

            var jti = Guid.NewGuid().ToString();
            var refreshRaw = _tokenService.GenerateResetToken();

            var session = new UserSession
            {
                UserId = user.UserId,
                Jti = jti,
                RefreshTokenHash = _tokenService.HashToken(refreshRaw),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers["User-Agent"].ToString()
            };
            _context.UserSessions.Add(session);
            await _context.SaveChangesAsync();

            var response = _jwt.GenerateToken(user, jti);
            response.RefreshToken = refreshRaw;
            response.SessionId = session.Id;

            return Ok(response);
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
            if (user == null) return Ok(new { message = "If the email exists, a reset link has been sent" });

            var rawToken = _tokenService.GenerateResetToken();
            var tokenHash = _tokenService.HashToken(rawToken);

            var resetToken = new PasswordResetToken
            {
                UserId = user.UserId,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };

            _context.PasswordResetTokens.Add(resetToken);
            await _context.SaveChangesAsync();

            var frontendUrl = _config["Frontend:ResetPasswordUrl"];
            var resetLink = $"{frontendUrl}?token={rawToken}";
            await _email.SendPasswordResetEmailAsync(user.Email, resetLink);

            return Ok(new { message = "If the email exists, a reset link has been sent" });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
        {
            var tokenHash = _tokenService.HashToken(req.Token);
            var resetToken = await _context.PasswordResetTokens
              .Include(t => t.User)
              .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && !t.IsUsed);

            if (resetToken == null || resetToken.ExpiresAt < DateTime.UtcNow)
                return BadRequest(new { message = "Invalid or expired token" });

            resetToken.User.PasswordHash = _hasher.Hash(req.NewPassword);
            resetToken.IsUsed = true;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Password has been reset successfully" });
        }

        [HttpGet("me")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<ActionResult<UserResponse>> GetMe()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.Include(u => u.Role).FirstAsync(u => u.UserId == userId);

            return Ok(new UserResponse
            {
                UserId = user.UserId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role!.RoleName
            });
        }

        [HttpPut("me")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateUserRequest req)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FirstAsync(u => u.UserId == userId);

            // prevent duplicate email
            if (await _context.Users.AnyAsync(u => u.Email == req.Email && u.UserId != userId))
                return Conflict(new { message = "Email already in use" });

            user.FirstName = req.FirstName;
            user.LastName = req.LastName;
            user.Email = req.Email;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Profile updated" });
        }

        [HttpPost("change-password")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FirstAsync(u => u.UserId == userId);

            if (!_hasher.Verify(req.CurrentPassword, user.PasswordHash))
                return BadRequest(new { message = "Current password is incorrect" });

            if (req.NewPassword != req.ConfirmNewPassword)
                return BadRequest(new { message = "New passwords do not match" });

            user.PasswordHash = _hasher.Hash(req.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Password changed successfully" });
        }

        [HttpPost("logout")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public IActionResult Logout()
        {
            return Ok(new { message = "Logged out successfully" });
        }
    }
}