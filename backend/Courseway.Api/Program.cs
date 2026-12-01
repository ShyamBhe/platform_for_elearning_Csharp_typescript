using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using Courseway.Api.Data;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var settings = AppSettings.From(builder.Configuration);
builder.Services.AddSingleton(settings);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<SmtpEmailSender>();
builder.Services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<SmtpEmailSender>());
builder.Services.AddDbContext<AppDbContext>(o => DatabaseConfig.Configure(o, settings.DatabaseUrl));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => AuthRateLimit(context, settings.LoginAttemptsPerMinute));
    options.AddPolicy("email-actions", context => AuthRateLimit(context, settings.LoginAttemptsPerMinute));
});

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower)
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ValidationResponse.Create);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // keep "sub" and "role" as written in the token
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = TokenService.KeyFor(settings.SecretKey),
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(settings.CorsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbInitializer.InitializeAsync(db, settings, logger);

    if (args.Contains("--seed-demo"))
    {
        await DemoData.SeedAsync(db);
        return;
    }
}

app.UseCors();
app.UseRateLimiter();

// Turn ApiException into {"detail": "..."} with the right status code (the shape the React app expects).
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (ApiException ex) when (!context.Response.HasStarted)
    {
        context.Response.StatusCode = ex.Status;
        await context.Response.WriteAsJsonAsync(new { detail = ex.Message });
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/api/health", () => Results.Json(new { status = "ok" }));
app.MapGet("/api/health/ready", async (AppDbContext db, ILogger<Program> logger) =>
{
    try
    {
        return await db.Database.CanConnectAsync()
            ? Results.Ok(new { status = "ready" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Database readiness check failed");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});
app.MapOpenApi();            // /openapi/v1.json
app.MapScalarApiReference(); // interactive API docs at /scalar

app.Run();

static string LoginRateLimitKey(HttpContext context)
{
    var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
    var forwardedAddress = forwardedFor.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .LastOrDefault();
    if (IPAddress.TryParse(forwardedAddress, out var address))
        return address.ToString();

    return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}

static RateLimitPartition<string> AuthRateLimit(HttpContext context, int permitLimit) =>
    RateLimitPartition.GetFixedWindowLimiter(
        LoginRateLimitKey(context),
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true,
        });

// Lets the test project start the app in memory.
public partial class Program;
