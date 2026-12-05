using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api/auth")]
public class AuthController(AppDbContext db, TokenService tokens) : ApiBase(db)
{
    private async Task<MeOut> MeAsync(AppUser user)
    {
        var uid = user.Id;
        if (user.Role == "student")
        {
            var s = await Db.Students.FirstOrDefaultAsync(x => x.UserId == uid);
            if (s is not null) return new MeOut(user.Id, user.Email, user.Role, s.StudentName, s.StudentId, null);
        }
        else if (user.Role == "teacher")
        {
            var t = await Db.Teachers.FirstOrDefaultAsync(x => x.UserId == uid);
            if (t is not null) return new MeOut(user.Id, user.Email, user.Role, t.TeacherName, null, t.TeacherId);
        }
        return new MeOut(user.Id, user.Email, user.Role, user.Role == "admin" ? "Administrator" : user.Email, null, null);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var birth = req.BirthDate!.Value;
        if (birth > Today || birth < new DateOnly(1900, 1, 1)) throw new ApiException(422, "Birth date is not valid");
        if (await Db.Users.AnyAsync(u => u.Email == email))
            throw new ApiException(409, "An account with this email already exists");

        var user = new AppUser { Email = email, HashedPassword = Passwords.Hash(req.Password), Role = "student" };
        var student = new Student
        {
            StudentId = await Codes.NextAsync(Db.Students.Select(s => s.StudentId), "S"),
            StudentName = req.StudentName.Trim(),
            Email = email,
            BirthDate = birth,
            PhoneNo = string.IsNullOrWhiteSpace(req.PhoneNo) ? null : req.PhoneNo.Trim(),
            User = user, // self-registration always creates a student; teachers are created by an admin
        };
        Db.Students.Add(student);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ApiException(409, "Could not create the account. Check the email address and try again."); }

        return StatusCode(201, new TokenOut(tokens.Create(user), "bearer", await MeAsync(user)));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !Passwords.Verify(req.Password, user.HashedPassword))
            throw new ApiException(401, "Incorrect email or password");
        if (!user.IsActive) throw new ApiException(403, "This account has been deactivated");

        return Ok(new TokenOut(tokens.Create(user), "bearer", await MeAsync(user)));
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me() => Ok(await MeAsync(await RequireUserAsync()));

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req)
    {
        var user = await RequireUserAsync();
        if (!Passwords.Verify(req.CurrentPassword, user.HashedPassword))
            throw new ApiException(400, "Your current password is incorrect");
        user.HashedPassword = Passwords.Hash(req.NewPassword);
        await Db.SaveChangesAsync();
        return NoContent();
    }
}
