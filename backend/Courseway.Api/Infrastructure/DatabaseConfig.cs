using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Courseway.Api.Infrastructure;

public static class DatabaseConfig
{
    /// <summary>
    /// Accepts the URL form used in docker-compose (postgresql+psycopg://user:pass@host:5432/db?sslmode=require),
    /// a plain Npgsql connection string (Host=...;), or sqlite:///path (used only by the automated tests).
    /// </summary>
    public static void Configure(DbContextOptionsBuilder options, string url)
    {
        if (url.StartsWith("sqlite", StringComparison.OrdinalIgnoreCase))
            options.UseSqlite(ToSqlite(url));
        else
            options.UseNpgsql(ToNpgsql(url));

        options.UseSnakeCaseNamingConvention();
    }

    private static string ToSqlite(string url)
    {
        if (url.StartsWith("sqlite:///", StringComparison.OrdinalIgnoreCase)) return "Data Source=" + url["sqlite:///".Length..];
        if (url.StartsWith("sqlite://", StringComparison.OrdinalIgnoreCase)) return "Data Source=" + url["sqlite://".Length..];
        return url;
    }

    private static string ToNpgsql(string url)
    {
        if (url.Contains("Host=", StringComparison.OrdinalIgnoreCase)) return url;

        var uri = new Uri(Regex.Replace(url, @"^postgres(ql)?(\+\w+)?://", "postgresql://"));
        var credentials = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : null,
        };

        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        if (query["sslmode"] is { } mode && Enum.TryParse<SslMode>(mode, ignoreCase: true, out var ssl))
            builder.SslMode = ssl;

        return builder.ConnectionString;
    }
}
