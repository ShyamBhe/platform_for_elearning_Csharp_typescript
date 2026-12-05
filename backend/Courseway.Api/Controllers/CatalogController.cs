using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

/// <summary>Categories, cycles, courses and course offerings (CoursesPerCycle). Reading is public; changes are admin-only.</summary>
[Route("api")]
public class CatalogController(AppDbContext db) : ApiBase(db)
{
    // ===================== categories =====================
    [HttpGet("categories")]
    public async Task<IActionResult> Categories() =>
        Ok(await Db.Categories.OrderBy(c => c.CategoryDescription)
            .Select(c => new CategoryOut(c.CategoryId, c.CategoryDescription, c.Courses.Count)).ToListAsync());

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(CategoryRequest req)
    {
        await RequireAdminAsync();
        if (await Db.Categories.AnyAsync(c => c.CategoryId == req.CategoryId))
            throw new ApiException(409, "A category with this code already exists");
        Db.Categories.Add(new Category { CategoryId = req.CategoryId, CategoryDescription = req.CategoryDescription.Trim() });
        await Db.SaveChangesAsync();
        return StatusCode(201, new CategoryOut(req.CategoryId, req.CategoryDescription.Trim(), 0));
    }

    [HttpPut("categories/{categoryId}")]
    public async Task<IActionResult> UpdateCategory(string categoryId, CategoryUpdateRequest req)
    {
        await RequireAdminAsync();
        var category = await Db.Categories.FindAsync(categoryId) ?? throw new ApiException(404, "Category not found");
        category.CategoryDescription = req.CategoryDescription.Trim();
        await Db.SaveChangesAsync();
        var count = await Db.Courses.CountAsync(c => c.CategoryId == categoryId);
        return Ok(new CategoryOut(category.CategoryId, category.CategoryDescription, count));
    }

    [HttpDelete("categories/{categoryId}")]
    public async Task<IActionResult> DeleteCategory(string categoryId)
    {
        await RequireAdminAsync();
        var category = await Db.Categories.FindAsync(categoryId) ?? throw new ApiException(404, "Category not found");
        if (await Db.Courses.AnyAsync(c => c.CategoryId == categoryId))
            throw new ApiException(409, "This category still has courses. Move or delete them first.");
        Db.Categories.Remove(category);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== cycles =====================
    private static void ValidateCycle(CycleRequest req)
    {
        if (req.CycleEndDate < req.CycleStartDate) throw new ApiException(422, "The cycle must end after it starts");
        if ((req.VacationStartDate is null) != (req.VacationEndDate is null))
            throw new ApiException(422, "Give both vacation dates or neither");
        if (req.VacationEndDate < req.VacationStartDate) throw new ApiException(422, "Vacation must end after it starts");
    }

    [HttpGet("cycles")]
    public async Task<IActionResult> Cycles()
    {
        var cycles = await Db.Cycles.OrderByDescending(c => c.CycleStartDate).ToListAsync();
        return Ok(cycles.Select(c => c.ToDto()).ToList());
    }

    [HttpPost("cycles")]
    public async Task<IActionResult> CreateCycle(CycleRequest req)
    {
        await RequireAdminAsync();
        ValidateCycle(req);
        if (await Db.Cycles.AnyAsync(c => c.CycleId == req.CycleId))
            throw new ApiException(409, "A cycle with this code already exists");
        var cycle = new Cycle
        {
            CycleId = req.CycleId,
            CycleDescription = req.CycleDescription.Trim(),
            CycleStartDate = req.CycleStartDate!.Value,
            CycleEndDate = req.CycleEndDate!.Value,
            VacationStartDate = req.VacationStartDate,
            VacationEndDate = req.VacationEndDate,
        };
        Db.Cycles.Add(cycle);
        await Db.SaveChangesAsync();
        return StatusCode(201, cycle.ToDto());
    }

    [HttpPut("cycles/{cycleId}")]
    public async Task<IActionResult> UpdateCycle(string cycleId, CycleRequest req)
    {
        await RequireAdminAsync();
        ValidateCycle(req);
        var cycle = await Db.Cycles.FindAsync(cycleId) ?? throw new ApiException(404, "Cycle not found");
        cycle.CycleDescription = req.CycleDescription.Trim();
        cycle.CycleStartDate = req.CycleStartDate!.Value;
        cycle.CycleEndDate = req.CycleEndDate!.Value;
        cycle.VacationStartDate = req.VacationStartDate;
        cycle.VacationEndDate = req.VacationEndDate;
        await Db.SaveChangesAsync();
        return Ok(cycle.ToDto());
    }

    [HttpDelete("cycles/{cycleId}")]
    public async Task<IActionResult> DeleteCycle(string cycleId)
    {
        await RequireAdminAsync();
        var cycle = await Db.Cycles.FindAsync(cycleId) ?? throw new ApiException(404, "Cycle not found");
        if (await Db.CoursesPerCycle.AnyAsync(o => o.CycleId == cycleId))
            throw new ApiException(409, "This cycle still has course offerings. Delete them first.");
        Db.Cycles.Remove(cycle);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== courses =====================
    /// <summary>All courses, including ones not offered yet (admin overview).</summary>
    [HttpGet("courses")]
    public async Task<IActionResult> Courses()
    {
        await RequireAdminAsync();
        return Ok(await Db.Courses.OrderBy(c => c.CourseDescription)
            .Select(c => new CourseListItem(c.CourseId, c.CourseDescription, c.CategoryId, c.Category.CategoryDescription, c.Offerings.Count))
            .ToListAsync());
    }

    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse(CourseCreateRequest req)
    {
        await RequireAdminAsync();
        var category = await Db.Categories.FindAsync(req.CategoryId) ?? throw new ApiException(422, "Unknown category");
        if (await Db.Courses.AnyAsync(c => c.CourseId == req.CourseId))
            throw new ApiException(409, "A course with this code already exists");
        Db.Courses.Add(new Course
        {
            CourseId = req.CourseId,
            CourseDescription = req.CourseDescription.Trim(),
            Abstract = req.Abstract,
            Bibliography = req.Bibliography,
            CategoryId = req.CategoryId,
        });
        await Db.SaveChangesAsync();
        return StatusCode(201, new CourseOut(req.CourseId, req.CourseDescription.Trim(), req.Abstract, req.Bibliography,
            category.CategoryId, category.CategoryDescription));
    }

    /// <summary>
    /// Course page: description, abstract, bibliography, offerings, outline and quizzes.
    /// A course that is not offered in any cycle is a draft, visible only to the people who manage it.
    /// </summary>
    [HttpGet("courses/{courseId}")]
    public async Task<IActionResult> GetCourse(string courseId)
    {
        var course = await Db.Courses.AsNoTracking().AsSplitQuery()
            .Include(c => c.Category)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(c => c.Quizzes)
            .FirstOrDefaultAsync(c => c.CourseId == courseId)
            ?? throw new ApiException(404, "Course not found");

        var actor = await GetActorAsync();
        var offerings = await BuildOfferingsAsync(
            Db.CoursesPerCycle.Where(o => o.CourseId == courseId), actor?.Student?.StudentId);
        var canManage = actor is not null && await CanManageCourseAsync(actor, courseId);
        if (offerings.Count == 0 && !canManage) throw new ApiException(404, "Course not found");

        return Ok(new CourseDetailOut(
            course.ToDto(),
            offerings,
            course.Modules.OrderBy(m => m.Position).ThenBy(m => m.ModuleId).Select(m => m.ToDto()).ToList(),
            course.Quizzes.OrderBy(q => q.QuizId).Select(q => new QuizSummary(q.QuizId, q.Title, q.PassMark)).ToList()));
    }

    /// <summary>Admins, and teachers assigned to the course, can edit its description, abstract and bibliography.</summary>
    [HttpPut("courses/{courseId}")]
    public async Task<IActionResult> UpdateCourse(string courseId, CourseUpdateRequest req)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageCourseAsync(actor, courseId);
        var course = await Db.Courses.FindAsync(courseId) ?? throw new ApiException(404, "Course not found");

        if (req.CourseDescription is not null) course.CourseDescription = req.CourseDescription.Trim();
        if (req.Abstract is not null) course.Abstract = req.Abstract;
        if (req.Bibliography is not null) course.Bibliography = req.Bibliography;
        if (req.CategoryId is not null)
        {
            if (!await Db.Categories.AnyAsync(c => c.CategoryId == req.CategoryId)) throw new ApiException(422, "Unknown category");
            course.CategoryId = req.CategoryId;
        }
        await Db.SaveChangesAsync();
        return Ok((await GetCourseOr404Async(courseId)).ToDto());
    }

    [HttpDelete("courses/{courseId}")]
    public async Task<IActionResult> DeleteCourse(string courseId)
    {
        await RequireAdminAsync();
        var course = await Db.Courses.FindAsync(courseId) ?? throw new ApiException(404, "Course not found");
        if (await Db.CoursesPerCycle.AnyAsync(o => o.CourseId == courseId))
            throw new ApiException(409, "This course is offered in at least one cycle. Delete its offerings first.");
        Db.Courses.Remove(course); // modules, lessons and quizzes cascade
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ===================== offerings (CoursesPerCycle) =====================
    [HttpGet("offerings")]
    public async Task<IActionResult> Offerings(
        [FromQuery(Name = "category_id")] string? categoryId,
        [FromQuery(Name = "cycle_id")] string? cycleId,
        [FromQuery] string? q)
    {
        var actor = await GetActorAsync();
        IQueryable<CoursePerCycle> query = Db.CoursesPerCycle;
        if (!string.IsNullOrWhiteSpace(categoryId)) query = query.Where(o => o.Course.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(cycleId)) query = query.Where(o => o.CycleId == cycleId);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var needle = q.Trim().ToLower();
            query = query.Where(o => o.Course.CourseDescription.ToLower().Contains(needle));
        }
        return Ok(await BuildOfferingsAsync(query, actor?.Student?.StudentId));
    }

    [HttpGet("offerings/{courseId}/{cycleId}")]
    public async Task<IActionResult> GetOffering(string courseId, string cycleId)
    {
        var actor = await GetActorAsync();
        var list = await BuildOfferingsAsync(
            Db.CoursesPerCycle.Where(o => o.CourseId == courseId && o.CycleId == cycleId), actor?.Student?.StudentId);
        return Ok(list.SingleOrDefault() ?? throw new ApiException(404, "This course is not offered in that cycle"));
    }

    private static void ValidateOfferingDates(Cycle cycle, DateOnly start, DateOnly end)
    {
        if (end < start) throw new ApiException(422, "The course must end after it starts");
        if (start < cycle.CycleStartDate || end > cycle.CycleEndDate)
            throw new ApiException(422, $"Course dates must fall inside the cycle ({cycle.CycleStartDate:yyyy-MM-dd} to {cycle.CycleEndDate:yyyy-MM-dd})");
    }

    [HttpPost("offerings")]
    public async Task<IActionResult> CreateOffering(OfferingRequest req)
    {
        await RequireAdminAsync();
        if (!await Db.Courses.AnyAsync(c => c.CourseId == req.CourseId)) throw new ApiException(422, "Unknown course");
        var cycle = await Db.Cycles.FindAsync(req.CycleId) ?? throw new ApiException(422, "Unknown cycle");
        if (await Db.CoursesPerCycle.AnyAsync(o => o.CourseId == req.CourseId && o.CycleId == req.CycleId))
            throw new ApiException(409, "This course is already offered in that cycle");
        ValidateOfferingDates(cycle, req.CourseStartDate!.Value, req.CourseEndDate!.Value);

        Db.CoursesPerCycle.Add(new CoursePerCycle
        {
            CourseId = req.CourseId,
            CycleId = req.CycleId,
            CourseStartDate = req.CourseStartDate.Value,
            CourseEndDate = req.CourseEndDate.Value,
        });
        await Db.SaveChangesAsync();
        var created = await BuildOfferingsAsync(
            Db.CoursesPerCycle.Where(o => o.CourseId == req.CourseId && o.CycleId == req.CycleId), null);
        return StatusCode(201, created.Single());
    }

    [HttpPut("offerings/{courseId}/{cycleId}")]
    public async Task<IActionResult> UpdateOffering(string courseId, string cycleId, OfferingUpdateRequest req)
    {
        await RequireAdminAsync();
        var offering = await GetOfferingOr404Async(courseId, cycleId);
        var cycle = await Db.Cycles.FindAsync(cycleId) ?? throw new ApiException(404, "Cycle not found");
        ValidateOfferingDates(cycle, req.CourseStartDate!.Value, req.CourseEndDate!.Value);
        offering.CourseStartDate = req.CourseStartDate.Value;
        offering.CourseEndDate = req.CourseEndDate.Value;
        await Db.SaveChangesAsync();
        var updated = await BuildOfferingsAsync(
            Db.CoursesPerCycle.Where(o => o.CourseId == courseId && o.CycleId == cycleId), null);
        return Ok(updated.Single());
    }

    /// <summary>Removes the offering together with its enrolments, classes and attendance.</summary>
    [HttpDelete("offerings/{courseId}/{cycleId}")]
    public async Task<IActionResult> DeleteOffering(string courseId, string cycleId)
    {
        await RequireAdminAsync();
        var offering = await GetOfferingOr404Async(courseId, cycleId);
        Db.CoursesPerCycle.Remove(offering);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Replaces the teachers assigned to an offering (table TeachersPerCourse).</summary>
    [HttpPut("offerings/{courseId}/{cycleId}/teachers")]
    public async Task<IActionResult> AssignTeachers(string courseId, string cycleId, TeacherAssignRequest req)
    {
        await RequireAdminAsync();
        var offering = await Db.CoursesPerCycle.Include(o => o.Teachers)
            .FirstOrDefaultAsync(o => o.CourseId == courseId && o.CycleId == cycleId)
            ?? throw new ApiException(404, "This course is not offered in that cycle");

        var wanted = req.TeacherIds.Distinct().ToList();
        var valid = await Db.Teachers.Where(t => wanted.Contains(t.TeacherId) && t.User.IsActive)
            .Select(t => t.TeacherId).ToListAsync();
        var unknown = wanted.Except(valid).ToList();
        if (unknown.Count > 0) throw new ApiException(422, $"Unknown or inactive teacher: {string.Join(", ", unknown)}");

        var removing = offering.Teachers.Where(t => !wanted.Contains(t.TeacherId)).ToList();
        foreach (var t in removing)
        {
            var teacherId = t.TeacherId;
            if (await Db.Classes.AnyAsync(c => c.CourseId == courseId && c.CycleId == cycleId && c.TeacherId == teacherId))
                throw new ApiException(409, $"Teacher {teacherId} still has classes in this offering. Reassign or delete those classes first.");
        }
        Db.TeachersPerCourse.RemoveRange(removing);
        foreach (var newId in wanted.Where(w => offering.Teachers.All(t => t.TeacherId != w)))
            Db.TeachersPerCourse.Add(new TeacherPerCourse { CourseId = courseId, CycleId = cycleId, TeacherId = newId });
        await Db.SaveChangesAsync();

        var result = await BuildOfferingsAsync(
            Db.CoursesPerCycle.Where(o => o.CourseId == courseId && o.CycleId == cycleId), null);
        return Ok(result.Single());
    }
}
