using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api/auth")]
public class AuthController(AppDbContext db, TokenService tokens, IEmailSender emails, AppSettings settings) : ApiBase(db)
{
    [HttpPost("register")]
    [EnableRateLimiting("email-actions")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        EnsureEmailConfigured();
        var email = req.Email.Trim().ToLowerInvariant();
        if (await Db.Users.AnyAsync(u => u.Email == email))
            throw new ApiException(409, "An account with this email already exists");

        var token = OneTimeTokens.Create();
        var user = new AppUser
        {
            Email = email,
            FullName = req.FullName.Trim(),
            HashedPassword = Passwords.Hash(req.Password),
            Role = "student", // self-registration is always a student; admins promote users
            EmailVerificationTokenHash = OneTimeTokens.Hash(token),
            EmailVerificationExpiresAt = DateTime.UtcNow.AddHours(24),
        };
        Db.Users.Add(user);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ApiException(409, "An account with this email already exists"); }

        await SendVerificationEmailAsync(user.Email, token);
        return Accepted(new { detail = "Account created. Check your email for a verification link before signing in." });
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !Passwords.Verify(req.Password, user.HashedPassword))
            throw new ApiException(401, "Incorrect email or password");
        if (!user.IsActive) throw new ApiException(403, "This account has been deactivated");
        if (!user.IsEmailVerified) throw new ApiException(403, "Verify your email address before signing in");

        return Ok(new TokenOut(tokens.Create(user), "bearer", user.ToDto()));
    }

    [HttpPost("verify-email")]
    [EnableRateLimiting("email-actions")]
    public async Task<IActionResult> VerifyEmail(EmailTokenRequest req)
    {
        var hash = OneTimeTokens.Hash(req.Token);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.EmailVerificationTokenHash == hash);
        if (user is null || user.EmailVerificationExpiresAt <= DateTime.UtcNow)
            throw new ApiException(400, "This verification link is invalid or has expired");

        user.IsEmailVerified = true;
        user.EmailVerificationTokenHash = null;
        user.EmailVerificationExpiresAt = null;
        await Db.SaveChangesAsync();
        return Ok(new { detail = "Email verified. You can now sign in." });
    }

    [HttpPost("resend-verification")]
    [EnableRateLimiting("email-actions")]
    public async Task<IActionResult> ResendVerification(EmailAddressRequest req)
    {
        EnsureEmailConfigured();
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsEmailVerified);
        if (user is not null)
        {
            var token = OneTimeTokens.Create();
            user.EmailVerificationTokenHash = OneTimeTokens.Hash(token);
            user.EmailVerificationExpiresAt = DateTime.UtcNow.AddHours(24);
            await Db.SaveChangesAsync();
            await SendVerificationEmailAsync(user.Email, token);
        }

        return Accepted(new { detail = "If the account needs verification, an email will be sent." });
    }

    [HttpPost("request-password-reset")]
    [EnableRateLimiting("email-actions")]
    public async Task<IActionResult> RequestPasswordReset(EmailAddressRequest req)
    {
        EnsureEmailConfigured();
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsEmailVerified && u.IsActive);
        if (user is not null)
        {
            var token = OneTimeTokens.Create();
            user.PasswordResetTokenHash = OneTimeTokens.Hash(token);
            user.PasswordResetExpiresAt = DateTime.UtcNow.AddMinutes(30);
            await Db.SaveChangesAsync();
            var link = $"{settings.PublicAppUrl}/reset-password?token={Uri.EscapeDataString(token)}";
            await emails.SendAsync(user.Email, "Reset your Courseway password",
                $"Use this link within 30 minutes to set a new password:\n\n{link}\n\nIf you did not request this, you can ignore this email.");
        }

        return Accepted(new { detail = "If an active account exists for that email, a password reset link will be sent." });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("email-actions")]
    public async Task<IActionResult> ResetPassword(PasswordResetRequest req)
    {
        var hash = OneTimeTokens.Hash(req.Token);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.PasswordResetTokenHash == hash);
        if (user is null || user.PasswordResetExpiresAt <= DateTime.UtcNow)
            throw new ApiException(400, "This password reset link is invalid or has expired");

        user.HashedPassword = Passwords.Hash(req.Password);
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAt = null;
        await Db.SaveChangesAsync();
        return Ok(new { detail = "Password updated. You can now sign in." });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me() => Ok((await RequireUserAsync()).ToDto());

    private void EnsureEmailConfigured()
    {
        if (!emails.IsConfigured)
            throw new ApiException(503, "Email delivery is not configured. Contact the site administrator.");
    }

    private async Task SendVerificationEmailAsync(string email, string token)
    {
        var link = $"{settings.PublicAppUrl}/verify-email?token={Uri.EscapeDataString(token)}";
        await emails.SendAsync(email, "Verify your Courseway email",
            $"Use this link within 24 hours to verify your email address:\n\n{link}\n\nIf you did not create this account, you can ignore this email.");
    }
}
