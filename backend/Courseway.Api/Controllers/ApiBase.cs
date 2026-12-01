using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[ApiController]
public abstract class ApiBase(AppDbContext db) : ControllerBase
{
    protected AppDbContext Db { get; } = db;

    /// <summary>The signed-in, active user, or null (anonymous, bad token, deactivated account).</summary>
    protected async Task<AppUser?> GetUserAsync()
    {
        var sub = User.FindFirst("sub")?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(sub, out var id)) return null;
        var user = await Db.Users.FindAsync(id);
        return user is { IsActive: true } ? user : null;
    }

    protected async Task<AppUser> RequireUserAsync() =>
        await GetUserAsync() ?? throw new ApiException(401, "Not authenticated");

    protected async Task<AppUser> RequireStaffAsync()
    {
        var user = await RequireUserAsync();
        if (user.Role is not ("instructor" or "admin")) throw new ApiException(403, "Instructor access required");
        return user;
    }

    protected async Task<AppUser> RequireAdminAsync()
    {
        var user = await RequireUserAsync();
        if (user.Role != "admin") throw new ApiException(403, "Admin access required");
        return user;
    }

    protected static bool CanEdit(AppUser user, Course course) =>
        user.Role == "admin" || (user.Role == "instructor" && course.InstructorId == user.Id);

    protected static void EnsureCanEdit(AppUser user, Course course)
    {
        if (!CanEdit(user, course)) throw new ApiException(403, "You cannot edit this course");
    }

    protected async Task<Course> GetCourseOr404Async(int id) =>
        await Db.Courses.FindAsync(id) ?? throw new ApiException(404, "Course not found");

    protected Task<bool> IsEnrolledAsync(int userId, int courseId) =>
        Db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == courseId);
}
