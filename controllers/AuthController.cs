using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using backend.Services;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        private readonly INotificationService _notificationService;
        private readonly IEmailService _emailService;

        public AuthController(AppDbContext context, IConfiguration configuration, INotificationService notificationService, IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _notificationService = notificationService;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Username, Email and Password are required");

            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return BadRequest("Username already exists");

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Email already exists");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);
            
            Console.WriteLine($"Generated BCrypt hash for user {dto.Username}: {hashedPassword}");
            Console.WriteLine($"Hash length: {hashedPassword.Length}");

            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                Password = hashedPassword
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { user.Id, user.Username, user.Email });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Username and Password are required");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
            
            if (user == null)
            {
                return Unauthorized("Invalid credentials");
            }
            
            Console.WriteLine($"User: {user.Username}");
            Console.WriteLine($"Stored password hash: {user.Password}");
            Console.WriteLine($"Password hash length: {user.Password?.Length ?? 0}");
            
            try
            {
                if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.Password))
                {
                    return Unauthorized("Invalid credentials");
                }
            }
            catch (BCrypt.Net.SaltParseException ex)
            {
                Console.WriteLine($"BCrypt SaltParseException: {ex.Message}");
                Console.WriteLine($"Password hash causing issue: {user.Password}");
                return Unauthorized("Authentication system error - please contact administrator");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"BCrypt verification error: {ex.Message}");
                return Unauthorized("Invalid credentials");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username)
            };
            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                }
            );

            var jwtKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key missing");
            var jwtIssuer = _configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("JWT Issuer missing");
            var jwtAudience = _configuration["Jwt:Audience"] ?? throw new InvalidOperationException("JWT Audience missing");
            if (!int.TryParse(_configuration["Jwt:DurationInMinutes"], out int jwtDuration))
                throw new InvalidOperationException("JWT Duration must be an integer");

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var tokenClaims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("username", user.Username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: tokenClaims,
                expires: DateTime.UtcNow.AddMinutes(jwtDuration),
                signingCredentials: credentials
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

           
            return Ok(new
            {
                token = tokenString,
                username = user.Username
            });
        }

        [HttpGet("whoami")]
        [Authorize]
        public IActionResult WhoAmI()
        {
            return Ok(new
            {
                Username = User.Identity?.Name,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            });
        }

        [HttpGet("test")]
        [Authorize]
        public IActionResult Test()
        {
            var userIdClaim = User.FindFirst(JwtRegisteredClaimNames.Sub);
            return Ok(new
            {
                Message = "Authorized!",
                UserId = userIdClaim?.Value,
                Claims = User.Claims.Select(c => new { c.Type, c.Value })
            });
        }

        [HttpGet("servertime")]
        [AllowAnonymous]
        public IActionResult GetServerTime()
        {
            return Ok(new
            {
                ServerTimeUTC = DateTime.UtcNow,
                ServerTimeLocal = DateTime.Now
            });
        }
        
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
                return BadRequest("Email is required");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
            {
                return Ok(new { message = "If your email is registered, you will receive a password reset link." });
            }

            var token = Guid.NewGuid().ToString();
            var expiryTime = DateTime.UtcNow.AddHours(1);

            user.PasswordResetToken = token;
            user.ResetTokenExpires = expiryTime;

            await _context.SaveChangesAsync();

            var resetLink = $"http://localhost:5173/reset-password?token={token}";
            var emailBody = $@"
                <h2>Password Reset Request</h2>
                <p>You have requested to reset your password. Click the link below to reset your password:</p>
                <a href='{resetLink}'>Reset Password</a>
                <p>This link will expire in 1 hour.</p>
                <p>If you did not request this, please ignore this email.</p>
            ";

            await _emailService.SendEmailAsync(user.Email, "Password Reset Request", emailBody);

            return Ok(new { message = "If your email is registered, you will receive a password reset link." });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Token) || string.IsNullOrWhiteSpace(dto.NewPassword))
                return BadRequest("Token and new password are required");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.PasswordResetToken == dto.Token);
            if (user == null || user.ResetTokenExpires < DateTime.UtcNow)
                return BadRequest("Invalid or expired token");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            
            Console.WriteLine($"Generated BCrypt hash for password reset: {hashedPassword}");
            Console.WriteLine($"Hash length: {hashedPassword.Length}");
            
            user.Password = hashedPassword;
            
            user.PasswordResetToken = null;
            user.ResetTokenExpires = null;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Password reset successfully" });
        }
    }
}
