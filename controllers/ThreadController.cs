using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using backend.Data;
using backend.Models;
using backend.Models.DTOs;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ThreadsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ThreadsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateThread([FromForm] CommunityThreadDto dto)
        {
            var userIdClaim = User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Invalid or missing user ID in token");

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

            // Save video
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
                Content = dto.Content,
                ImageUrl = imageUrl,
                VideoUrl = videoUrl,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.CommunityThreads.Add(thread);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                thread.Id,
                thread.Content,
                thread.ImageUrl,
                thread.VideoUrl,
                thread.CreatedAt
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetAllThreads()
        {
            var threads = await _context.CommunityThreads
                .Include(t => t.User)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return Ok(threads.Select(t => new
            {
                t.Id,
                t.Content,
                t.ImageUrl,
                t.VideoUrl,
                t.CreatedAt,
                User = new
                {
                    t.User!.Id,
                    t.User.Username
                }
            }));
        }
    }
}
