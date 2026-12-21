namespace CPRS_Computing_Professional_Registration_System.Interfaces;

public interface IEmailSender
{
    Task SendEmailAsync(string email, string subject, string message, string? bcc = null);
}
