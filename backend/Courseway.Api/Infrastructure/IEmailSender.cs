namespace Courseway.Api.Infrastructure;

public interface IEmailSender
{
    Task SendVerificationAsync(string email, string name, string verificationUrl, CancellationToken cancellationToken);
}
