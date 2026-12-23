# Project Management API

An ASP.NET Core Web API for managing projects and their tasks, backed by EF Core and SQL Server.

[Build and test](https://github.com/HosseinNekooyar/dotnet-login-project/actions/workflows/build.yml)

## Features

- Project and task CRUD endpoints
- One-to-many project/task relationship with cascading deletion
- Paginated lists and task filtering by status
- Request validation and Problem Details responses
- EF Core migrations, automated tests, and GitHub Actions

## Architecture

```mermaid
flowchart LR
    Client --> Controllers
    Controllers --> DbContext
    DbContext --> SQLServer[SQL Server]
    Controllers --> DTOs[Request and response DTOs]
```

Controllers handle HTTP requests. DTOs define the API contract, while EF Core maps entities to database tables.

## Run locally

Requirements

- .NET 10 SDK
- SQL Server
- EF Core command-line tools matching the project's EF Core major version

Configure the `UserDataBase` connection string under `ConnectionStrings` in your local application configuration. The repository includes `appsettings.example.json` as a reference. Use the existing migrations to create or update your local database.

```powershell
dotnet restore ProjectManagement.sln
dotnet ef database update
dotnet run --project 'dotnet login project.csproj'
```

Use the URL printed by the application as the base URL. Swagger UI is available at `/swagger` in Development.

## Endpoints

| Method | Path | Description |
|---|---|---|
| GET | `/api/projects` | List projects |
| POST | `/api/projects` | Create a project |
| GET | `/api/projects/{id}` | Get a project |
| PUT | `/api/projects/{id}` | Update a project |
| DELETE | `/api/projects/{id}` | Delete a project and its tasks |
| GET | `/api/projects/{projectId}/tasks` | List project tasks |
| POST | `/api/projects/{projectId}/tasks` | Create a task |
| GET | `/api/tasks/{id}` | Get a task |
| PUT | `/api/tasks/{id}` | Update a task |
| DELETE | `/api/tasks/{id}` | Delete a task |

Lists accept `page` and `pageSize` (defaults 1 and 20, maximum page size 100). Task lists also accept `status`.

```http
GET /api/projects/{projectId}/tasks?status=Done&page=1&pageSize=10
```

## Example requests

Create a project with `POST /api/projects`.

```json
{
  "name": "Portfolio website",
  "description": "Build a personal portfolio"
}
```

Use the returned project ID with `POST /api/projects/{projectId}/tasks`.

```json
{
  "title": "Design the home page",
  "description": "Draft the first layout",
  "status": "ToDo",
  "dueDate": "2027-01-15"
}
```

Project names are required and limited to 120 characters. Task titles are required and limited to 160 characters. Descriptions are optional and limited to 2,000 characters. Task statuses are `ToDo`, `InProgress`, and `Done`. Dates use `YYYY-MM-DD`.

## Responses

| Status | Meaning |
|---|---|
| 201 | Resource created |
| 204 | Update or deletion succeeded |
| 400 | Request validation failed |
| 404 | Resource not found |
| 500 | Unexpected server error |

Validation and missing-resource responses use Problem Details. Unexpected failures are handled by the application exception handler.

## Tests and CI

```powershell
dotnet test ProjectManagement.sln
```

Controller and isolated HTTP tests use EF Core's in-memory provider. GitHub Actions restores, builds, and runs tests on pushes and pull requests.

An optional SQL Server test applies migrations and verifies cascading deletion. It creates and deletes a uniquely named temporary database. Set `PROJECT_API_SQLSERVER_TEST_CONNECTION` to a connection string for a SQL Server instance where creating and deleting test databases is permitted. The test is skipped when the variable is absent. The workflow can use the repository secret of the same name when configured.

## Repository layout

- `Controllers/` — HTTP endpoints
- `Dtos/` — Request and response types
- `Entities/` — Database models
- `Data/` — EF Core context and mappings
- `Migrations/` — Database schema changes
- `Tests/` — Automated tests
- `.github/workflows/` — CI workflow
