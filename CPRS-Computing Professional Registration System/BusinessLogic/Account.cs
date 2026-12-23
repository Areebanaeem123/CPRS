using System.Text.RegularExpressions;
using CPRS_Computing_Professional_Registration_System.DTOs.Auth;
using CPRS_Computing_Professional_Registration_System.Interfaces;

namespace CPRS_Computing_Professional_Registration_System.BusinessLogic;
//buissness logic layer for account registration and validation
public sealed class Account(IAccountRepository repository)
{
    // TODO: Define CPRS account business rules, such as applicant-type requirements and registration validation.
    // Keep these rules independent of HTTP handling and direct database access.

    public async Task<string?> ValidateRegistrationAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!request.AcceptedDisclaimer) return "You must accept the applicant disclaimer.";

        if (request.IsPakistani)
        {
            if (!Regex.IsMatch(request.Cnic ?? string.Empty, "^[0-9]{5}-[0-9]{7}-[0-9]$"))
                return "Enter a valid CNIC in 00000-0000000-0 format.";
            if (await repository.CnicExistsAsync(request.Cnic!, cancellationToken)) return "CNIC already exists.";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.PassportNumber)) return "Passport number is required.";
            if (await repository.PassportExistsAsync(request.PassportNumber.Trim(), cancellationToken)) return "Passport number already exists.";
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await repository.EmailExistsAsync(normalizedEmail, cancellationToken)) return "Email already exists.";
        if (await repository.PhoneExistsAsync(request.MobileNumber.Trim(), cancellationToken)) return "Mobile number already exists.";
        return null;
    }
}
