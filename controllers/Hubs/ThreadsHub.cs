using Microsoft.AspNetCore.SignalR;
using backend.Data;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Hubs
{
    public class ThreadsHub : Hub
    {
        public async Task SendNotification(int userId, string type, string content)
        {
            await Clients.User(userId.ToString()).SendAsync("ReceiveNotification", new { type, content });
        }
    }
}
