using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using EskaManagementSystem.Entities.DTOs.Password;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        var result = await _authService.LoginAsync(request);

        if (result is null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        if (result.RequiresPasswordChange)
        {
            return Ok(result);
        }

        return Ok(result);
    }
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
    ChangePasswordRequestDto request)
    {
        var result = await _authService.ChangePasswordAsync(request);

        if (!result)
        {
            return BadRequest(new
            {
                message = "Unable to change password. Please check your current password."
            });
        }

        return Ok(new
        {
            message = "Password changed successfully."
        });
    }
}
