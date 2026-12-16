namespace Courseway.Api.Infrastructure;

public interface IEmailSender
{
    Task SendVerificationAsync(string email, string name, string verificationUrl, CancellationToken cancellationToken);
    Task SendPasswordResetAsync(string email, string name, string resetUrl, CancellationToken cancellationToken);
}
