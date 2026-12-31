using System.Net;
using System.Net.Mail;
using CPRS_Computing_Professional_Registration_System.Interfaces;

namespace CPRS_Computing_Professional_Registration_System.BusinessLogic;

// This class is used by the application to send email for account confirmation and password reset.
public class EmailSender : IEmailSender
{
    // Our private configuration variables
    private readonly string host;
    private readonly int port;
    private readonly bool enableSSL;
    private readonly string userName;
    private readonly string password;

    // Get our parameterized configuration
    public EmailSender(string host, int port, bool enableSSL, string userName, string password)
    {
        this.host = host;
        this.port = port;
        this.enableSSL = enableSSL;
        this.userName = userName;
        this.password = password;
    }

    // Use our configuration to send the email by using SmtpClient
    public Task SendEmailAsync(string email, string subject, string htmlMessage, string? bcc = null)
    {
        var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSSL
        };
        // Only authenticate when credentials are configured (e.g. local dev SMTP catcher needs none).
        if (!string.IsNullOrWhiteSpace(userName))
        {
            client.Credentials = new NetworkCredential(userName, password);
        }
        var senderAddress = string.IsNullOrWhiteSpace(userName) ? "noreply@cprs.local" : userName;
        var mailMessage = new MailMessage(senderAddress, email, subject, htmlMessage) { IsBodyHtml = true };
        if (!string.IsNullOrWhiteSpace(bcc))
        {
            mailMessage.Bcc.Add(bcc);
        }
        return client.SendMailAsync(mailMessage);
    }
}
