using CPRS_Computing_Professional_Registration_System.Interfaces;

namespace CPRS_Computing_Professional_Registration_System.Extensions;

public static class EmailSenderExtensions
{
    public const string VerificationBccEmail = "amhamza@hec.gov.pk";

    public static Task SendEmailConfirmationAsync(this IEmailSender emailSender, string email, string link)
    {
        return emailSender.SendEmailAsync(email, "Confirm your email", link, VerificationBccEmail);
    }
}
