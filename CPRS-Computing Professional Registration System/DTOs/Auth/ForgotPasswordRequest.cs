using System.ComponentModel.DataAnnotations;

namespace CPRS_Computing_Professional_Registration_System.DTOs.Auth;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}
