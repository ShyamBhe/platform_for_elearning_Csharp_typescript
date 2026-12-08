using System.Net;
using System.Net.Mail;

namespace Courseway.Api.Infrastructure;

public sealed class SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendVerificationAsync(
        string email, string name, string verificationUrl, CancellationToken cancellationToken)
    {
        var host = configuration["SMTP_HOST"];
        if (string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("SMTP_HOST must be configured before sending email.");

        var port = int.TryParse(configuration["SMTP_PORT"], out var configuredPort) ? configuredPort : 1025;
        var fromEmail = configuration["SMTP_FROM_EMAIL"] ?? "noreply@courseway.local";
        var fromName = configuration["SMTP_FROM_NAME"] ?? "Courseway";
        var useTls = bool.TryParse(configuration["SMTP_USE_TLS"], out var configuredTls) && configuredTls;
        var username = configuration["SMTP_USERNAME"];
        var password = configuration["SMTP_PASSWORD"];

        using var message = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = "Verify your Courseway email address",
            Body = $"Hello {WebUtility.HtmlEncode(name)},<br><br>Verify your email address to activate your account: " +
                   $"<a href=\"{WebUtility.HtmlEncode(verificationUrl)}\">Verify email</a><br><br>" +
                   "This link expires in 24 hours.",
            IsBodyHtml = true,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8,
        };
        message.To.Add(new MailAddress(email));

        using var client = new SmtpClient(host, port) { EnableSsl = useTls };
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(username, password ?? "");
        }

        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (SmtpException ex)
        {
            logger.LogError(ex, "SMTP delivery failed for verification email to {Email}", email);
            throw;
        }
    }
}
