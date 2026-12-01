using System.Net;
using System.Net.Mail;

namespace Courseway.Api.Infrastructure;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string recipient, string subject, string body);
}

public sealed class SmtpEmailSender(AppSettings settings) : IEmailSender
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(settings.SmtpHost) &&
        !string.IsNullOrWhiteSpace(settings.SmtpFromEmail);

    public async Task SendAsync(string recipient, string subject, string body)
    {
        if (!IsConfigured)
            throw new ApiException(503, "Email delivery is not configured. Contact the site administrator.");

        using var message = new MailMessage
        {
            From = new MailAddress(settings.SmtpFromEmail!, settings.SmtpFromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false,
        };
        message.To.Add(recipient);

        using var client = new SmtpClient(settings.SmtpHost!, settings.SmtpPort)
        {
            EnableSsl = settings.SmtpUseTls,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000,
        };

        if (!string.IsNullOrWhiteSpace(settings.SmtpUsername))
            client.Credentials = new NetworkCredential(settings.SmtpUsername, settings.SmtpPassword);

        await client.SendMailAsync(message);
    }
}
