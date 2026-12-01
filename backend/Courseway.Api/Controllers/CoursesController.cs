using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api/courses")]
public class CoursesController(AppDbContext db) : ApiBase(db)
{
    private async Task<CourseOut> OutAsync(int id, bool enrolled) =>
        (await Db.Courses.Where(c => c.Id == id).ProjectOut().FirstAsync()) with { Enrolled = enrolled };

    /// <summary>Public catalog of published courses. With manage=true, staff see the courses they can edit.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? q, [FromQuery] bool manage = false)
    {
        var user = await GetUserAsync();
        IQueryable<Course> query = Db.Courses;

        if (manage)
        {
            if (user is null || user.Role is not ("instructor" or "admin"))
                throw new ApiException(403, "Instructor access required");
            if (user.Role == "instructor")
            {
                var uid = user.Id;
                query = query.Where(c => c.InstructorId == uid);
            }
        }
        else
        {
            query = query.Where(c => c.IsPublished);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var needle = q.Trim().ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(needle));
        }

        var courses = await query.OrderByDescending(c => c.CreatedAt).ProjectOut().ToListAsync();

        var mine = new HashSet<int>();
        if (user is not null)
        {
            var uid = user.Id;
            mine = (await Db.Enrollments.Where(e => e.UserId == uid).Select(e => e.CourseId).ToListAsync()).ToHashSet();
        }

        return Ok(courses.Select(c => c with { Enrolled = mine.Contains(c.Id) }).ToList());
    }

    [HttpGet("enrolled")]
    public async Task<IActionResult> Mine()
    {
        var user = await RequireUserAsync();
        var uid = user.Id;
        var ids = await Db.Enrollments.Where(e => e.UserId == uid)
            .OrderByDescending(e => e.EnrolledAt).Select(e => e.CourseId).ToListAsync();
        var courses = await Db.Courses.Where(c => ids.Contains(c.Id)).ProjectOut().ToListAsync();
        return Ok(ids.Select(id => courses.First(c => c.Id == id) with { Enrolled = true }).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CourseCreateRequest req)
    {
        var user = await RequireStaffAsync();
        var course = new Course
        {
            Title = req.Title.Trim(),
            Description = req.Description,
            Level = req.Level,
            InstructorId = user.Id,
        };
        Db.Courses.Add(course);
        await Db.SaveChangesAsync();
        return StatusCode(201, await OutAsync(course.Id, false));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var course = await Db.Courses.AsSplitQuery()
            .Include(c => c.Instructor)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(c => c.Quizzes)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new ApiException(404, "Course not found");

        var user = await GetUserAsync();
        var editable = user is not null && CanEdit(user, course);
        if (!course.IsPublished && !editable) throw new ApiException(404, "Course not found");

        var enrolled = user is not null && await IsEnrolledAsync(user.Id, course.Id);

        return Ok(new CourseDetailOut(
            course.Id, course.Title, course.Description, course.Level, course.IsPublished,
            course.InstructorId, course.Instructor.FullName,
            course.Modules.Sum(m => m.Lessons.Count), enrolled, course.CreatedAt,
            course.Modules.OrderBy(m => m.Position).ThenBy(m => m.Id).Select(m => m.ToDto()).ToList(),
            course.Quizzes.OrderBy(q => q.Id).Select(q => new QuizSummary(q.Id, q.Title, q.PassMark)).ToList()));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CourseUpdateRequest req)
    {
        var user = await RequireStaffAsync();
        var course = await GetCourseOr404Async(id);
        EnsureCanEdit(user, course);

        if (req.Title is not null) course.Title = req.Title.Trim();
        if (req.Description is not null) course.Description = req.Description;
        if (req.Level is not null) course.Level = req.Level;
        if (req.IsPublished is not null) course.IsPublished = req.IsPublished.Value;
        await Db.SaveChangesAsync();

        return Ok(await OutAsync(course.Id, false));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await RequireStaffAsync();
        var course = await GetCourseOr404Async(id);
        EnsureCanEdit(user, course);
        Db.Courses.Remove(course); // modules, lessons, quizzes, enrollments and progress cascade in the database
        await Db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/enroll")]
    public async Task<IActionResult> Enroll(int id)
    {
        var user = await RequireUserAsync();
        var course = await GetCourseOr404Async(id);
        if (!course.IsPublished) throw new ApiException(404, "Course not found");

        if (!await IsEnrolledAsync(user.Id, id))
        {
            Db.Enrollments.Add(new Enrollment { UserId = user.Id, CourseId = id });
            try { await Db.SaveChangesAsync(); }
            catch (DbUpdateException) { /* a parallel request already enrolled this user */ }
        }
        return Ok(await OutAsync(id, true));
    }

    [HttpDelete("{id:int}/enroll")]
    public async Task<IActionResult> Unenroll(int id)
    {
        var user = await RequireUserAsync();
        var enrollment = await Db.Enrollments.FirstOrDefaultAsync(e => e.UserId == user.Id && e.CourseId == id);
        if (enrollment is not null)
        {
            Db.Enrollments.Remove(enrollment);
            await Db.SaveChangesAsync();
        }
        return NoContent();
    }
}
