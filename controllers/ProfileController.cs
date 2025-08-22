using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProfileController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProfileController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null) return Unauthorized("User ID not found in token");

            int userId = int.Parse(userIdClaim.Value);
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound("User not found");

            var postsCount = await _context.CommunityThreads.CountAsync(t => t.UserId == userId);

            var userPosts = await _context.CommunityThreads
                .Where(t => t.UserId == userId)
                .Include(t => t.User)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new CommunityThreadResponseDto
                {
                    Id = t.Id,
                    Content = t.Content,
                    ImageUrl = t.ImageUrl,
                    VideoUrl = t.VideoUrl,
                    Username = t.User.Username,
                    ProfilePictureUrl = t.User.ProfilePictureUrl ?? GetDefaultAvatarPath() ?? "/placeholders/avatar.png",
                    Likes = t.Likes.Count,
                    CommentsCount = t.Comments.Count,
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();

            var profileDto = new UserProfileDto
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Bio = user.Bio ?? "",
                Location = "Not specified",
                JoinDate = user.LastOnline?.ToString("MMMM yyyy") ?? DateTime.UtcNow.ToString("MMMM yyyy"),
                FollowingCount = 0,
                FollowersCount = 0,
                PostsCount = postsCount,
                ProfilePictureUrl = user.ProfilePictureUrl,
                Username = user.Username,
                Email = user.Email,
                Posts = userPosts
            };

            return Ok(profileDto);
        }

        [Authorize]
        [HttpPut("update")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null) return Unauthorized("User ID not found in token");

            int userId = int.Parse(userIdClaim.Value);
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound("User not found");

            if (!string.IsNullOrWhiteSpace(dto.Username))
                user.Username = dto.Username;

            if (!string.IsNullOrWhiteSpace(dto.Bio))
                user.Bio = dto.Bio;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.Id,
                user.Username,
                user.Email,
                user.Bio,
                user.ProfilePictureUrl
            });
        }

        [Authorize]
        [HttpPost("upload-profile-picture")]
        public async Task<IActionResult> UploadProfilePicture([FromForm] IFormFile picture)
        {
            if (picture == null || picture.Length == 0)
                return BadRequest("No picture uploaded");

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null) return Unauthorized("User ID not found in token");

            int userId = int.Parse(userIdClaim.Value);
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound("User not found");

            var uploadsFolder = Path.Combine(_env.WebRootPath, "profile_pics");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(picture.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }

            user.ProfilePictureUrl = $"/profile_pics/{fileName}";
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Profile picture updated successfully",
                user.ProfilePictureUrl
            });
        }
        
        private string? GetDefaultAvatarPath()
        {
            var defaultAvatarPath = Path.Combine(_env.WebRootPath, "placeholders", "avatar.png");
            return System.IO.File.Exists(defaultAvatarPath) ? "/placeholders/avatar.png" : null;
        }
    }
}
