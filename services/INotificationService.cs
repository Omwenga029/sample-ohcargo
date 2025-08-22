using backend.Models;

namespace backend.Services
{
    public interface INotificationService
    {
        Task CreateNotificationAsync(int userId, int triggeringUserId, string type, string content, int? threadId = null, int? commentId = null);
        Task MarkAsReadAsync(int notificationId, int userId);
        Task MarkAllAsReadAsync(int userId);
        Task<int> GetUnreadCountAsync(int userId);
    }
}