using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api")]
public class ContentController(AppDbContext db) : ApiBase(db)
{
    private async Task<CourseModule> LoadModuleAsync(int id) =>
        await Db.Modules.Include(m => m.Course).Include(m => m.Lessons).FirstOrDefaultAsync(m => m.Id == id)
        ?? throw new ApiException(404, "Module not found");

    private async Task<Lesson> LoadLessonAsync(int id) =>
        await Db.Lessons.Include(l => l.Module).ThenInclude(m => m.Course).FirstOrDefaultAsync(l => l.Id == id)
        ?? throw new ApiException(404, "Lesson not found");

    // ---------- modules ----------
    [HttpPost("courses/{courseId:int}/modules")]
    public async Task<IActionResult> AddModule(int courseId, ModuleRequest req)
    {
        var user = await RequireStaffAsync();
        var course = await GetCourseOr404Async(courseId);
        EnsureCanEdit(user, course);

        var position = req.Position ?? await Db.Modules.CountAsync(m => m.CourseId == courseId);
        var module = new CourseModule { CourseId = courseId, Title = req.Title.Trim(), Position = position };
        Db.Modules.Add(module);
        await Db.SaveChangesAsync();
        return StatusCode(201, module.ToDto());
    }

    [HttpPut("modules/{id:int}")]
    public async Task<IActionResult> UpdateModule(int id, ModuleRequest req)
    {
        var user = await RequireStaffAsync();
        var module = await LoadModuleAsync(id);
        EnsureCanEdit(user, module.Course);

        module.Title = req.Title.Trim();
        if (req.Position is not null) module.Position = req.Position.Value;
        await Db.SaveChangesAsync();
        return Ok(module.ToDto());
    }

    [HttpDelete("modules/{id:int}")]
    public async Task<IActionResult> DeleteModule(int id)
    {
        var user = await RequireStaffAsync();
        var module = await LoadModuleAsync(id);
        EnsureCanEdit(user, module.Course);
        Db.Modules.Remove(module);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- lessons ----------
    [HttpPost("modules/{moduleId:int}/lessons")]
    public async Task<IActionResult> AddLesson(int moduleId, LessonRequest req)
    {
        var user = await RequireStaffAsync();
        var module = await LoadModuleAsync(moduleId);
        EnsureCanEdit(user, module.Course);

        var lesson = new Lesson
        {
            ModuleId = module.Id,
            Title = req.Title.Trim(),
            Kind = req.Kind,
            VideoUrl = req.VideoUrl,
            Body = req.Body,
            ResourceUrl = req.ResourceUrl,
            Position = req.Position ?? module.Lessons.Count,
        };
        Db.Lessons.Add(lesson);
        await Db.SaveChangesAsync();
        return StatusCode(201, lesson.ToDto());
    }

    [HttpGet("lessons/{id:int}")]
    public async Task<IActionResult> GetLesson(int id)
    {
        var user = await RequireUserAsync();
        var lesson = await LoadLessonAsync(id);
        var course = lesson.Module.Course;

        var allowed = CanEdit(user, course) || (course.IsPublished && await IsEnrolledAsync(user.Id, course.Id));
        if (!allowed) throw new ApiException(403, "Enroll in this course to view its lessons");
        return Ok(lesson.ToDto());
    }

    [HttpPut("lessons/{id:int}")]
    public async Task<IActionResult> UpdateLesson(int id, LessonUpdateRequest req)
    {
        var user = await RequireStaffAsync();
        var lesson = await LoadLessonAsync(id);
        EnsureCanEdit(user, lesson.Module.Course);

        if (req.Title is not null) lesson.Title = req.Title.Trim();
        if (req.Kind is not null) lesson.Kind = req.Kind;
        if (req.Body is not null) lesson.Body = req.Body;
        if (req.Position is not null) lesson.Position = req.Position.Value;
        if (req.VideoUrlSet) lesson.VideoUrl = req.VideoUrl;
        if (req.ResourceUrlSet) lesson.ResourceUrl = req.ResourceUrl;
        await Db.SaveChangesAsync();
        return Ok(lesson.ToDto());
    }

    [HttpDelete("lessons/{id:int}")]
    public async Task<IActionResult> DeleteLesson(int id)
    {
        var user = await RequireStaffAsync();
        var lesson = await LoadLessonAsync(id);
        EnsureCanEdit(user, lesson.Module.Course);
        Db.Lessons.Remove(lesson);
        await Db.SaveChangesAsync();
        return NoContent();
    }
}
