using CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;

namespace CPRS_Computing_Professional_Registration_System.Interfaces;
public interface IAccountRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<bool> PhoneExistsAsync(string phoneNumber, CancellationToken cancellationToken);
    Task<bool> CnicExistsAsync(string cnic, CancellationToken cancellationToken);
    Task<bool> PassportExistsAsync(string passportNumber, CancellationToken cancellationToken);
    Task CreateUserAsync(ApplicationUser user, CPRS_Data_Access_Layer.Models.Person person, CancellationToken cancellationToken);
    Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken);
    Task SaveEmailVerificationCodeAsync(string userId, string code, DateTime expiresAt, CancellationToken cancellationToken);
    Task ConfirmEmailAsync(string userId, CancellationToken cancellationToken);
    Task UpdateLastLoginAsync(string userId, DateTime loginDate, CancellationToken cancellationToken);
    Task UpdatePasswordHashAsync(string userId, string passwordHash, CancellationToken cancellationToken);
    Task SavePasswordResetTokenAsync(string userId, string token, DateTime expiresAt, CancellationToken cancellationToken);
    Task ResetPasswordAsync(string userId, string passwordHash, CancellationToken cancellationToken);
}
