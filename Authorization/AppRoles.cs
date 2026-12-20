namespace dotnet_login_project.Authorization;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Viewer = "Viewer";
    public const string Publisher = "Publisher";

    public static bool IsValid(string? role)
    {
        return role is Admin or Viewer or Publisher;
    }
}