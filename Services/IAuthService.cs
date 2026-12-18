using dotnet_login_project.Entities;
using dotnet_login_project.Models;

namespace dotnet_login_project.Services
{
    public interface IAuthService
    {
        Task<UserResponseDto?> RegisterAsync(UserDto request);
        Task<TokenResponseDto?> LoginAsync(UserDto request);
        Task<TokenResponseDto?> RefreshtokenAsync(RefreshTokenRequestDto request); 
    }
}