using Courseway.Api.Data;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api/account")]
public class AccountController(AppDbContext db) : ApiBase(db)
{
    [HttpGet("me/export")]
    public async Task<IActionResult> Export()
    {
        var user = await RequireUserAsync();
        var enrollments = await Db.Enrollments
            .Where(e => e.UserId == user.Id)
            .Select(e => new { e.CourseId, e.EnrolledAt, CourseTitle = e.Course.Title })
            .ToListAsync();
        var lessonProgress = await Db.LessonProgressRows
            .Where(p => p.UserId == user.Id)
            .Select(p => new { p.LessonId, p.CompletedAt, LessonTitle = p.Lesson.Title })
            .ToListAsync();
        var quizAttempts = await Db.QuizAttempts
            .Where(a => a.UserId == user.Id)
            .Select(a => new
            {
                a.QuizId, QuizTitle = a.Quiz.Title, a.Score, a.Total, a.Percent, a.Passed, a.CreatedAt,
            })
            .ToListAsync();
        var instructorCourses = await Db.Courses
            .AsSplitQuery()
            .Where(c => c.InstructorId == user.Id)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Include(c => c.Quizzes).ThenInclude(q => q.Questions).ThenInclude(q => q.Choices)
            .ToListAsync();

        return Ok(new
        {
            user = new { user.Id, user.Email, user.FullName, user.Role, user.CreatedAt },
            enrollments,
            lessonProgress,
            quizAttempts,
            instructorCourses = instructorCourses.Select(course => new
            {
                course.Id,
                course.Title,
                course.Description,
                course.Level,
                course.IsPublished,
                modules = course.Modules.OrderBy(module => module.Position).Select(module => new
                {
                    module.Id,
                    module.Title,
                    module.Position,
                    lessons = module.Lessons.OrderBy(lesson => lesson.Position).Select(lesson => new
                    {
                        lesson.Id,
                        lesson.Title,
                        lesson.Kind,
                        lesson.VideoUrl,
                        lesson.Body,
                        lesson.ResourceUrl,
                        lesson.Position,
                    }),
                }),
                quizzes = course.Quizzes.Select(quiz => new
                {
                    quiz.Id,
                    quiz.Title,
                    quiz.PassMark,
                    questions = quiz.Questions.OrderBy(question => question.Position).Select(question => new
                    {
                        question.Id,
                        question.Text,
                        question.Position,
                        choices = question.Choices.Select(choice => new { choice.Id, choice.Text, choice.IsCorrect }),
                    }),
                }),
            }),
        });
    }

    [HttpDelete("me")]
    public async Task<IActionResult> Delete(DeleteAccountRequest req)
    {
        var user = await RequireUserAsync();
        if (user.Role == "admin")
            throw new ApiException(403, "Administrator accounts must be managed by another administrator");
        if (!Passwords.Verify(req.Password, user.HashedPassword))
            throw new ApiException(400, "The password is incorrect");
        if (await Db.Courses.AnyAsync(c => c.InstructorId == user.Id))
            throw new ApiException(409, "Contact an administrator to transfer or remove your instructor courses before deleting this account");

        Db.Users.Remove(user);
        await Db.SaveChangesAsync();
        return NoContent();
    }
}
