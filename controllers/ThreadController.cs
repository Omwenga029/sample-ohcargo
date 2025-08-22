using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.AspNetCore.Authentication.Cookies;
using backend.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.IO;
using backend.Services;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ThreadsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<ThreadsHub> _hubContext;
        private readonly INotificationService _notificationService;

        public ThreadsController(AppDbContext context, IWebHostEnvironment env, IHubContext<ThreadsHub> hubContext, INotificationService notificationService)
        {
            _context = context;
            _env = env;
            _hubContext = hubContext;
            _notificationService = notificationService;
        }

        private string? GetDefaultAvatarPath()
        {
            var defaultAvatarPath = Path.Combine(_env.WebRootPath, "placeholders", "avatar.png");
            return System.IO.File.Exists(defaultAvatarPath) ? "/placeholders/avatar.png" : null;
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> CreateThread([FromForm] CommunityThreadDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Invalid or missing user ID");

            if (string.IsNullOrWhiteSpace(dto.Content) && dto.Image == null && dto.Video == null)
                return BadRequest("Either content, image, or video must be provided");

            string? imageUrl = null;
            string? videoUrl = null;

            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsDir))
                Directory.CreateDirectory(uploadsDir);

            if (dto.Image != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.Image.FileName)}";
                var fullPath = Path.Combine(uploadsDir, fileName);
                using var stream = new FileStream(fullPath, FileMode.Create);
                await dto.Image.CopyToAsync(stream);
                imageUrl = $"/uploads/{fileName}";
            }

            if (dto.Video != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.Video.FileName)}";
                var fullPath = Path.Combine(uploadsDir, fileName);
                using var stream = new FileStream(fullPath, FileMode.Create);
                await dto.Video.CopyToAsync(stream);
                videoUrl = $"/uploads/{fileName}";
            }

            var thread = new CommunityThread
            {
                Content = dto.Content ?? string.Empty,
                ImageUrl = imageUrl,
                VideoUrl = videoUrl,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.CommunityThreads.Add(thread);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);

            var response = new CommunityThreadResponseDto
            {
                Id = thread.Id,
                Content = thread.Content,
                ImageUrl = thread.ImageUrl,
                VideoUrl = thread.VideoUrl,
                CreatedAt = thread.CreatedAt,
                Username = user?.Username ?? "Unknown",
                ProfilePictureUrl = user?.ProfilePictureUrl ?? GetDefaultAvatarPath() ?? "/placeholders/avatar.png",
                Likes = 0,
                CommentsCount = 0
            };

            await _hubContext.Clients.All.SendAsync("ReceiveThread", response);

            var allUsers = await _context.Users.Where(u => u.Id != userId).ToListAsync();
            var creator = await _context.Users.FindAsync(userId);
            
            foreach (var usr in allUsers)
            {
                var message = $"{creator?.Username ?? "Someone"} created a new post";
                await _notificationService.CreateNotificationAsync(
                    usr.Id,
                    userId,
                    "thread",
                    message,
                    thread.Id,
                    null);
            }

            return Ok(response);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllThreads()
        {
            var threads = await _context.CommunityThreads
                .Include(t => t.User)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new CommunityThreadResponseDto
                {
                    Id = t.Id,
                    Content = t.Content,
                    ImageUrl = t.ImageUrl,
                    VideoUrl = t.VideoUrl,
                    Username = t.User == null ? "Unknown" : t.User.Username,
                    ProfilePictureUrl = t.User == null || string.IsNullOrEmpty(t.User.ProfilePictureUrl)
                        ? GetDefaultAvatarPath() ?? "/placeholders/avatar.png"
                        : t.User.ProfilePictureUrl,
                    Likes = t.Likes.Count,
                    CommentsCount = t.Comments.Count,
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();

            return Ok(threads);
        }

        [HttpPost("{threadId:int}/comments")]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> AddComment(int threadId, [FromBody] CreateCommentDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Invalid or missing user ID");

            var thread = await _context.CommunityThreads.FindAsync(threadId);
            if (thread == null)
                return NotFound("Thread not found");

            var comment = new Comment
            {
                Content = dto.Content,
                ThreadId = threadId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Comments.Add(comment);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);

            var response = new CommentDto
            {
                Id = comment.Id,
                Content = comment.Content,
                CreatedAt = comment.CreatedAt,
                ThreadId = comment.ThreadId,
                UserId = comment.UserId,
                Username = user?.Username ?? "Unknown",
                ProfilePictureUrl = user?.ProfilePictureUrl ?? GetDefaultAvatarPath() ?? "/placeholders/avatar.png"
            };

            if (thread.UserId != userId)
            {
                var triggeringUser = await _context.Users.FindAsync(userId);
                var message = $"{triggeringUser?.Username ?? "Someone"} commented on your post";
                await _notificationService.CreateNotificationAsync(
                    thread.UserId,
                    userId,
                    "comment",
                    message,
                    threadId,
                    comment.Id);
            }

            return Ok(response);
        }

        [HttpGet("{threadId:int}/comments")]
        public async Task<IActionResult> GetCommentsForThread(int threadId)
        {
            var comments = await _context.Comments
                .Where(c => c.ThreadId == threadId)
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new CommentDto
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    ThreadId = c.ThreadId,
                    UserId = c.UserId,
                    Username = c.User.Username,
                    ProfilePictureUrl = c.User.ProfilePictureUrl ?? GetDefaultAvatarPath() ?? "/placeholders/avatar.png"
                })
                .ToListAsync();

            return Ok(comments);
        }

        [HttpPost("{threadId:int}/like")]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> LikeThread(int threadId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Invalid or missing user ID");

            var thread = await _context.CommunityThreads.FindAsync(threadId);
            if (thread == null)
                return NotFound("Thread not found");

            var existingLike = await _context.Likes
                .FirstOrDefaultAsync(l => l.ThreadId == threadId && l.UserId == userId);

            if (existingLike != null)
                return BadRequest("Thread already liked");

            var like = new Like
            {
                ThreadId = threadId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Likes.Add(like);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);

            var response = new LikeDto
            {
                Id = like.Id,
                CreatedAt = like.CreatedAt,
                ThreadId = like.ThreadId,
                UserId = like.UserId,
                Username = user?.Username ?? "Unknown",
                ProfilePictureUrl = user?.ProfilePictureUrl ?? GetDefaultAvatarPath() ?? "/placeholders/avatar.png"
            };

            if (thread.UserId != userId)
            {
                var triggeringUser = await _context.Users.FindAsync(userId);
                var message = $"{triggeringUser?.Username ?? "Someone"} liked your post";
                await _notificationService.CreateNotificationAsync(
                    thread.UserId,
                    userId,
                    "like",
                    message,
                    threadId,
                    null);
            }

            return Ok(response);
        }

        [HttpDelete("{threadId:int}/like")]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UnlikeThread(int threadId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Invalid or missing user ID");

            var like = await _context.Likes
                .FirstOrDefaultAsync(l => l.ThreadId == threadId && l.UserId == userId);

            if (like == null)
                return NotFound("Like not found");

            _context.Likes.Remove(like);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Thread unliked successfully" });
        }

        [HttpGet("{threadId:int}/likes")]
        public async Task<IActionResult> GetLikesForThread(int threadId)
        {
            var likes = await _context.Likes
                .Where(l => l.ThreadId == threadId)
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new LikeDto
                {
                    Id = l.Id,
                    CreatedAt = l.CreatedAt,
                    ThreadId = l.ThreadId,
                    UserId = l.UserId,
                    Username = l.User.Username,
                    ProfilePictureUrl = l.User.ProfilePictureUrl ?? GetDefaultAvatarPath() ?? "/placeholders/avatar.png"
                })
                .ToListAsync();

            return Ok(likes);
        }

        [HttpDelete("{id:int}")]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> DeleteThread(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Invalid or missing user ID");

            var thread = await _context.CommunityThreads
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (thread == null)
                return NotFound("Thread not found");

            if (thread.UserId != userId)
                return Forbid("You can only delete your own threads");

            _context.CommunityThreads.Remove(thread);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Thread deleted successfully" });
        }
    }
}
