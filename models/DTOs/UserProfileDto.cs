namespace backend.Models.DTOs
{
    public class UserProfileDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string JoinDate { get; set; } = string.Empty;
        public int FollowingCount { get; set; }
        public int FollowersCount { get; set; }
        public int PostsCount { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<CommunityThreadResponseDto> Posts { get; set; } = new List<CommunityThreadResponseDto>();
    }
}