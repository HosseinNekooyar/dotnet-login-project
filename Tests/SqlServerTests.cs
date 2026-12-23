using dotnet_login_project.Data;
using dotnet_login_project.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ProjectApi.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PROJECT_API_SQLSERVER_TEST_CONNECTION")))
            Skip = "Set PROJECT_API_SQLSERVER_TEST_CONNECTION to run SQL Server integration tests.";
    }
}

public class SqlServerTests
{
    [SqlServerFact]
    public async Task Migrations_ApplyAndCascadeDeletesTasks()
    {
        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("PROJECT_API_SQLSERVER_TEST_CONNECTION"))
        {
            InitialCatalog = "ProjectApiTest_" + Guid.NewGuid().ToString("N")
        };
        var options = new DbContextOptionsBuilder<UserDbContext>().UseSqlServer(connection.ConnectionString).Options;

        try
        {
            await using (var db = new UserDbContext(options))
            {
                await db.Database.MigrateAsync();
                Assert.Empty(await db.Database.GetPendingMigrationsAsync());
                var project = new Project { Id = Guid.NewGuid(), Name = "SQL test", CreatedAt = DateTimeOffset.UtcNow };
                project.Tasks.Add(new ProjectTask
                {
                    Id = Guid.NewGuid(), Title = "Cascade test", CreatedAt = DateTimeOffset.UtcNow
                });
                db.Projects.Add(project);
                await db.SaveChangesAsync();
            }

            await using (var db = new UserDbContext(options))
            {
                var project = await db.Projects.SingleAsync();
                db.Projects.Remove(project);
                await db.SaveChangesAsync();
            }

            await using (var db = new UserDbContext(options))
            {
                Assert.Empty(await db.ProjectTasks.ToListAsync());
            }
        }
        finally
        {
            await using var db = new UserDbContext(options);
            await db.Database.EnsureDeletedAsync();
        }
    }
}
