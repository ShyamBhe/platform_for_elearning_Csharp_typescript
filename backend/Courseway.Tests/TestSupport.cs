using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Courseway.Tests;

/// <summary>Starts the real API in memory on a throw-away SQLite file (never touches your PostgreSQL data).</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbFile = Path.Combine(Path.GetTempPath(), $"courseway-test-{Guid.NewGuid():N}.db");

    public ApiFactory()
    {
        // Read by the API at startup, exactly like the variables in docker-compose.
        Environment.SetEnvironmentVariable("DATABASE_URL", "sqlite:///" + _dbFile);
        Environment.SetEnvironmentVariable("SECRET_KEY", "test-secret-key-that-is-long-enough-0123456789");
        Environment.SetEnvironmentVariable("FIRST_ADMIN_EMAIL", "admin@test.dev");
        Environment.SetEnvironmentVariable("FIRST_ADMIN_PASSWORD", "AdminPass123");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<TestEmailSender>();
            services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<TestEmailSender>());
        });
    }

    public TestEmailSender EmailSender => Services.GetRequiredService<TestEmailSender>();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        try { File.Delete(_dbFile); } catch (IOException) { /* best effort */ }
    }
}

public sealed class TestEmailSender : IEmailSender
{
    public string? LastVerificationUrl { get; private set; }
    public string? LastPasswordResetUrl { get; private set; }

    public Task SendVerificationAsync(string email, string name, string verificationUrl, CancellationToken cancellationToken)
    {
        LastVerificationUrl = verificationUrl;
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string email, string name, string resetUrl, CancellationToken cancellationToken)
    {
        LastPasswordResetUrl = resetUrl;
        return Task.CompletedTask;
    }
}

public static class HttpExtensions
{
    public static async Task<(HttpStatusCode Status, JsonNode? Body)> CallAsync(
        this HttpClient client, HttpMethod method, string url, object? body = null, string? token = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);

        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text));
    }

    public static int Int(this JsonNode? node, string name) => node![name]!.GetValue<int>();
    public static string Str(this JsonNode? node, string name) => node![name]!.GetValue<string>();
}
