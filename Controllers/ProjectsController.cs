using System.ComponentModel.DataAnnotations;
using dotnet_login_project.Data;
using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace dotnet_login_project.Controllers;

[ApiController]
[Route("api/projects")]
public class ProjectsController(UserDbContext db) : ResourceControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProjectResponse>>> List(
        [FromQuery, Range(1, 1000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var total = await db.Projects.CountAsync(cancellationToken);
        var items = await db.Projects.AsNoTracking().OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProjectResponse(p.Id, p.Name, p.Description, p.CreatedAt))
            .ToListAsync(cancellationToken);
        return Ok(new PagedResponse<ProjectResponse>(items, page, pageSize, total));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProjectResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await db.Projects.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new ProjectResponse(p.Id, p.Name, p.Description, p.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
        return result is null ? MissingProject(id) : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectResponse>> Create(ProjectRequest request, CancellationToken cancellationToken)
    {
        var project = new Project
        {
            Id = Guid.NewGuid(), Name = request.Name.Trim(), Description = request.Description?.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);
        var response = new ProjectResponse(project.Id, project.Name, project.Description, project.CreatedAt);
        return CreatedAtAction(nameof(Get), new { id = project.Id }, response);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, ProjectRequest request, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FindAsync([id], cancellationToken);
        if (project is null) return MissingProject(id);
        project.Name = request.Name.Trim();
        project.Description = request.Description?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FindAsync([id], cancellationToken);
        if (project is null) return MissingProject(id);
        db.Projects.Remove(project);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
