namespace dotnet_login_project.Entities
{
    public class User
    {
        public Guid Id { get; set; }
        public string Username {get; set;} = string.Empty;
        public string PasswordHash {get; set;} = string.Empty;  
        public string Role {get; set;} = "viewer";

        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }

        public int FailedAttempts { get; set; }     
        public bool IsPermanentlyBanned { get; set; }
        
        public DateTime? LockoutEnd { get; set; }
    }
}