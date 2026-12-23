using System.ComponentModel.DataAnnotations;

namespace dotnet_login_project.Dtos.Requests
{
    public class UserLoginDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}