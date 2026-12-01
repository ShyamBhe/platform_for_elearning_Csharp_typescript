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
                // Once you add EF migrations (dotnet ef migrations add InitialCreate) they are applied here.
                // Until then the tables are created from the model, like the first version of the project did.
                if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
                else await db.Database.EnsureCreatedAsync();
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
                FullName = "Administrator",
                HashedPassword = Passwords.Hash(settings.FirstAdminPassword),
                Role = "admin",
            });
            await db.SaveChangesAsync();
        }
    }
}
