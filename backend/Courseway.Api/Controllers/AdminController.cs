using Courseway.Api.Data;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api/admin")]
public class AdminController(AppDbContext db) : ApiBase(db)
{
    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        await RequireAdminAsync();

        var attempts = await Db.QuizAttempts.CountAsync();
        var passed = await Db.QuizAttempts.CountAsync(a => a.Passed);

        var top = await Db.Courses
            .OrderByDescending(c => c.Enrollments.Count)
            .Take(5)
            .Select(c => new TopCourse(c.Id, c.Title, c.Enrollments.Count))
            .ToListAsync();

        var recent = await Db.Users.OrderByDescending(u => u.CreatedAt).Take(5).ToListAsync();

        return Ok(new AdminStatsOut(
            Users: await Db.Users.CountAsync(),
            Students: await Db.Users.CountAsync(u => u.Role == "student"),
            Instructors: await Db.Users.CountAsync(u => u.Role == "instructor"),
            Admins: await Db.Users.CountAsync(u => u.Role == "admin"),
            Courses: await Db.Courses.CountAsync(),
            PublishedCourses: await Db.Courses.CountAsync(c => c.IsPublished),
            Enrollments: await Db.Enrollments.CountAsync(),
            LessonsCompleted: await Db.LessonProgressRows.CountAsync(),
            QuizAttempts: attempts,
            QuizPassRate: attempts == 0 ? 0 : (int)Math.Round(100.0 * passed / attempts, MidpointRounding.AwayFromZero),
            TopCourses: top,
            RecentUsers: recent.Select(u => u.ToDto()).ToList()));
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users()
    {
        await RequireAdminAsync();
        var users = await Db.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
        return Ok(users.Select(u => u.ToDto()).ToList());
    }

    [HttpPatch("users/{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, UserAdminUpdateRequest req)
    {
        var admin = await RequireAdminAsync();
        var target = await Db.Users.FindAsync(id) ?? throw new ApiException(404, "User not found");

        if (target.Id == admin.Id && ((req.Role is not null && req.Role != "admin") || req.IsActive == false))
            throw new ApiException(400, "You cannot demote or deactivate yourself");

        if (req.Role is not null) target.Role = req.Role;
        if (req.IsActive is not null) target.IsActive = req.IsActive.Value;
        await Db.SaveChangesAsync();
        return Ok(target.ToDto());
    }
}
