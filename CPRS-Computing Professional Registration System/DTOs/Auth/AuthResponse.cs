namespace CPRS_Computing_Professional_Registration_System.DTOs.Auth;

public sealed record AuthResponse(string Name, string Email, string PhoneNumber, string Message);
