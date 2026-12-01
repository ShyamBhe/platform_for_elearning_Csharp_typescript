namespace Courseway.Api.Infrastructure;

/// <summary>
/// Reads application settings supplied by the Docker Compose environment.
/// </summary>
public sealed record AppSettings(
    string DatabaseUrl,
    string SecretKey,
    int AccessTokenMinutes,
    string[] CorsOrigins,
    string FirstAdminEmail,
    string FirstAdminPassword,
    string PublicAppUrl,
    string? SmtpHost,
    int SmtpPort,
    string? SmtpUsername,
    string? SmtpPassword,
    string? SmtpFromEmail,
    string SmtpFromName,
    bool SmtpUseTls,
    int LoginAttemptsPerMinute)
{
    public static AppSettings From(IConfiguration c)
    {
        var secret = c["SECRET_KEY"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            throw new InvalidOperationException(
                "SECRET_KEY must be set and at least 32 characters long. Generate one with: openssl rand -hex 32");

        return new AppSettings(
            c["DATABASE_URL"] ?? "postgresql+psycopg://lms:lms@localhost:5432/lms",
            secret,
            int.TryParse(c["ACCESS_TOKEN_MINUTES"], out var minutes) ? minutes : 60 * 8,
            (c["CORS_ORIGINS"] ?? "http://localhost:5173")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            c["FIRST_ADMIN_EMAIL"] ?? "admin@example.com",
            c["FIRST_ADMIN_PASSWORD"] ?? "ChangeMe123!",
            (c["PUBLIC_APP_URL"] ?? "http://localhost:8080").TrimEnd('/'),
            c["SMTP_HOST"],
            int.TryParse(c["SMTP_PORT"], out var smtpPort) ? smtpPort : 587,
            c["SMTP_USERNAME"],
            c["SMTP_PASSWORD"],
            c["SMTP_FROM_EMAIL"],
            c["SMTP_FROM_NAME"] ?? "Courseway",
            !bool.TryParse(c["SMTP_USE_TLS"], out var useTls) || useTls,
            int.TryParse(c["AUTH_LOGIN_LIMIT_PER_MINUTE"], out var loginLimit) ? Math.Clamp(loginLimit, 1, 100) : 5);
    }
}
