using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class Like
    {
        public int Id { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public int ThreadId { get; set; }
        public CommunityThread Thread { get; set; } = null!;
        
        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}