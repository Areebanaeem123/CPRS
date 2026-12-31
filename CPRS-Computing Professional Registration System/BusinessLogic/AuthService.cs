using System.Security.Cryptography;
using System.Text;
using CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;
using CPRS_Computing_Professional_Registration_System.DTOs.Auth;
using CPRS_Computing_Professional_Registration_System.Extensions;
using CPRS_Computing_Professional_Registration_System.Interfaces;
using CPRS_Data_Access_Layer.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Session;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Distributed;

namespace CPRS_Computing_Professional_Registration_System.BusinessLogic;

public sealed class AuthService(
    Account account,
    IAccountRepository repository,
    IPasswordHasher<ApplicationUser> passwordHasher,
    IEmailSender emailSender,
    IHttpContextAccessor httpContextAccessor,
    IWebHostEnvironment environment,
    IConfiguration configuration,
    IDataProtectionProvider dataProtectionProvider,
    IDistributedCache distributedCache,
    ILogger<AuthService> logger) : IAuthService
{
    private const int ConfirmationTokenLifetimeHours = 3;
    private const string SessionUserIdKey = "CPRS.UserId";
    private const string SessionAppSubmittedKey = "app";
    private const string SessionCookieName = ".CPRS.Session";
    public const string EmailNotVerifiedCode = "EMAIL_NOT_VERIFIED";

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var validationError = await account.ValidateRegistrationAsync(request, cancellationToken);
        if (validationError is not null) return new AuthResult(false, validationError);

        var email = request.Email.Trim();
        var fullName = request.Name.Trim();
        var confirmationToken = GenerateSecureToken();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            FirstName = fullName,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = false,
            EmailVerificationCode = confirmationToken,
            EmailVerificationCodeExpiresAt = DateTime.UtcNow.AddHours(ConfirmationTokenLifetimeHours),
            PhoneNumber = request.MobileNumber.Trim(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            SecurityStamp = Guid.NewGuid().ToString(),
            RegistrationDate = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        var person = new Person
        {
            Name = fullName,
            FatherName = request.FatherName.Trim(),
            Cnic = request.IsPakistani ? request.Cnic?.Trim() : null,
            PassportNumber = request.IsPakistani ? null : request.PassportNumber?.Trim(),
            Dob = DateTime.MinValue,
            Email = email,
            Nationality = request.NationalityId?.ToString(),
            PhoneNumber = request.MobileNumber.Trim(),
            IsPakistani = request.IsPakistani,
            LoginId = user.Id
        };
        await repository.CreateUserAsync(user, person, cancellationToken);

        var callbackUrl = BuildConfirmEmailUrl(user.Id, confirmationToken);
        await SendConfirmationEmailAsync(email, callbackUrl, cancellationToken);
        logger.LogInformation("Applicant account created. Email confirmation sent.");

        return new AuthResult(true,
            "Your account has been created. Check your email and confirm your address before signing in.");
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = await repository.FindByEmailAsync(email.ToUpperInvariant(), cancellationToken);
        if (user is null) return new AuthResult(false, "The email or password is incorrect.");

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return new AuthResult(false, "The email or password is incorrect.");

        if (!user.EmailConfirmed)
        {
            return new AuthResult(
                false,
                "Confirm your email address before signing in.",
                ErrorCode: EmailNotVerifiedCode);
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var rehashed = passwordHasher.HashPassword(user, request.Password);
            await repository.UpdatePasswordHashAsync(user.Id, rehashed, cancellationToken);
            user.PasswordHash = rehashed;
        }

        await repository.UpdateLastLoginAsync(user.Id, DateTime.UtcNow, cancellationToken);

        var session = httpContextAccessor.HttpContext?.Session;
        if (session is not null)
        {
            session.SetString(SessionUserIdKey, user.Id);
            session.SetString(SessionAppSubmittedKey, "false");
        }

        return new AuthResult(true, "Signed in successfully.",
            new AuthResponse(
                ResolveDisplayName(user),
                user.Email,
                user.PhoneNumber ?? string.Empty,
                "Signed in successfully."));
    }

    public async Task<bool> ConfirmEmailAsync(string userId, string code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code)) return false;

        var user = await repository.FindByIdAsync(userId, cancellationToken);
        if (user is null) return false;
        if (user.EmailConfirmed) return true;

        if (string.IsNullOrWhiteSpace(user.EmailVerificationCode) || user.EmailVerificationCodeExpiresAt is null)
            return false;
        if (user.EmailVerificationCodeExpiresAt < DateTime.UtcNow)
            return false;

        var submittedBytes = Encoding.UTF8.GetBytes(code);
        var expectedBytes = Encoding.UTF8.GetBytes(user.EmailVerificationCode);
        if (submittedBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(submittedBytes, expectedBytes))
        {
            return false;
        }

        await repository.ConfirmEmailAsync(user.Id, cancellationToken);
        return true;
    }

    public async Task<AuthResult> ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = await repository.FindByEmailAsync(email.ToUpperInvariant(), cancellationToken);
        if (user is null || user.EmailConfirmed)
        {
            return new AuthResult(true, "If an unconfirmed account exists for this email, a new confirmation email has been sent.");
        }

        var confirmationToken = GenerateSecureToken();
        await repository.SaveEmailVerificationCodeAsync(
            user.Id,
            confirmationToken,
            DateTime.UtcNow.AddHours(ConfirmationTokenLifetimeHours),
            cancellationToken);

        var callbackUrl = BuildConfirmEmailUrl(user.Id, confirmationToken);
        await SendConfirmationEmailAsync(email, callbackUrl, cancellationToken);
        logger.LogInformation("Confirmation email resent.");

        return new AuthResult(true, "A new confirmation email has been sent to your email address.");
    }

    public async Task<AuthResult> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = await repository.FindByEmailAsync(email.ToUpperInvariant(), cancellationToken);
        if (user is null || !user.EmailConfirmed)
        {
            // Don't reveal that the user does not exist or is not confirmed
            return new AuthResult(true, "Please check your email to reset your password.");
        }

        var resetToken = GenerateSecureToken();
        await repository.SavePasswordResetTokenAsync(
            user.Id,
            resetToken,
            DateTime.UtcNow.AddHours(ConfirmationTokenLifetimeHours),
            cancellationToken);

        var frontendOrigin = (configuration["Frontend:Origin"] ?? "http://localhost:3000").TrimEnd('/');
        var callbackUrl = $"{frontendOrigin}/?resetPasswordToken={Uri.EscapeDataString(resetToken)}";
        const string hecLogo = "https://nceac.org.pk/img/HEC%20Clean.png";
        const string nceacLogo = "https://nceac.org.pk/img/NCEAC%20Clean.png";

        var webRootPath = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var templatePath = Path.Combine(
            webRootPath,
            "Templates",
            "EmailTemplate",
            "ResetPasswordEmailTemplete.html");
        var template = await File.ReadAllTextAsync(templatePath, cancellationToken);
        var messageBody = string.Format(template, callbackUrl, hecLogo, nceacLogo);

        await emailSender.SendEmailAsync(email, "Reset Password", messageBody);
        logger.LogInformation("Password reset email sent.");

        return new AuthResult(true, "Please check your email to reset your password.");
    }

    public async Task<AuthResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = await repository.FindByEmailAsync(email.ToUpperInvariant(), cancellationToken);
        if (user is null)
        {
            // Don't reveal that the user does not exist
            return new AuthResult(true, "Your password has been reset. Please sign in.");
        }

        if (string.IsNullOrWhiteSpace(user.PasswordResetToken) ||
            user.PasswordResetTokenExpiresAt is null ||
            user.PasswordResetTokenExpiresAt < DateTime.UtcNow)
        {
            return new AuthResult(false, "Invalid or expired password reset link. Please request a new one.");
        }

        var submittedBytes = Encoding.UTF8.GetBytes(request.Code.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(user.PasswordResetToken);
        if (submittedBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(submittedBytes, expectedBytes))
        {
            return new AuthResult(false, "Invalid or expired password reset link. Please request a new one.");
        }

        var passwordHash = passwordHasher.HashPassword(user, request.Password);
        await repository.ResetPasswordAsync(user.Id, passwordHash, cancellationToken);
        logger.LogInformation("Password reset completed.");

        return new AuthResult(true, "Your password has been reset. Please sign in with your new password.");
    }

    private async Task SendConfirmationEmailAsync(string email, string callbackUrl, CancellationToken cancellationToken)
    {
        var webRootPath = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var templatePath = Path.Combine(
            webRootPath,
            "Templates",
            "EmailTemplate",
            "ConfirmationEmailTemplate.html");
        var template = await File.ReadAllTextAsync(templatePath, cancellationToken);
        var messageBody = string.Format(template, callbackUrl);

        await emailSender.SendEmailConfirmationAsync(email, messageBody);
    }

    private string BuildConfirmEmailUrl(string userId, string token)
    {
        var request = httpContextAccessor.HttpContext?.Request;
        var baseUrl = request is not null
            ? $"{request.Scheme}://{request.Host}"
            : (configuration["Backend:BaseUrl"] ?? "http://localhost:5185").TrimEnd('/');

        return $"{baseUrl}/api/auth/confirm-email?userId={Uri.EscapeDataString(userId)}&code={Uri.EscapeDataString(token)}";
    }

    public async Task<AuthResponse?> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var session = httpContextAccessor.HttpContext?.Session;
        var userId = session?.GetString(SessionUserIdKey);
        if (string.IsNullOrWhiteSpace(userId)) return null;

        var user = await repository.FindByIdAsync(userId, cancellationToken);
        if (user is null || !user.EmailConfirmed) return null;

        return new AuthResponse(
            ResolveDisplayName(user),
            user.Email,
            user.PhoneNumber ?? string.Empty,
            "Signed in successfully.");
    }

    public async Task LogoutAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null) return;

        // Remove the session entry from Redis/Memurai immediately.
        if (httpContext.Request.Cookies.TryGetValue(SessionCookieName, out var cookieValue) &&
            !string.IsNullOrWhiteSpace(cookieValue))
        {
            try
            {
                var protector = dataProtectionProvider.CreateProtector(nameof(SessionMiddleware));
                var protectedData = WebEncoders.Base64UrlDecode(cookieValue);
                var userData = protector.Unprotect(protectedData);
                var cacheKey = Encoding.UTF8.GetString(userData);
                await distributedCache.RemoveAsync(cacheKey);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not remove the session entry from Redis during logout.");
            }
        }

        // Expire the session cookie in the browser.
        httpContext.Response.Cookies.Delete(SessionCookieName, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = httpContext.Request.IsHttps,
            Path = "/"
        });
    }

    private static string ResolveDisplayName(ApplicationUser user)
    {
        if (!string.IsNullOrWhiteSpace(user.FirstName)) return user.FirstName.Trim();
        if (!string.IsNullOrWhiteSpace(user.PersonName)) return user.PersonName.Trim();
        if (!string.IsNullOrWhiteSpace(user.UserName)) return user.UserName;
        return user.Email;
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
