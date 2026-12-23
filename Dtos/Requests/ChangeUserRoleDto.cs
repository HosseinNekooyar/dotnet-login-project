using System.ComponentModel.DataAnnotations;

namespace dotnet_login_project.Dtos.Requests
{
    public class ChangeUserRoleDto
    {
        [Required]
        [RegularExpression(
            "^(Admin|Viewer|Publisher)$",
            ErrorMessage = "Role must be Admin, Viewer, or Publisher."
        )]
        public string Role { get; set; } = string.Empty;
    }
}