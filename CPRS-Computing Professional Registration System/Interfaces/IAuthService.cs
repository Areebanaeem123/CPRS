using CPRS_Computing_Professional_Registration_System.DTOs.Auth;

namespace CPRS_Computing_Professional_Registration_System.Interfaces;

public interface IAuthService
{
    Task<(bool Success, string Message, AuthResponse? Response)> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<(bool Success, string Message, AuthResponse? Response)> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}
