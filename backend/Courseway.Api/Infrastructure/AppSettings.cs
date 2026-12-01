namespace Courseway.Api.Infrastructure;

/// <summary>
/// Reads the same environment variable names the Docker Compose files already use
/// (DATABASE_URL, SECRET_KEY, CORS_ORIGINS, FIRST_ADMIN_EMAIL, FIRST_ADMIN_PASSWORD).
/// </summary>
public sealed record AppSettings(
    string DatabaseUrl,
    string SecretKey,
    int AccessTokenMinutes,
    string[] CorsOrigins,
    string FirstAdminEmail,
    string FirstAdminPassword)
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
            c["FIRST_ADMIN_PASSWORD"] ?? "ChangeMe123!");
    }
}
