using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class Notification
    {
        public int Id { get; set; }
        
        [Required]
        public string Type { get; set; } = string.Empty;
        
        public string? Content { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        
        public int? TriggeringUserId { get; set; }
        public User? TriggeringUser { get; set; }
        
        public int? ThreadId { get; set; }
        public CommunityThread? Thread { get; set; }
        
        public int? CommentId { get; set; }
        public Comment? Comment { get; set; }
        
        public bool IsRead { get; set; } = false;
    }
}