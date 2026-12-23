# Project Management API

An ASP.NET Core Web API for managing projects and their tasks. The API uses Entity Framework Core with SQL Server and exposes JSON endpoints.

## Features

- Create, read, update, and delete projects and tasks
- List projects and filter tasks by status
- Paginated lists with a total count
- Request validation and standard HTTP error responses
- EF Core migrations and automated controller tests

## Requirements

- .NET 10 SDK
- SQL Server
- EF Core command-line tools matching the project's EF Core major version

## Run locally

1. Open a terminal in the repository root.
2. Configure the `UserDataBase` connection string under `ConnectionStrings` in your local application configuration. Use `appsettings.example.json` as a reference and keep local values out of the repository.
3. Apply the database migrations to your local database.

```powershell
dotnet restore
dotnet ef database update
dotnet run
```

Use the URL printed by `dotnet run` as the base URL. Swagger UI is available at `/swagger` in Development.

## Endpoints

| Method | Path | Description |
|---|---|---|
| GET | /api/projects | List projects |
| POST | /api/projects | Create a project |
| GET | /api/projects/{id} | Get a project |
| PUT | /api/projects/{id} | Update a project |
| DELETE | /api/projects/{id} | Delete a project and its tasks |
| GET | /api/projects/{projectId}/tasks | List tasks in a project |
| POST | /api/projects/{projectId}/tasks | Create a task |
| GET | /api/tasks/{id} | Get a task |
| PUT | /api/tasks/{id} | Update a task |
| DELETE | /api/tasks/{id} | Delete a task |

List endpoints accept `page` and `pageSize` (defaults 1 and 20, maximum page size 100). The task list also accepts `status`, such as `InProgress`.

## Example requests

Create a project with `POST /api/projects`.

```json
{
  "name": "Portfolio website",
  "description": "Build a personal portfolio"
}
```

Create a task with `POST /api/projects/{projectId}/tasks`.

```json
{
  "title": "Design the home page",
  "description": "Draft the first layout",
  "status": "ToDo",
  "dueDate": "2027-01-15"
}
```

Task statuses are `ToDo`, `InProgress`, and `Done`. Dates use `YYYY-MM-DD`. Creates return 201, successful updates and deletes return 204, invalid requests return 400, and missing records return 404.

## Tests

```powershell
dotnet test Tests/ProjectApi.Tests.csproj
```

The tests exercise controller behavior using EF Core's in-memory provider. They do not replace SQL Server integration tests.

## Structure

- `Controllers/` contains HTTP endpoints.
- `Entities/` contains database models.
- `Dtos/` contains request and response types.
- `Data/` contains the EF Core context and mappings.
- `Migrations/` contains database schema changes.
- `Tests/` contains automated tests.
