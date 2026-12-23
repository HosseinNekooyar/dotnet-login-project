using System.ComponentModel.DataAnnotations;
using dotnet_login_project.Entities;

namespace dotnet_login_project.Dtos.Requests;

public class ProjectTaskRequest
{
    [Required, StringLength(160)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [EnumDataType(typeof(ProjectTaskStatus))]
    public ProjectTaskStatus Status { get; set; }

    public DateOnly? DueDate { get; set; }
}
