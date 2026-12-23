using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using dotnet_login_project.Models;

namespace dotnet_login_project.Services
{
    public interface IAuthService
    {
        Task<UserResponseDto?> RegisterAsync(UserRegisterDto request);
        Task<TokenResponseDto?> LoginAsync(UserLoginDto request);
        Task<TokenResponseDto?> RefreshtokenAsync(RefreshTokenRequestDto request); 
        Task<bool> LogoutAsync(RefreshTokenRequestDto request);
        Task<RoleChangeResult> ChangeUserRoleAsync(Guid actingUserId,Guid targetUserId,string role);
    }
}