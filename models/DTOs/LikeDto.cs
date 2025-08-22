namespace backend.Models.DTOs
{
    public class LikeDto
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ThreadId { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? ProfilePictureUrl { get; set; }
    }
}