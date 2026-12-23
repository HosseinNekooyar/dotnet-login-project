using System.ComponentModel.DataAnnotations;
using dotnet_login_project.Data;
using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace dotnet_login_project.Controllers;

[ApiController]
public class ProjectTasksController(UserDbContext db) : ResourceControllerBase
{
    [HttpGet("api/projects/{projectId}/tasks")]
    public async Task<ActionResult<PagedResponse<ProjectTaskResponse>>> List(
        Guid projectId, [FromQuery, Range(1, 1000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, EnumDataType(typeof(ProjectTaskStatus))] ProjectTaskStatus? status = null, CancellationToken cancellationToken = default)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken)) return MissingProject(projectId);
        var query = db.ProjectTasks.AsNoTracking().Where(t => t.ProjectId == projectId);
        if (status.HasValue) query = query.Where(t => t.Status == status.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new ProjectTaskResponse(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.DueDate, t.CreatedAt))
            .ToListAsync(cancellationToken);
        return Ok(new PagedResponse<ProjectTaskResponse>(items, page, pageSize, total));
    }

    [HttpGet("api/tasks/{id}")]
    public async Task<ActionResult<ProjectTaskResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await db.ProjectTasks.AsNoTracking().Where(t => t.Id == id)
            .Select(t => new ProjectTaskResponse(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.DueDate, t.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
        return result is null ? MissingTask(id) : Ok(result);
    }

    [HttpPost("api/projects/{projectId}/tasks")]
    public async Task<ActionResult<ProjectTaskResponse>> Create(Guid projectId, ProjectTaskRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken)) return MissingProject(projectId);
        var task = new ProjectTask
        {
            Id = Guid.NewGuid(), ProjectId = projectId, Title = request.Title.Trim(),
            Description = request.Description?.Trim(), Status = request.Status, DueDate = request.DueDate,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.ProjectTasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        var response = new ProjectTaskResponse(task.Id, task.ProjectId, task.Title, task.Description, task.Status, task.DueDate, task.CreatedAt);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, response);
    }

    [HttpPut("api/tasks/{id}")]
    public async Task<IActionResult> Update(Guid id, ProjectTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await db.ProjectTasks.FindAsync([id], cancellationToken);
        if (task is null) return MissingTask(id);
        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Status = request.Status;
        task.DueDate = request.DueDate;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("api/tasks/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var task = await db.ProjectTasks.FindAsync([id], cancellationToken);
        if (task is null) return MissingTask(id);
        db.ProjectTasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
