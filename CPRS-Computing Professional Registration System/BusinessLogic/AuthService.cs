using CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;
using CPRS_Computing_Professional_Registration_System.DTOs.Auth;
using CPRS_Computing_Professional_Registration_System.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CPRS_Computing_Professional_Registration_System.BusinessLogic;

public sealed class AuthService(Account account, IAccountRepository repository, IPasswordHasher<ApplicationUser> passwordHasher) : IAuthService
{
    public async Task<(bool Success, string Message, AuthResponse? Response)> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var validationError = await account.ValidateRegistrationAsync(request, cancellationToken);
        if (validationError is not null) return (false, validationError, null);

        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            PhoneNumber = request.MobileNumber.Trim(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            SecurityStamp = Guid.NewGuid().ToString(),
            RegistrationDate = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        await repository.CreateUserAsync(user, cancellationToken);

        return (true,
            "Account created successfully. Complete your membership application to add your date of birth and applicant profile.",
            new AuthResponse(request.Name.Trim(), email, request.MobileNumber.Trim(), "Account created successfully."));
    }

    public async Task<(bool Success, string Message, AuthResponse? Response)> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = await repository.FindByEmailAsync(email.ToUpperInvariant(), cancellationToken);
        if (user is null) return (false, "The email or password is incorrect.", null);

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed) return (false, "The email or password is incorrect.", null);

        return (true, "Signed in successfully.", new AuthResponse(user.FirstName ?? string.Empty, user.Email, user.PhoneNumber ?? string.Empty, "Signed in successfully."));
    }
}
