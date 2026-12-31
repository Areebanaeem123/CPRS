using CPRS_Computing_Professional_Registration_System.DTOs.Auth;
using CPRS_Computing_Professional_Registration_System.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CPRS_Computing_Professional_Registration_System.Controllers;
//routes
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, IConfiguration configuration) : ControllerBase
{
    private string FrontendOrigin => (configuration["Frontend:Origin"] ?? "http://localhost:3000").TrimEnd('/');

    [HttpPost("register")]
    public async Task<ActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);
        if (!result.Success) return Conflict(new { message = result.Message });
        return Accepted(new { message = result.Message });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        if (!result.Success)
        {
            if (result.ErrorCode == BusinessLogic.AuthService.EmailNotVerifiedCode)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = result.Message,
                    code = result.ErrorCode
                });
            }

            return Unauthorized(new { message = result.Message });
        }

        return Ok(result.Response);
    }

    [AllowAnonymous]
    [HttpGet("me")]
    public async Task<ActionResult<AuthResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var user = await authService.GetCurrentUserAsync(cancellationToken);
        if (user is null) return Unauthorized();
        return Ok(user);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var origin = Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !string.Equals(origin, FrontendOrigin, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        await authService.LogoutAsync();
        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        string? userId,
        string? code,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code))
        {
            return Redirect($"{FrontendOrigin}/?emailConfirmation=failed");
        }

        var confirmed = await authService.ConfirmEmailAsync(userId, code, cancellationToken);
        var status = confirmed ? "success" : "failed";
        return Redirect($"{FrontendOrigin}/?emailConfirmation={status}");
    }

    [HttpPost("resend-verification")]
    public async Task<ActionResult> ResendVerification(ResendVerificationRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.ResendVerificationAsync(request, cancellationToken);
        if (!result.Success) return BadRequest(new { message = result.Message });
        return Ok(new { message = result.Message });
    }

    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.ForgotPasswordAsync(request, cancellationToken);
        if (!result.Success) return BadRequest(new { message = result.Message });
        return Ok(new { message = result.Message });
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.ResetPasswordAsync(request, cancellationToken);
        if (!result.Success) return BadRequest(new { message = result.Message });
        return Ok(new { message = result.Message });
    }
}
