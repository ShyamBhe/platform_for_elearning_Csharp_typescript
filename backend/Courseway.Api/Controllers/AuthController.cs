using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api/auth")]
public class AuthController(
    AppDbContext db,
    TokenService tokens,
    IEmailSender emailSender,
    IConfiguration configuration,
    ILogger<AuthController> logger) : ApiBase(db)
{
    private static string NewVerificationToken() =>
        WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static string HashVerificationToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string CreateVerificationUrl(string baseUrl, string token) =>
        $"{baseUrl.TrimEnd('/')}/verify-email?token={Uri.EscapeDataString(token)}";

    private static string NewPasswordResetToken() =>
        WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static string HashPasswordResetToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string CreatePasswordResetUrl(string baseUrl, string token) =>
        $"{baseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";

    private async Task<string> UserDisplayNameAsync(AppUser user, CancellationToken cancellationToken)
    {
        if (user.Role == "student")
            return await Db.Students.Where(s => s.UserId == user.Id).Select(s => s.StudentName).FirstOrDefaultAsync(cancellationToken)
                   ?? user.Email;
        if (user.Role == "teacher")
            return await Db.Teachers.Where(t => t.UserId == user.Id).Select(t => t.TeacherName).FirstOrDefaultAsync(cancellationToken)
                   ?? user.Email;
        return user.Role == "admin" ? "Administrator" : user.Email;
    }

    private async Task SendVerificationAsync(AppUser user, string name, CancellationToken cancellationToken)
    {
        var token = NewVerificationToken();
        user.VerificationTokenHash = HashVerificationToken(token);
        user.VerificationTokenExpiresAt = DateTimeOffset.UtcNow.AddHours(24);
        await Db.SaveChangesAsync(cancellationToken);

        var baseUrl = configuration["PUBLIC_APP_URL"] ?? "http://localhost:8080";
        await emailSender.SendVerificationAsync(
            user.Email, name, CreateVerificationUrl(baseUrl, token), cancellationToken);
    }

    private async Task<MeOut> MeAsync(AppUser user, CancellationToken cancellationToken)
    {
        var uid = user.Id;
        if (user.Role == "student")
        {
            var s = await Db.Students.FirstOrDefaultAsync(x => x.UserId == uid, cancellationToken);
            if (s is not null) return new MeOut(user.Id, user.Email, user.Role, s.StudentName, s.StudentId, null);
        }
        else if (user.Role == "teacher")
        {
            var t = await Db.Teachers.FirstOrDefaultAsync(x => x.UserId == uid, cancellationToken);
            if (t is not null) return new MeOut(user.Id, user.Email, user.Role, t.TeacherName, null, t.TeacherId);
        }
        return new MeOut(user.Id, user.Email, user.Role, user.Role == "admin" ? "Administrator" : user.Email, null, null);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req, CancellationToken cancellationToken)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var birth = req.BirthDate!.Value;
        if (birth > Today || birth < new DateOnly(1900, 1, 1)) throw new ApiException(422, "Birth date is not valid");
        if (await Db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            throw new ApiException(409, "An account with this email already exists");

        var user = new AppUser
        {
            Email = email,
            HashedPassword = Passwords.Hash(req.Password),
            Role = "student",
            IsEmailVerified = false,
        };
        var student = new Student
        {
            StudentId = await Codes.NextAsync(Db.Students.Select(s => s.StudentId), "S", cancellationToken),
            StudentName = req.StudentName.Trim(),
            Email = email,
            BirthDate = birth,
            PhoneNo = string.IsNullOrWhiteSpace(req.PhoneNo) ? null : req.PhoneNo.Trim(),
            User = user, // self-registration always creates a student; teachers are created by an admin
        };
        Db.Students.Add(student);
        try { await Db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { throw new ApiException(409, "Could not create the account. Check the email address and try again."); }

        try
        {
            await SendVerificationAsync(user, student.StudentName, cancellationToken);
        }
        catch (SmtpException ex)
        {
            logger.LogError(ex, "Unable to send account verification email to {Email}", user.Email);
            throw new ApiException(503, "Your account was created, but the verification email could not be sent. Please request another email.");
        }

        return Accepted(new MessageOut("Account created. Check your email for a verification link."));
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest req, CancellationToken cancellationToken)
    {
        var tokenHash = HashVerificationToken(req.Token);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.VerificationTokenHash == tokenHash, cancellationToken)
            ?? throw new ApiException(400, "Verification link is invalid or has expired");
        if (user.VerificationTokenExpiresAt is not { } expiresAt || expiresAt <= DateTimeOffset.UtcNow)
            throw new ApiException(400, "Verification link is invalid or has expired");

        user.IsEmailVerified = true;
        user.VerificationTokenHash = null;
        user.VerificationTokenExpiresAt = null;
        await Db.SaveChangesAsync(cancellationToken);
        return Ok(new MessageOut("Email verified. You can now sign in."));
    }

    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(ResendVerificationRequest req, CancellationToken cancellationToken)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is { Role: "student", IsEmailVerified: false })
        {
            var student = await Db.Students.FirstOrDefaultAsync(s => s.UserId == user.Id, cancellationToken);
            if (student is not null)
            {
                try
                {
                    await SendVerificationAsync(user, student.StudentName, cancellationToken);
                }
                catch (SmtpException ex)
                {
                    logger.LogError(ex, "Unable to resend account verification email to {Email}", user.Email);
                    throw new ApiException(503, "The verification email could not be sent. Please try again later.");
                }
            }
        }

        return Accepted(new MessageOut("If the account needs verification, a new link has been sent."));
    }

    [HttpPost("request-password-reset")]
    public async Task<IActionResult> RequestPasswordReset(RequestPasswordResetRequest req, CancellationToken cancellationToken)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive, cancellationToken);
        if (user is not null)
        {
            var token = NewPasswordResetToken();
            user.PasswordResetTokenHash = HashPasswordResetToken(token);
            user.PasswordResetTokenExpiresAt = DateTimeOffset.UtcNow.AddHours(2);
            await Db.SaveChangesAsync(cancellationToken);

            var baseUrl = configuration["PUBLIC_APP_URL"] ?? "http://localhost:8080";
            try
            {
                await emailSender.SendPasswordResetAsync(
                    user.Email, await UserDisplayNameAsync(user, cancellationToken),
                    CreatePasswordResetUrl(baseUrl, token), cancellationToken);
            }
            catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
            {
                user.PasswordResetTokenHash = null;
                user.PasswordResetTokenExpiresAt = null;
                await Db.SaveChangesAsync(cancellationToken);
                logger.LogError(ex, "Unable to send password reset email to {Email}", user.Email);
            }
        }

        return Accepted(new MessageOut("If an active account with that email exists, a password reset link has been sent."));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(CompletePasswordResetRequest req, CancellationToken cancellationToken)
    {
        var tokenHash = HashPasswordResetToken(req.Token);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.PasswordResetTokenHash == tokenHash, cancellationToken);
        if (user is null || !user.IsActive || user.PasswordResetTokenExpiresAt is not { } expiresAt || expiresAt <= DateTimeOffset.UtcNow)
            throw new ApiException(400, "Password reset link is invalid or has expired");

        user.HashedPassword = Passwords.Hash(req.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiresAt = null;
        await Db.SaveChangesAsync(cancellationToken);
        return Ok(new MessageOut("Your password has been reset. You can now sign in."));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req, CancellationToken cancellationToken)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !Passwords.Verify(req.Password, user.HashedPassword))
            throw new ApiException(401, "Incorrect email or password");
        if (!user.IsActive) throw new ApiException(403, "This account has been deactivated");
        if (!user.IsEmailVerified) throw new ApiException(403, "Verify your email address before signing in");

        return Ok(new TokenOut(tokens.Create(user), "bearer", await MeAsync(user, cancellationToken)));
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken) =>
        Ok(await MeAsync(await RequireUserAsync(cancellationToken), cancellationToken));

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req, CancellationToken cancellationToken)
    {
        var user = await RequireUserAsync(cancellationToken);
        if (!Passwords.Verify(req.CurrentPassword, user.HashedPassword))
            throw new ApiException(400, "Your current password is incorrect");
        user.HashedPassword = Passwords.Hash(req.NewPassword);
        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
