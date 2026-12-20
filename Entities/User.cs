using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using dotnet_login_project.Authorization;

namespace dotnet_login_project.Entities
{
    [Index(nameof(Username), IsUnique = true)]
    public class User
    {
        public Guid Id { get; set; }
        public string Username {get; set;} = string.Empty;
        public string PasswordHash {get; set;} = string.Empty;  
        public string Role { get; set; } = AppRoles.Viewer;

        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }

        public int FailedAttempts { get; set; }     
        public bool IsPermanentlyBanned { get; set; }
        
        public DateTime? LockoutEnd { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }
}