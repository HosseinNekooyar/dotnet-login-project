namespace dotnet_login_project.Dtos.Responses;

public record ProjectResponse(Guid Id, string Name, string? Description, DateTimeOffset CreatedAt);
