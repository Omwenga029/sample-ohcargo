"# BACKEND" 
"# BACKEND" 
# Community API Backend

A robust .NET 9.0 backend for a community platform with user authentication, real-time notifications, and social features.

## Features

- **User Authentication**: Secure registration, login, and JWT/Cookie-based authentication
- **Community Threads**: Create, read, update, and delete community posts
- **Media Support**: Upload images and videos with posts
- **Social Features**: Like posts, comment on threads
- **Real-time Notifications**: WebSocket-based real-time notifications using SignalR
- **Password Management**: Forgot password and reset functionality with email support
- **Real-time Updates**: SignalR integration for live thread updates
- **API Documentation**: Swagger/OpenAPI documentation

## Technologies Used

- **.NET 9.0**: Core framework
- **Entity Framework Core**: ORM for data access
- **SQLite**: Database storage
- **JWT**: Token-based authentication
- **SignalR**: Real-time web functionality
- **Swagger/OpenAPI**: API documentation
- **BCrypt**: Password hashing

## Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Visual Studio](https://visualstudio.microsoft.com/) or [Visual Studio Code](https://code.visualstudio.com/)

## Getting Started

### Installation

1. Clone the repository:
   ```bash
   git clone <repository-url>
   cd backend
   ```

2. Restore dependencies:
   ```bash
   dotnet restore
   ```

3. Update database:
   ```bash
   dotnet ef database update
   ```

### Configuration

The application uses the following configuration in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=app.db"
  },
  "Jwt": {
    "Key": "your-secret-key-here",
    "Issuer": "http://localhost:5084",
    "Audience": "http://localhost:5084",
    "DurationInMinutes": 1440
  }
}
```

### Running the Application

1. Run the application:
   ```bash
   dotnet run
   ```

2. The API will be available at `http://localhost:5084`

3. For development, you can also use:
   ```bash
   dotnet watch run
   ```

### API Documentation

The API is documented using Swagger. When running the application, you can access the documentation at:
- `http://localhost:5084/swagger`

This provides:
- Interactive API testing
- Detailed endpoint descriptions
- Request/response schemas
- Authentication support

## Project Structure

```
backend/
├── Controllers/          # API controllers
├── Data/                # Database context
├── Models/              # Data models and DTOs
├── Services/            # Business logic services
├── Hubs/                # SignalR hubs
├── Helpers/             # Utility classes
├── Migrations/          # Database migrations
├── wwwroot/             # Static files (uploads, placeholders)
├── Properties/          # Application properties
├── appsettings.json     # Configuration
└── Program.cs           # Application entry point
```

## Key API Endpoints

### Authentication
- `POST /api/auth/register` - Register a new user
- `POST /api/auth/login` - Login and get JWT token
- `POST /api/auth/forgot-password` - Request password reset
- `POST /api/auth/reset-password` - Reset password with token

### Community Threads
- `POST /api/threads` - Create a new thread (with optional image/video)
- `GET /api/threads` - Get all threads
- `DELETE /api/threads/{id}` - Delete a thread (owner only)

### Comments
- `POST /api/threads/{threadId}/comments` - Add comment to thread
- `GET /api/threads/{threadId}/comments` - Get comments for a thread

### Likes
- `POST /api/threads/{threadId}/like` - Like a thread
- `DELETE /api/threads/{threadId}/like` - Unlike a thread
- `GET /api/threads/{threadId}/likes` - Get likes for a thread

### Notifications
- `GET /api/notifications` - Get user notifications
- `PUT /api/notifications/{id}/read` - Mark notification as read
- `PUT /api/notifications/read-all` - Mark all notifications as read

### Community
- `GET /api/community/members` - Get all community members

## Real-time Features

The application uses SignalR for real-time updates:
- New threads are broadcast to all connected clients
- Notifications are sent in real-time to users

Connect to the SignalR hub at `/threadshub` for real-time thread updates.

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a pull request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

For support, email [support@example.com](mailto:support@example.com) or open an issue in the repository.
