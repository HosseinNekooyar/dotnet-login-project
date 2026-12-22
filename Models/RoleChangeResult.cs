namespace dotnet_login_project.Models;

public enum RoleChangeResult
{
    Success,
    InvalidRole,
    UserNotFound,
    ActorNotAdmin,
    CannotDemoteSelf,
    CannotRemoveLastAdmin,
    ConcurrencyConflict
}