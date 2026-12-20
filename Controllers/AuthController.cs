using dotnet_login_project.Entities;
using dotnet_login_project.Models;
using dotnet_login_project.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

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
                return BadRequest("Username already exist.");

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

        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public IActionResult AdminOnly()
        {
            return Ok("you are authorized!");
        }

        [Authorize(Roles = "Admin,Viewer")]
        [HttpGet]
        public IActionResult normalEndpoint()
        {
            return Ok("you are authorized!");
        }
    }
}
