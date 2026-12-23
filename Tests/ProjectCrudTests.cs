using System.ComponentModel.DataAnnotations;
using dotnet_login_project.Controllers;
using dotnet_login_project.Data;
using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ProjectApi.Tests;

public class ProjectCrudTests
{
    private static UserDbContext CreateDb() => new(new DbContextOptionsBuilder<UserDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task ProjectLifecycle_CreatesReadsUpdatesAndDeletes()
    {
        await using var db = CreateDb();
        var controller = new ProjectsController(db);
        var created = Assert.IsType<CreatedAtActionResult>((await controller.Create(
            new ProjectRequest { Name = "  Portfolio  " }, default)).Result);
        var project = Assert.IsType<ProjectResponse>(created.Value);
        Assert.Equal("Portfolio", project.Name);

        var read = Assert.IsType<OkObjectResult>((await controller.Get(project.Id, default)).Result);
        Assert.Equal(project.Id, Assert.IsType<ProjectResponse>(read.Value).Id);

        Assert.IsType<NoContentResult>(await controller.Update(project.Id,
            new ProjectRequest { Name = "Updated" }, default));
        Assert.Equal("Updated", (await db.Projects.FindAsync(project.Id))!.Name);
        Assert.IsType<NoContentResult>(await controller.Delete(project.Id, default));
        Assert.IsType<NotFoundResult>((await controller.Get(project.Id, default)).Result);
    }

    [Fact]
    public async Task ProjectList_PaginatesInStableOrder()
    {
        await using var db = CreateDb();
        var controller = new ProjectsController(db);
        for (var i = 0; i < 3; i++)
            await controller.Create(new ProjectRequest { Name = $"Project {i}" }, default);

        var result = Assert.IsType<OkObjectResult>((await controller.List(2, 2)).Result);
        var page = Assert.IsType<PagedResponse<ProjectResponse>>(result.Value);
        Assert.Equal(3, page.TotalCount);
        Assert.Single(page.Items);
    }

    [Fact]
    public async Task TaskLifecycle_SupportsFilteringAndUpdates()
    {
        await using var db = CreateDb();
        var projects = new ProjectsController(db);
        var tasks = new ProjectTasksController(db);
        var createdProject = Assert.IsType<CreatedAtActionResult>((await projects.Create(
            new ProjectRequest { Name = "Demo" }, default)).Result);
        var project = Assert.IsType<ProjectResponse>(createdProject.Value);

        var createdTask = Assert.IsType<CreatedAtActionResult>((await tasks.Create(project.Id,
            new ProjectTaskRequest { Title = "Write tests", Status = ProjectTaskStatus.ToDo }, default)).Result);
        var task = Assert.IsType<ProjectTaskResponse>(createdTask.Value);

        Assert.IsType<NoContentResult>(await tasks.Update(task.Id,
            new ProjectTaskRequest { Title = "Write more tests", Status = ProjectTaskStatus.Done }, default));
        var list = Assert.IsType<OkObjectResult>((await tasks.List(project.Id, 1, 20, ProjectTaskStatus.Done)).Result);
        Assert.Single(Assert.IsType<PagedResponse<ProjectTaskResponse>>(list.Value).Items);
        Assert.IsType<OkObjectResult>((await tasks.Get(task.Id, default)).Result);
        Assert.IsType<NoContentResult>(await tasks.Delete(task.Id, default));
        Assert.IsType<NotFoundResult>((await tasks.Get(task.Id, default)).Result);
    }

    [Fact]
    public async Task TaskCreation_RequiresExistingProject()
    {
        await using var db = CreateDb();
        var tasks = new ProjectTasksController(db);
        Assert.IsType<NotFoundResult>((await tasks.Create(Guid.NewGuid(),
            new ProjectTaskRequest { Title = "Missing parent" }, default)).Result);
    }

    [Fact]
    public void ProjectMapping_ConfiguresCascadeDelete()
    {
        using var db = CreateDb();
        var foreignKey = db.Model.FindEntityType(typeof(ProjectTask))!.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }
    [Fact]
    public void Requests_RejectBlankAndOversizedFields()
    {
        var errors = new List<ValidationResult>();
        var project = new ProjectRequest { Name = " " };
        Assert.False(Validator.TryValidateObject(project, new ValidationContext(project), errors, true));
        errors.Clear();
        var request = new ProjectTaskRequest { Title = new string('x', 161) };
        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request), errors, true));
    }
}
