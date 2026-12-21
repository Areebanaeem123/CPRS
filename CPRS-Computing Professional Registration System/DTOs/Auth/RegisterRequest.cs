using System.ComponentModel.DataAnnotations;

namespace CPRS_Computing_Professional_Registration_System.DTOs.Auth;

public sealed class RegisterRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string FatherName { get; init; } = string.Empty;

    [Required, StringLength(30)]
    public string MobileNumber { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(64)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; init; } = string.Empty;

    public bool IsPakistani { get; init; }
    public string? Cnic { get; init; }
    public string? PassportNumber { get; init; }
    public int? NationalityId { get; init; }
    public bool AcceptedDisclaimer { get; init; }
}
