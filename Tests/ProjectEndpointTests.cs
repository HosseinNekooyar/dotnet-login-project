using System.Net;
using System.Net.Http.Json;
using dotnet_login_project.Data;
using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace ProjectApi.Tests;

public class ProjectEndpointTests
{
    private sealed class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string databaseName = Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<UserDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<UserDbContext>>();
                services.AddDbContext<UserDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        }
    }

    [Fact]
    public async Task ProjectAndTaskEndpoints_SupportFullLifecycle()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var created = await client.PostAsJsonAsync("/api/projects", new ProjectRequest { Name = "Portfolio" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var project = (await created.Content.ReadFromJsonAsync<ProjectResponse>())!;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/projects/{project.Id}")).StatusCode);

        var taskCreated = await client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks",
            new ProjectTaskRequest { Title = "Write README", Status = ProjectTaskStatus.ToDo });
        Assert.Equal(HttpStatusCode.Created, taskCreated.StatusCode);
        var task = (await taskCreated.Content.ReadFromJsonAsync<ProjectTaskResponse>())!;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/tasks/{task.Id}")).StatusCode);

        var update = await client.PutAsJsonAsync($"/api/tasks/{task.Id}",
            new ProjectTaskRequest { Title = "Write README", Status = ProjectTaskStatus.Done });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var page = await client.GetFromJsonAsync<PagedResponse<ProjectTaskResponse>>(
            $"/api/projects/{project.Id}/tasks?status=Done&page=1&pageSize=10");
        Assert.Single(page!.Items);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/projects/{project.Id}",
            new ProjectRequest { Name = "Updated" })).StatusCode);
        var projects = await client.GetFromJsonAsync<PagedResponse<ProjectResponse>>("/api/projects");
        Assert.Single(projects!.Items);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/projects/{project.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/tasks/{task.Id}")).StatusCode);
    }

    [Fact]
    public async Task InvalidRequests_ReturnExpectedStatusCodes()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/projects",
            new ProjectRequest { Name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/projects?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"/api/projects/{Guid.NewGuid()}/tasks",
            new ProjectTaskRequest { Title = "Missing parent" })).StatusCode);
    }
}
