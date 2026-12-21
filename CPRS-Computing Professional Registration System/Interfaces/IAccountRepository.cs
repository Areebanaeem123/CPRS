using CPRS_Computing_Professional_Registration_System.DataBase_Access_Layer;

namespace CPRS_Computing_Professional_Registration_System.Interfaces;

public interface IAccountRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<bool> PhoneExistsAsync(string phoneNumber, CancellationToken cancellationToken);
    Task<bool> CnicExistsAsync(string cnic, CancellationToken cancellationToken);
    Task<bool> PassportExistsAsync(string passportNumber, CancellationToken cancellationToken);
    Task CreateUserAsync(ApplicationUser user, CancellationToken cancellationToken);
    Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
}
