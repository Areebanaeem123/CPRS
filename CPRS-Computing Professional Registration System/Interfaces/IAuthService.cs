using CPRS_Computing_Professional_Registration_System.DTOs.Auth;

namespace CPRS_Computing_Professional_Registration_System.Interfaces;

public sealed record AuthResult(bool Success, string Message, AuthResponse? Response = null, string? ErrorCode = null);

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<bool> ConfirmEmailAsync(string userId, string code, CancellationToken cancellationToken);
    Task<AuthResult> ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken);
    Task<AuthResult> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
    Task<AuthResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task<AuthResponse?> GetCurrentUserAsync(CancellationToken cancellationToken);
    Task LogoutAsync();
}
