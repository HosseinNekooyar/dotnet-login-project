using dotnet_login_project.Dtos.Requests;
using dotnet_login_project.Dtos.Responses;
using dotnet_login_project.Entities;
using dotnet_login_project.Models;
using dotnet_login_project.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using dotnet_login_project.Authorization;
using System.Security.Claims;

namespace dotnet_login_project
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        [EnableRateLimiting("RegisterPolicy")]
        [HttpPost("register")]
        public async Task<ActionResult<UserResponseDto>> Register(UserRegisterDto request)
        {
            var user = await authService.RegisterAsync(request);

            if (user is null)
                return Conflict("Username is already taken.");

            return Ok(user);   
        }
        

        [EnableRateLimiting("LoginPolicy")]
        [HttpPost("login")]
        public async Task<ActionResult<TokenResponseDto>> Login(UserLoginDto request)
        {
            var result = await authService.LoginAsync(request);
            
            if (result is null)
                return BadRequest("Username or password is wrong.");  

            return Ok(result);
        }


        [EnableRateLimiting("TokenPolicy")]
        [HttpPost("refresh-token")]
        public async Task<ActionResult<TokenResponseDto>> RefreshToken(RefreshTokenRequestDto request)
        {
            var result = await authService.RefreshtokenAsync(request);
            if (result is null || result.AccessToken is null || result.RefreshToken is null)
                return Unauthorized("Invalid refresh token.");
            
            return Ok(result);
        }


        [EnableRateLimiting("TokenPolicy")]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshTokenRequestDto request)
        {
            var result = await authService.LogoutAsync(request);

            if (!result)
                return Unauthorized(new { message = "Invalid refresh token." });

            return NoContent();
        }


        [Authorize(Roles = "Admin,admin")]
        [HttpGet("admin")]
        public IActionResult AdminOnly()
        {
            return Ok("you are authorized!");
        }


        [Authorize(Roles = "Admin,Viewer,admin,viewer")]
        [HttpGet]
        public IActionResult NormalEndpoint()
        {
            return Ok("You are authorized!");
        }


        [Authorize(Roles = "Admin,Publisher,admin,publisher")]
        [HttpGet("publisher")]
        public IActionResult PublisherOnly()
        {
            return Ok("You can publish content!");
        }


        [Authorize(Roles = AppRoles.Admin + ",admin")]
        [HttpPut("users/{userId:guid}/role")]
        public async Task<IActionResult> ChangeUserRole(Guid userId,ChangeUserRoleDto request)
        {
            var userIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (!Guid.TryParse(userIdClaim, out var actingUserId))
                return Unauthorized();

            var result = await authService.ChangeUserRoleAsync(
                actingUserId,
                userId,
                request.Role
            );

            return result switch
            {
                RoleChangeResult.Success =>
                    NoContent(),

                RoleChangeResult.InvalidRole =>
                    BadRequest("Invalid role. Allowed roles: Admin, Viewer, Publisher."),

                RoleChangeResult.UserNotFound =>
                    NotFound("Target user not found."),

                RoleChangeResult.ActorNotAdmin =>
                    Forbid(),

                RoleChangeResult.CannotDemoteSelf =>
                    Conflict("You cannot demote your own Admin account."),

                RoleChangeResult.CannotRemoveLastAdmin =>
                    Conflict("You cannot remove the last remaining Admin."),

                RoleChangeResult.ConcurrencyConflict =>
                    Conflict("The user was modified by another request. Try again."),

                _ => StatusCode(500)
            };
        }
    }
}
