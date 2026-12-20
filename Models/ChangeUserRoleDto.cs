using System.ComponentModel.DataAnnotations;

namespace dotnet_login_project.Models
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