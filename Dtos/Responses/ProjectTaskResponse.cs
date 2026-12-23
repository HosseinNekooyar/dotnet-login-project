using dotnet_login_project.Entities;

namespace dotnet_login_project.Dtos.Responses;

public record ProjectTaskResponse(Guid Id, Guid ProjectId, string Title, string? Description,
    ProjectTaskStatus Status, DateOnly? DueDate, DateTimeOffset CreatedAt);
