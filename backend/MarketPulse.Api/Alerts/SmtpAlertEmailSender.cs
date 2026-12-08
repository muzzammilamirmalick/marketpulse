using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Alerts;

// Sends alert emails through any SMTP server, for example SendGrid or an Outlook account.
public class SmtpAlertEmailSender(IOptions<AlertOptions> options) : IAlertEmailSender
{
    public async Task SendAsync(string toAddress, string subject, string body, CancellationToken cancellationToken = default)
    {
        AlertOptions settings = options.Value;
        using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(settings.SmtpUser, settings.SmtpPassword),
        };
        using var message = new MailMessage(settings.FromAddress, toAddress, subject, body);
        await client.SendMailAsync(message, cancellationToken);
    }
}
