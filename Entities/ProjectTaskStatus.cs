using System.Text.Json.Serialization;

namespace dotnet_login_project.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectTaskStatus>))]
public enum ProjectTaskStatus
{
    ToDo,
    InProgress,
    Done
}
