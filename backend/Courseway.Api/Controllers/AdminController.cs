using Courseway.Api.Data;
using Courseway.Api.Domain;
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
        var today = Today;

        var attempts = await Db.QuizAttempts.CountAsync();
        var passed = await Db.QuizAttempts.CountAsync(a => a.Passed);

        // attendance rate = attendance rows / seats that should have been filled in classes already held
        var expectedPerClass = await Db.Classes.Where(c => c.ClassDate <= today)
            .Select(c => c.Offering.Enrollments.Count(e => !e.Cancelled)).ToListAsync();
        var attended = await Db.AttendanceRecords.CountAsync(a => a.Class.ClassDate <= today);

        var top = await Db.CoursesPerCycle
            .OrderByDescending(o => o.Enrollments.Count(e => !e.Cancelled))
            .Take(5)
            .Select(o => new { o.CourseId, o.CycleId, o.Course.CourseDescription, Enrolled = o.Enrollments.Count(e => !e.Cancelled) })
            .ToListAsync();

        var recent = await Db.Students.OrderByDescending(s => s.User.CreatedAt).Take(5)
            .Select(s => new StudentOut(s.StudentId, s.StudentName, s.Email, s.BirthDate, s.PhoneNo, s.UserId, s.User.IsActive))
            .ToListAsync();

        return Ok(new AdminStatsOut(
            Students: await Db.Students.CountAsync(),
            Teachers: await Db.Teachers.CountAsync(),
            Courses: await Db.Courses.CountAsync(),
            Cycles: await Db.Cycles.CountAsync(),
            Offerings: await Db.CoursesPerCycle.CountAsync(),
            ActiveEnrollments: await Db.Enrollments.CountAsync(e => !e.Cancelled),
            CancelledEnrollments: await Db.Enrollments.CountAsync(e => e.Cancelled),
            ClassesHeld: expectedPerClass.Count,
            UpcomingClasses: await Db.Classes.CountAsync(c => c.ClassDate > today),
            AttendanceRate: Math.Min(100, Percent(attended, expectedPerClass.Sum())),
            LessonsCompleted: await Db.LessonProgressRows.CountAsync(),
            QuizAttempts: attempts,
            QuizPassRate: Percent(passed, attempts),
            TopOfferings: top.Select(t => new TopOffering(t.CourseId, t.CycleId, t.CourseDescription, t.Enrolled)).ToList(),
            RecentStudents: recent));
    }

    // ===================== teachers =====================
    [HttpGet("teachers")]
    public async Task<IActionResult> Teachers()
    {
        await RequireAdminAsync();
        return Ok(await Db.Teachers.OrderBy(t => t.TeacherName)
            .Select(t => new TeacherOut(t.TeacherId, t.TeacherName, t.Email, t.PhoneNo, t.UserId, t.User.IsActive))
            .ToListAsync());
    }

    /// <summary>Creates the teacher profile together with their login account.</summary>
    [HttpPost("teachers")]
    public async Task<IActionResult> CreateTeacher(TeacherCreateRequest req)
    {
        await RequireAdminAsync();
        var email = req.Email.Trim().ToLowerInvariant();
        if (await Db.Users.AnyAsync(u => u.Email == email))
            throw new ApiException(409, "An account with this email already exists");

        var user = new AppUser { Email = email, HashedPassword = Passwords.Hash(req.Password), Role = "teacher" };
        var teacher = new Teacher
        {
            TeacherId = await Codes.NextAsync(Db.Teachers.Select(t => t.TeacherId), "T"),
            TeacherName = req.TeacherName.Trim(),
            Email = email,
            PhoneNo = string.IsNullOrWhiteSpace(req.PhoneNo) ? null : req.PhoneNo.Trim(),
            User = user,
        };
        Db.Teachers.Add(teacher);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new ApiException(409, "Could not create the teacher. Check the email address and try again."); }

        return StatusCode(201, new TeacherOut(teacher.TeacherId, teacher.TeacherName, teacher.Email, teacher.PhoneNo, user.Id, user.IsActive));
    }

    [HttpPut("teachers/{teacherId}")]
    public async Task<IActionResult> UpdateTeacher(string teacherId, TeacherUpdateRequest req)
    {
        await RequireAdminAsync();
        var teacher = await Db.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.TeacherId == teacherId)
                      ?? throw new ApiException(404, "Teacher not found");

        if (req.TeacherName is not null) teacher.TeacherName = req.TeacherName.Trim();
        if (req.PhoneNo is not null) teacher.PhoneNo = string.IsNullOrWhiteSpace(req.PhoneNo) ? null : req.PhoneNo.Trim();
        if (req.Email is not null)
        {
            var email = req.Email.Trim().ToLowerInvariant();
            var uid = teacher.UserId;
            if (await Db.Users.AnyAsync(u => u.Email == email && u.Id != uid))
                throw new ApiException(409, "Another account already uses this email");
            teacher.Email = email;
            teacher.User.Email = email; // the email is also the login name
        }
        await Db.SaveChangesAsync();
        return Ok(new TeacherOut(teacher.TeacherId, teacher.TeacherName, teacher.Email, teacher.PhoneNo, teacher.UserId, teacher.User.IsActive));
    }

    // ===================== students and accounts =====================
    [HttpGet("students")]
    public async Task<IActionResult> Students()
    {
        await RequireAdminAsync();
        return Ok(await Db.Students.OrderBy(s => s.StudentName)
            .Select(s => new StudentOut(s.StudentId, s.StudentName, s.Email, s.BirthDate, s.PhoneNo, s.UserId, s.User.IsActive))
            .ToListAsync());
    }

    [HttpPatch("users/{userId:int}")]
    public async Task<IActionResult> SetActive(int userId, UserActiveRequest req)
    {
        var admin = await RequireAdminAsync();
        var target = await Db.Users.FindAsync(userId) ?? throw new ApiException(404, "User not found");
        if (target.Id == admin.User.Id && !req.IsActive)
            throw new ApiException(400, "You cannot deactivate your own account");
        target.IsActive = req.IsActive;
        await Db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Until email-based password reset exists, admins can set a new password for anyone.</summary>
    [HttpPost("users/{userId:int}/password")]
    public async Task<IActionResult> ResetPassword(int userId, PasswordResetRequest req)
    {
        await RequireAdminAsync();
        var target = await Db.Users.FindAsync(userId) ?? throw new ApiException(404, "User not found");
        target.HashedPassword = Passwords.Hash(req.NewPassword);
        await Db.SaveChangesAsync();
        return NoContent();
    }
}
