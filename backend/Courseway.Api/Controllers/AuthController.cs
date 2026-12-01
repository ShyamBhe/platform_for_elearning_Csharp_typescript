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
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await Db.Users.AnyAsync(u => u.Email == email))
            throw new ApiException(409, "An account with this email already exists");

        var user = new AppUser
        {
            Email = email,
            FullName = req.FullName.Trim(),
            HashedPassword = Passwords.Hash(req.Password),
            Role = "student", // self-registration is always a student; admins promote users
        };
        Db.Users.Add(user);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ApiException(409, "An account with this email already exists"); }

        return StatusCode(201, new TokenOut(tokens.Create(user), "bearer", user.ToDto()));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await Db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !Passwords.Verify(req.Password, user.HashedPassword))
            throw new ApiException(401, "Incorrect email or password");
        if (!user.IsActive) throw new ApiException(403, "This account has been deactivated");

        return Ok(new TokenOut(tokens.Create(user), "bearer", user.ToDto()));
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me() => Ok((await RequireUserAsync()).ToDto());
}
