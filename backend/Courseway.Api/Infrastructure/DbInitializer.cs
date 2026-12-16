using Courseway.Api.Data;
using Courseway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Infrastructure;

public static class DbInitializer
{
    private static async Task EnsureAccountTokenColumnsAsync(AppDbContext db)
    {
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE users ADD COLUMN IF NOT EXISTS is_email_verified boolean NOT NULL DEFAULT TRUE;
                ALTER TABLE users ADD COLUMN IF NOT EXISTS verification_token_hash character varying(64);
                ALTER TABLE users ADD COLUMN IF NOT EXISTS verification_token_expires_at timestamp with time zone;
                ALTER TABLE users ADD COLUMN IF NOT EXISTS password_reset_token_hash character varying(64);
                ALTER TABLE users ADD COLUMN IF NOT EXISTS password_reset_token_expires_at timestamp with time zone;
                """);
            return;
        }

        if (!db.Database.IsSqlite())
            throw new InvalidOperationException($"Account token schema updates are not supported for {db.Database.ProviderName}.");

        var connection = db.Database.GetDbConnection();
        var closeConnection = connection.State != System.Data.ConnectionState.Open;
        if (closeConnection) await connection.OpenAsync();
        try
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info('users')";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) columns.Add(reader.GetString(1));
            }

            var additions = new[]
            {
                ("is_email_verified", "INTEGER NOT NULL DEFAULT 1"),
                ("verification_token_hash", "TEXT NULL"),
                ("verification_token_expires_at", "TEXT NULL"),
                ("password_reset_token_hash", "TEXT NULL"),
                ("password_reset_token_expires_at", "TEXT NULL"),
            };
            foreach (var (name, definition) in additions)
            {
                if (columns.Contains(name)) continue;
                await using var command = connection.CreateCommand();
                command.CommandText = $"ALTER TABLE users ADD COLUMN {name} {definition}";
                await command.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            if (closeConnection) await connection.CloseAsync();
        }
    }

    public static async Task InitializeAsync(AppDbContext db, AppSettings settings, ILogger logger)
    {
        // The database container may need a moment after "healthy": retry a few times.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                // Once you add EF migrations (dotnet ef migrations add InitialCreate) they are applied here.
                // Until then the tables are created from the model, like the first version of the project did.
                if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
                else await db.Database.EnsureCreatedAsync();
                await EnsureAccountTokenColumnsAsync(db);
                break;
            }
            catch (Exception ex) when (attempt < 8)
            {
                logger.LogWarning("Database not ready (attempt {Attempt}): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        if (!await db.Users.AnyAsync(u => u.Role == "admin"))
        {
            db.Users.Add(new AppUser
            {
                Email = settings.FirstAdminEmail.Trim().ToLowerInvariant(),
                HashedPassword = Passwords.Hash(settings.FirstAdminPassword),
                Role = "admin",
            });
            await db.SaveChangesAsync();
        }
    }
}
