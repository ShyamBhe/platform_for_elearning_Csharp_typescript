using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

/// <summary>Course content (modules, lessons with videos and materials) and the student's lesson progress.</summary>
[Route("api")]
public class ContentController(AppDbContext db) : ApiBase(db)
{
    private async Task<CourseModule> LoadModuleAsync(int id) =>
        await Db.Modules.Include(m => m.Lessons).FirstOrDefaultAsync(m => m.ModuleId == id)
        ?? throw new ApiException(404, "Module not found");

    private async Task<Lesson> LoadLessonAsync(int id) =>
        await Db.Lessons.Include(l => l.Module).FirstOrDefaultAsync(l => l.LessonId == id)
        ?? throw new ApiException(404, "Lesson not found");

    // ---------- modules ----------
    [HttpPost("courses/{courseId}/modules")]
    public async Task<IActionResult> AddModule(string courseId, ModuleRequest req)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageCourseAsync(actor, courseId);
        await GetCourseOr404Async(courseId);

        var position = req.Position ?? await Db.Modules.CountAsync(m => m.CourseId == courseId);
        var module = new CourseModule { CourseId = courseId, Title = req.Title.Trim(), Position = position };
        Db.Modules.Add(module);
        await Db.SaveChangesAsync();
        return StatusCode(201, module.ToDto());
    }

    [HttpPut("modules/{id:int}")]
    public async Task<IActionResult> UpdateModule(int id, ModuleRequest req)
    {
        var actor = await RequireStaffAsync();
        var module = await LoadModuleAsync(id);
        await EnsureCanManageCourseAsync(actor, module.CourseId);

        module.Title = req.Title.Trim();
        if (req.Position is not null) module.Position = req.Position.Value;
        await Db.SaveChangesAsync();
        return Ok(module.ToDto());
    }

    [HttpDelete("modules/{id:int}")]
    public async Task<IActionResult> DeleteModule(int id)
    {
        var actor = await RequireStaffAsync();
        var module = await LoadModuleAsync(id);
        await EnsureCanManageCourseAsync(actor, module.CourseId);
        Db.Modules.Remove(module);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- lessons ----------
    [HttpPost("modules/{moduleId:int}/lessons")]
    public async Task<IActionResult> AddLesson(int moduleId, LessonRequest req)
    {
        var actor = await RequireStaffAsync();
        var module = await LoadModuleAsync(moduleId);
        await EnsureCanManageCourseAsync(actor, module.CourseId);

        var lesson = new Lesson
        {
            ModuleId = module.ModuleId,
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
        var actor = await RequireActorAsync();
        var lesson = await LoadLessonAsync(id);
        if (!await CanViewCourseContentAsync(actor, lesson.Module.CourseId))
            throw new ApiException(403, "Enroll in this course to view its lessons");
        return Ok(lesson.ToDto());
    }

    [HttpPut("lessons/{id:int}")]
    public async Task<IActionResult> UpdateLesson(int id, LessonUpdateRequest req)
    {
        var actor = await RequireStaffAsync();
        var lesson = await LoadLessonAsync(id);
        await EnsureCanManageCourseAsync(actor, lesson.Module.CourseId);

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
        var actor = await RequireStaffAsync();
        var lesson = await LoadLessonAsync(id);
        await EnsureCanManageCourseAsync(actor, lesson.Module.CourseId);
        Db.Lessons.Remove(lesson);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- progress (students) ----------
    [HttpGet("progress/courses/{courseId}")]
    public async Task<IActionResult> CourseProgress(string courseId)
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;
        await GetCourseOr404Async(courseId);
        var (total, done) = await LessonProgressAsync(sid, courseId);
        var quizzes = await QuizProgressAsync(sid, courseId);
        return Ok(new CourseProgressOut(courseId, total, done.Count, Percent(done.Count, total), done, quizzes));
    }

    [HttpPost("lessons/{id:int}/complete")]
    public async Task<IActionResult> MarkComplete(int id)
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;
        var lesson = await LoadLessonAsync(id);
        if (!await IsActivelyEnrolledInCourseAsync(sid, lesson.Module.CourseId))
            throw new ApiException(403, "Enroll in this course first");

        if (!await Db.LessonProgressRows.AnyAsync(p => p.StudentId == sid && p.LessonId == id))
        {
            Db.LessonProgressRows.Add(new LessonProgress { StudentId = sid, LessonId = id });
            try { await Db.SaveChangesAsync(); }
            catch (DbUpdateException) { /* already completed in a parallel request */ }
        }
        return NoContent();
    }

    [HttpDelete("lessons/{id:int}/complete")]
    public async Task<IActionResult> MarkIncomplete(int id)
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;
        var row = await Db.LessonProgressRows.FirstOrDefaultAsync(p => p.StudentId == sid && p.LessonId == id);
        if (row is not null)
        {
            Db.LessonProgressRows.Remove(row);
            await Db.SaveChangesAsync();
        }
        return NoContent();
    }
}
