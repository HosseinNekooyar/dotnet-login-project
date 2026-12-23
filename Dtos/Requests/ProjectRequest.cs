using System.ComponentModel.DataAnnotations;

namespace dotnet_login_project.Dtos.Requests;

public class ProjectRequest
{
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }
}
