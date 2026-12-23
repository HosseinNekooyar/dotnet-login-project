using System.Net;
using System.Net.Http.Json;
using dotnet_login_project.Data;
using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using dotnet_login_project.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace ProjectApi.Tests;

public class ProjectEndpointTests
{
    private sealed class ApiFactory : IDisposable
    {
        private readonly WebApplication app;

        public ApiFactory(bool failWrites = false)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Testing",
                ApplicationName = typeof(ProjectsController).Assembly.GetName().Name
            });
            builder.WebHost.UseTestServer();
            builder.Services.AddControllers().AddApplicationPart(typeof(ProjectsController).Assembly);
            builder.Services.AddProblemDetails();
            var databaseName = Guid.NewGuid().ToString();
            builder.Services.AddDbContext<UserDbContext>(options => options.UseInMemoryDatabase(databaseName));
            if (failWrites)
            {
                builder.Services.RemoveAll<UserDbContext>();
                builder.Services.AddScoped<UserDbContext>(sp => new FailingDbContext(
                    sp.GetRequiredService<DbContextOptions<UserDbContext>>()));
            }
            app = builder.Build();
            app.UseExceptionHandler();
            app.MapControllers();
            app.StartAsync().GetAwaiter().GetResult();
        }

        public HttpClient CreateClient() => app.GetTestClient();
        public void Dispose() => app.DisposeAsync().AsTask().GetAwaiter().GetResult();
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

    private sealed class FailingDbContext(DbContextOptions<UserDbContext> options) : UserDbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated database failure");
    }

    [Theory]
    [InlineData("{\"name\":\"\"}")]
    [InlineData("{\"name\":null}")]
    [InlineData("{")]
    public async Task InvalidProjectBodies_ReturnValidationProblem(string json)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var body = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/projects", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("{\"title\":\"Task\",\"status\":\"Unknown\"}")]
    [InlineData("{\"title\":\"Task\",\"status\":99}")]
    [InlineData("{\"title\":\"Task\",\"dueDate\":\"invalid\"}")]
    [InlineData("{\"title\":\" \"}")]
    public async Task InvalidTaskBodies_ReturnBadRequest(string json)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var body = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsync($"/api/projects/{Guid.NewGuid()}/tasks", body)).StatusCode);
    }

    [Fact]
    public async Task MissingResources_ReturnProblemDetails()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync($"/api/tasks/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.Equal(404, problem!.Status);
        Assert.Equal("Resource not found", problem.Title);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/projects/not-a-guid")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(
            $"/api/projects/{Guid.NewGuid()}/tasks?status=99")).StatusCode);
    }

    [Fact]
    public async Task UnexpectedFailure_ReturnsProblemDetails()
    {
        using var factory = new ApiFactory(failWrites: true);
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/projects", new ProjectRequest { Name = "Example" });
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("Simulated database failure", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task LengthLimits_AreEnforced()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/projects",
            new ProjectRequest { Name = new string('a', 120) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/projects",
            new ProjectRequest { Name = new string('a', 121) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/projects",
            new ProjectRequest { Name = "Example", Description = new string('a', 2001) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/projects/{Guid.NewGuid()}/tasks",
            new ProjectTaskRequest { Title = new string('a', 161) })).StatusCode);
    }
}
