using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[ApiController]
public abstract class ApiBase(AppDbContext db) : ControllerBase
{
    protected AppDbContext Db { get; } = db;

    /// <summary>The signed-in person together with their Student or Teacher profile.</summary>
    protected sealed record Actor(AppUser User, Student? Student, Teacher? Teacher)
    {
        public bool IsAdmin => User.Role == "admin";
        public bool IsStaff => IsAdmin || Teacher is not null;
    }

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    // ---------- who is calling ----------
    /// <summary>The signed-in, active user, or null (anonymous, bad token, deactivated account).</summary>
    protected async Task<AppUser?> GetUserAsync(CancellationToken cancellationToken = default)
    {
        var sub = User.FindFirst("sub")?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(sub, out var id)) return null;
        var user = await Db.Users.FindAsync(new object?[] { id }, cancellationToken);
        return user is { IsActive: true } ? user : null;
    }

    protected async Task<AppUser> RequireUserAsync(CancellationToken cancellationToken = default) =>
        await GetUserAsync(cancellationToken) ?? throw new ApiException(401, "Not authenticated");

    protected async Task<Actor?> GetActorAsync()
    {
        var user = await GetUserAsync();
        if (user is null) return null;
        var uid = user.Id;
        var student = user.Role == "student" ? await Db.Students.FirstOrDefaultAsync(s => s.UserId == uid) : null;
        var teacher = user.Role == "teacher" ? await Db.Teachers.FirstOrDefaultAsync(t => t.UserId == uid) : null;
        return new Actor(user, student, teacher);
    }

    protected async Task<Actor> RequireActorAsync() =>
        await GetActorAsync() ?? throw new ApiException(401, "Not authenticated");

    protected async Task<Actor> RequireAdminAsync()
    {
        var actor = await RequireActorAsync();
        if (!actor.IsAdmin) throw new ApiException(403, "Admin access required");
        return actor;
    }

    protected async Task<Actor> RequireStaffAsync()
    {
        var actor = await RequireActorAsync();
        if (!actor.IsStaff) throw new ApiException(403, "Teacher access required");
        return actor;
    }

    protected async Task<Actor> RequireStudentAsync()
    {
        var actor = await RequireActorAsync();
        if (actor.Student is null) throw new ApiException(403, "A student account is required");
        return actor;
    }

    // ---------- what they may manage ----------
    /// <summary>Admins manage everything. A teacher manages the courses they are assigned to (in any cycle).</summary>
    protected async Task<bool> CanManageCourseAsync(Actor actor, string courseId)
    {
        if (actor.IsAdmin) return true;
        if (actor.Teacher is null) return false;
        var tid = actor.Teacher.TeacherId;
        return await Db.TeachersPerCourse.AnyAsync(t => t.TeacherId == tid && t.CourseId == courseId);
    }

    protected async Task<bool> CanManageOfferingAsync(Actor actor, string courseId, string cycleId)
    {
        if (actor.IsAdmin) return true;
        if (actor.Teacher is null) return false;
        var tid = actor.Teacher.TeacherId;
        return await Db.TeachersPerCourse.AnyAsync(t => t.TeacherId == tid && t.CourseId == courseId && t.CycleId == cycleId);
    }

    protected async Task EnsureCanManageCourseAsync(Actor actor, string courseId)
    {
        if (!await CanManageCourseAsync(actor, courseId)) throw new ApiException(403, "You are not assigned to this course");
    }

    protected async Task EnsureCanManageOfferingAsync(Actor actor, string courseId, string cycleId)
    {
        if (!await CanManageOfferingAsync(actor, courseId, cycleId)) throw new ApiException(403, "You are not assigned to this course in this cycle");
    }

    protected Task<bool> IsActivelyEnrolledInCourseAsync(string studentId, string courseId) =>
        Db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId && !e.Cancelled);

    protected Task<bool> IsActivelyEnrolledInOfferingAsync(string studentId, string courseId, string cycleId) =>
        Db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId && e.CycleId == cycleId && !e.Cancelled);

    /// <summary>Lessons and quizzes are visible to the course's staff and to students actively enrolled in any cycle.</summary>
    protected async Task<bool> CanViewCourseContentAsync(Actor actor, string courseId) =>
        await CanManageCourseAsync(actor, courseId)
        || (actor.Student is not null && await IsActivelyEnrolledInCourseAsync(actor.Student.StudentId, courseId));

    // ---------- lookups ----------
    protected async Task<Course> GetCourseOr404Async(string courseId) =>
        await Db.Courses.AsNoTracking().Include(c => c.Category).FirstOrDefaultAsync(c => c.CourseId == courseId)
        ?? throw new ApiException(404, "Course not found");

    protected async Task<CoursePerCycle> GetOfferingOr404Async(string courseId, string cycleId) =>
        await Db.CoursesPerCycle.FindAsync(courseId, cycleId)
        ?? throw new ApiException(404, "This course is not offered in that cycle");

    /// <summary>Course offerings with teachers, enrolment count and (for students) their own enrolment status.</summary>
    protected async Task<List<OfferingOut>> BuildOfferingsAsync(IQueryable<CoursePerCycle> query, string? studentId)
    {
        var rows = await query
            .OrderByDescending(o => o.CourseStartDate).ThenBy(o => o.CourseId)
            .Select(o => new
            {
                o.CourseId,
                o.CycleId,
                o.Course.CourseDescription,
                o.Course.CategoryId,
                CategoryDescription = o.Course.Category.CategoryDescription,
                CycleDescription = o.Cycle.CycleDescription,
                o.CourseStartDate,
                o.CourseEndDate,
                EnrolledCount = o.Enrollments.Count(e => !e.Cancelled),
                Teachers = o.Teachers.Select(t => new { t.TeacherId, t.Teacher.TeacherName }).ToList(),
            })
            .ToListAsync();

        var status = new Dictionary<(string, string), string>();
        if (studentId is not null)
        {
            var mine = await Db.Enrollments.Where(e => e.StudentId == studentId)
                .Select(e => new { e.CourseId, e.CycleId, e.Cancelled }).ToListAsync();
            foreach (var e in mine) status[(e.CourseId, e.CycleId)] = e.Cancelled ? "cancelled" : "active";
        }

        return rows.Select(r => new OfferingOut(
            r.CourseId, r.CycleId, r.CourseDescription, r.CategoryId, r.CategoryDescription, r.CycleDescription,
            r.CourseStartDate, r.CourseEndDate,
            r.Teachers.Select(t => new TeacherRef(t.TeacherId, t.TeacherName)).ToList(),
            r.EnrolledCount,
            status.TryGetValue((r.CourseId, r.CycleId), out var s) ? s : null)).ToList();
    }

    // ---------- progress helpers (shared by several controllers) ----------
    protected static int Percent(int part, int whole) =>
        whole == 0 ? 0 : (int)Math.Round(100.0 * part / whole, MidpointRounding.AwayFromZero);

    protected async Task<(int Total, List<int> Done)> LessonProgressAsync(string studentId, string courseId)
    {
        var total = await Db.Lessons.CountAsync(l => l.Module.CourseId == courseId);
        var done = await Db.LessonProgressRows
            .Where(p => p.StudentId == studentId && p.Lesson.Module.CourseId == courseId)
            .Select(p => p.LessonId).ToListAsync();
        return (total, done);
    }

    protected async Task<List<QuizProgressOut>> QuizProgressAsync(string studentId, string courseId)
    {
        var quizzes = await Db.Quizzes.Where(q => q.CourseId == courseId).OrderBy(q => q.QuizId).ToListAsync();
        var result = new List<QuizProgressOut>();
        foreach (var quiz in quizzes)
        {
            var qid = quiz.QuizId;
            var percents = await Db.QuizAttempts.Where(a => a.StudentId == studentId && a.QuizId == qid)
                .Select(a => a.Percent).ToListAsync();
            int? best = percents.Count > 0 ? percents.Max() : null;
            result.Add(new QuizProgressOut(quiz.QuizId, quiz.Title, percents.Count, best, best is not null && best >= quiz.PassMark));
        }
        return result;
    }
}
