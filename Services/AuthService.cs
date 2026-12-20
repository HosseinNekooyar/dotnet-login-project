using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using dotnet_login_project.Authorization;
using dotnet_login_project.Data;
using dotnet_login_project.Entities;
using dotnet_login_project.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace dotnet_login_project.Services
{
  public class AuthService(UserDbContext context, IConfiguration configuration) : IAuthService
  {
    public async Task<TokenResponseDto?> LoginAsync(UserLoginDto request)
    {
      var user = await context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
      if (user is null || user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow || user.IsPermanentlyBanned)
      {
        return null;
      }

      if (new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
      {
        user.FailedAttempts += 1;
        if (user.FailedAttempts >= 3)
          user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);

        await context.SaveChangesAsync();
        return null;
      }

      user.FailedAttempts = 0;
      user.LockoutEnd = null;
      await context.SaveChangesAsync();

      return await CreateTokenResponse(user);
    }

    private async Task<TokenResponseDto> CreateTokenResponse(User user)
    {
      return new TokenResponseDto
      {
        AccessToken = CreateToken(user),
        RefreshToken = await GenerateAndSaveRefreshTokenAsync(user)
      };
    }

    public async Task<UserResponseDto?> RegisterAsync(UserRegisterDto request)
    {
        if (await context.Users.AnyAsync(user => user.Username == request.Username))
        {
        return null;
        }
        var user = new User();
        var hashedPassword = new PasswordHasher<User>().HashPassword(user, request.Password);
        user.Username = request.Username;
        user.PasswordHash = hashedPassword;
        var userResponse = new UserResponseDto();
        userResponse.Username = user.Username;
        context.Users.Add(user);

        await context.SaveChangesAsync();

      return userResponse;
    }

    public async Task<TokenResponseDto?> RefreshtokenAsync(RefreshTokenRequestDto request)
    {
        var user = await ValidateRefreshTokenAsync(request.UserId, request.RefreshToken);

        if (user is null)
            return null;

        try
        {
            return await CreateTokenResponse(user);
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }

    }

    private async Task<User?> ValidateRefreshTokenAsync(Guid userId, string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var user = await context.Users.FindAsync(userId);

        if (user is null ||
            user.IsPermanentlyBanned ||
            !user.RefreshTokenExpiryTime.HasValue ||
            user.RefreshTokenExpiryTime.Value <= DateTime.UtcNow ||
            user.RefreshToken != HashRefreshToken(refreshToken))
        {
            return null;
        }

        return user;
    }

    private string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    private string HashRefreshToken(string token)
    {
        byte[] tokenBytes = Encoding.UTF8.GetBytes(token);

        byte[] hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToBase64String(hashBytes);
    }

    private async Task<string> GenerateAndSaveRefreshTokenAsync(User user)
    {
        var refreshToken = GenerateRefreshToken();
        user.RefreshToken = HashRefreshToken(refreshToken);
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
        await context.SaveChangesAsync();
        return refreshToken;
    }

    private string CreateToken(User user)
    {
        var Claims = new List<Claim>
        {
          new Claim(ClaimTypes.Name, user.Username),  
          new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), 
          new Claim(ClaimTypes.Role, user.Role.Trim().ToUpperInvariant() switch
            {
            "ADMIN" => AppRoles.Admin,
            "VIEWER" => AppRoles.Viewer,
            "PUBLISHER" => AppRoles.Publisher,
            _ => throw new InvalidOperationException("Invalid user role.")
            }) 
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration.GetValue<string>("AppSettings:Token")!));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: configuration.GetValue<string>("AppSettings:Issuer"),
            audience: configuration.GetValue<string>("AppSettings:Audience"),
            claims: Claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }

    public async Task<bool> LogoutAsync(RefreshTokenRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return false;

        var hashedToken = HashRefreshToken(request.RefreshToken);

        var affectedRows = await context.Users
            .Where(u =>
                u.Id == request.UserId &&
                u.RefreshToken == hashedToken)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.RefreshToken, (string?)null)
                .SetProperty(u => u.RefreshTokenExpiryTime, (DateTime?)null));

        return affectedRows == 1;
    }

    public async Task<bool> ChangeUserRoleAsync(Guid userId, string role)
    {
        if (!AppRoles.IsValid(role))
            return false;

        var user = await context.Users
            .SingleOrDefaultAsync(u => u.Id == userId);

        if (user is null)
            return false;

        user.Role = role;

        // Revoke the user's existing refresh token.
        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;

        await context.SaveChangesAsync();

        return true;
    }
  }  
}