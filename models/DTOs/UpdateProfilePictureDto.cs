using Microsoft.AspNetCore.Http;

namespace backend.Models.DTOs
{
    public class UpdateProfilePictureDto
    {
        public IFormFile? ProfilePicture { get; set; }
    }
}
