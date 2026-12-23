using Microsoft.AspNetCore.Mvc;

namespace dotnet_login_project.Controllers;

public abstract class ResourceControllerBase : ControllerBase
{
    protected ObjectResult MissingProject(Guid id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Resource not found",
            detail: $"Project '{id}' was not found.");

    protected ObjectResult MissingTask(Guid id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Resource not found",
            detail: $"Task '{id}' was not found.");
}
