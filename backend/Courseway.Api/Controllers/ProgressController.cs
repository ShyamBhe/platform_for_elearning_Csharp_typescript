using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api")]
public class ProgressController(AppDbContext db) : ApiBase(db)
{
    private IQueryable<Course> CoursesWithContent() =>
        Db.Courses.AsSplitQuery()
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(c => c.Quizzes);

    private async Task<CourseProgressOut> BuildAsync(AppUser user, Course course)
    {
        var uid = user.Id;
        var lessonIds = course.Modules.SelectMany(m => m.Lessons).Select(l => l.Id).ToList();
        var done = lessonIds.Count == 0
            ? new List<int>()
            : await Db.LessonProgressRows.Where(p => p.UserId == uid && lessonIds.Contains(p.LessonId))
                .Select(p => p.LessonId).ToListAsync();

        var quizzes = new List<QuizProgressOut>();
        foreach (var quiz in course.Quizzes.OrderBy(q => q.Id))
        {
            var qid = quiz.Id;
            var percents = await Db.QuizAttempts.Where(a => a.UserId == uid && a.QuizId == qid)
                .Select(a => a.Percent).ToListAsync();
            int? best = percents.Count > 0 ? percents.Max() : null;
            quizzes.Add(new QuizProgressOut(quiz.Id, quiz.Title, percents.Count, best, best is not null && best >= quiz.PassMark));
        }

        var total = lessonIds.Count;
        var percent = total == 0 ? 0 : (int)Math.Round(100.0 * done.Count / total, MidpointRounding.AwayFromZero);
        return new CourseProgressOut(course.Id, course.Title, total, done.Count, percent, done, quizzes);
    }

    [HttpGet("progress/me")]
    public async Task<IActionResult> MyProgress()
    {
        var user = await RequireUserAsync();
        var uid = user.Id;
        var ids = await Db.Enrollments.Where(e => e.UserId == uid)
            .OrderByDescending(e => e.EnrolledAt).Select(e => e.CourseId).ToListAsync();
        var courses = await CoursesWithContent().Where(c => ids.Contains(c.Id)).ToListAsync();

        var result = new List<CourseProgressOut>();
        foreach (var id in ids)
            result.Add(await BuildAsync(user, courses.First(c => c.Id == id)));
        return Ok(result);
    }

    [HttpGet("progress/courses/{courseId:int}")]
    public async Task<IActionResult> CourseProgress(int courseId)
    {
        var user = await RequireUserAsync();
        var course = await CoursesWithContent().FirstOrDefaultAsync(c => c.Id == courseId)
                     ?? throw new ApiException(404, "Course not found");
        return Ok(await BuildAsync(user, course));
    }

    private async Task<Lesson> RequireLessonAccessAsync(AppUser user, int lessonId)
    {
        var lesson = await Db.Lessons.Include(l => l.Module).FirstOrDefaultAsync(l => l.Id == lessonId)
                     ?? throw new ApiException(404, "Lesson not found");
        if (!await IsEnrolledAsync(user.Id, lesson.Module.CourseId))
            throw new ApiException(403, "Enroll in this course first");
        return lesson;
    }

    [HttpPost("lessons/{id:int}/complete")]
    public async Task<IActionResult> MarkComplete(int id)
    {
        var user = await RequireUserAsync();
        await RequireLessonAccessAsync(user, id);

        var exists = await Db.LessonProgressRows.AnyAsync(p => p.UserId == user.Id && p.LessonId == id);
        if (!exists)
        {
            Db.LessonProgressRows.Add(new LessonProgress { UserId = user.Id, LessonId = id });
            try { await Db.SaveChangesAsync(); }
            catch (DbUpdateException) { /* already completed in a parallel request */ }
        }
        return NoContent();
    }

    [HttpDelete("lessons/{id:int}/complete")]
    public async Task<IActionResult> MarkIncomplete(int id)
    {
        var user = await RequireUserAsync();
        await RequireLessonAccessAsync(user, id);

        var row = await Db.LessonProgressRows.FirstOrDefaultAsync(p => p.UserId == user.Id && p.LessonId == id);
        if (row is not null)
        {
            Db.LessonProgressRows.Remove(row);
            await Db.SaveChangesAsync();
        }
        return NoContent();
    }
}
