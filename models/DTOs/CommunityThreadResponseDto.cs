namespace backend.Models.DTOs
{
    public class CommunityThreadResponseDto
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? VideoUrl { get; set; }
        public string Username { get; set; } = string.Empty;   
        public string? ProfilePictureUrl { get; set; }        
        public int Likes { get; set; }                       
        public int CommentsCount { get; set; }                // ✅ Fix
        public DateTime CreatedAt { get; set; }               // Or string, if preferred
    }
}
