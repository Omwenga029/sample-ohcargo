namespace backend.Models.DTOs
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        
        // User who triggered the notification
        public int? TriggeringUserId { get; set; }
        public string? TriggeringUsername { get; set; }
        public string? TriggeringUserAvatar { get; set; }
        
        // Thread information (if applicable)
        public int? ThreadId { get; set; }
        public string? ThreadContent { get; set; }
    }
}