using CPRS_Computing_Professional_Registration_System.DTOs.Auth;
using CPRS_Computing_Professional_Registration_System.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CPRS_Computing_Professional_Registration_System.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);
        if (!result.Success) return Conflict(new { message = result.Message });
        return Ok(result.Response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        if (!result.Success) return Unauthorized(new { message = result.Message });
        return Ok(result.Response);
    }
}
