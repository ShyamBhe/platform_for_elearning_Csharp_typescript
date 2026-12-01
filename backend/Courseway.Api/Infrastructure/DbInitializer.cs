using Courseway.Api.Data;
using Courseway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Infrastructure;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db, AppSettings settings, ILogger logger)
    {
        // The database container may need a moment after "healthy": retry a few times.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (db.Database.IsSqlite()) await db.Database.EnsureCreatedAsync();
                else if (db.Database.GetMigrations().Any())
                {
                    if (await HasLegacySchemaWithoutMigrationHistoryAsync(db))
                        throw new InvalidOperationException(
                            "This database was created before EF migrations were enabled. Back it up and run scripts/baseline-existing-db.sql before starting this version.");
                    await db.Database.MigrateAsync();
                }
                else await db.Database.EnsureCreatedAsync();
                break;
            }
            catch (Exception ex) when (attempt < 8 && ex is not InvalidOperationException)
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
                FullName = "Administrator",
                HashedPassword = Passwords.Hash(settings.FirstAdminPassword),
                Role = "admin",
                IsEmailVerified = true,
            });
            await db.SaveChangesAsync();
        }
    }

    private static Task<bool> HasLegacySchemaWithoutMigrationHistoryAsync(AppDbContext db) =>
        db.Database.SqlQueryRaw<bool>(
            """SELECT to_regclass('public.users') IS NOT NULL AND to_regclass('public."__EFMigrationsHistory"') IS NULL AS "Value" """)
            .SingleAsync();
}
