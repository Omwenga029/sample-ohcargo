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
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var totalPosts = await _context.CommunityThreads.CountAsync();
            var communityMembers = await _context.Users.CountAsync();
            var engagementRate = 68;
            var activeToday = await _context.Users
                .CountAsync(u => u.LastOnline != null && u.LastOnline.Value.Date == DateTime.UtcNow.Date);

            return Ok(new
            {
                totalPosts,
                communityMembers,
                engagementRate,
                activeToday
            });
        }
    }
}