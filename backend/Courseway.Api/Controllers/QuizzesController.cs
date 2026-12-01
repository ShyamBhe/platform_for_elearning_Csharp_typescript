using Courseway.Api.Data;
using Courseway.Api.Domain;
using Courseway.Api.Dtos;
using Courseway.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Controllers;

[Route("api")]
public class QuizzesController(AppDbContext db) : ApiBase(db)
{
    private async Task<Quiz> LoadQuizAsync(int id) =>
        await Db.Quizzes.Include(q => q.Questions).ThenInclude(q => q.Choices).FirstOrDefaultAsync(q => q.Id == id)
        ?? throw new ApiException(404, "Quiz not found");

    private static void Validate(QuizRequest req)
    {
        for (var i = 0; i < req.Questions.Count; i++)
        {
            if (req.Questions[i].Choices.Count(c => c.IsCorrect) != 1)
                throw new ApiException(422, $"Question {i + 1} must have exactly one correct choice");
        }
    }

    private static List<Question> BuildQuestions(QuizRequest req) =>
        req.Questions.Select((q, i) => new Question
        {
            Text = q.Text,
            Position = i,
            Choices = q.Choices.Select(c => new Choice { Text = c.Text, IsCorrect = c.IsCorrect }).ToList(),
        }).ToList();

    [HttpPost("courses/{courseId:int}/quizzes")]
    public async Task<IActionResult> Create(int courseId, QuizRequest req)
    {
        var user = await RequireStaffAsync();
        var course = await GetCourseOr404Async(courseId);
        EnsureCanEdit(user, course);
        Validate(req);

        var quiz = new Quiz
        {
            CourseId = course.Id,
            Title = req.Title.Trim(),
            PassMark = req.PassMark,
            Questions = BuildQuestions(req),
        };
        Db.Quizzes.Add(quiz);
        await Db.SaveChangesAsync();
        return StatusCode(201, quiz.ToDto(reveal: true));
    }

    [HttpPut("quizzes/{id:int}")]
    public async Task<IActionResult> Replace(int id, QuizRequest req)
    {
        var user = await RequireStaffAsync();
        var quiz = await LoadQuizAsync(id);
        var course = await GetCourseOr404Async(quiz.CourseId);
        EnsureCanEdit(user, course);
        Validate(req);

        Db.Questions.RemoveRange(quiz.Questions); // choices are removed with them
        var fresh = BuildQuestions(req);
        foreach (var q in fresh) q.QuizId = quiz.Id;
        Db.Questions.AddRange(fresh);
        quiz.Title = req.Title.Trim();
        quiz.PassMark = req.PassMark;
        await Db.SaveChangesAsync();

        var result = new Quiz { Id = quiz.Id, CourseId = quiz.CourseId, Title = quiz.Title, PassMark = quiz.PassMark, Questions = fresh };
        return Ok(result.ToDto(reveal: true));
    }

    [HttpDelete("quizzes/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await RequireStaffAsync();
        var quiz = await Db.Quizzes.FindAsync(id) ?? throw new ApiException(404, "Quiz not found");
        var course = await GetCourseOr404Async(quiz.CourseId);
        EnsureCanEdit(user, course);
        Db.Quizzes.Remove(quiz);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("quizzes/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var user = await RequireUserAsync();
        var quiz = await LoadQuizAsync(id);
        var course = await GetCourseOr404Async(quiz.CourseId);

        var editor = CanEdit(user, course);
        if (!(editor || (course.IsPublished && await IsEnrolledAsync(user.Id, course.Id))))
            throw new ApiException(403, "Enroll in this course to take its quizzes");

        return Ok(quiz.ToDto(reveal: editor)); // students never receive the correct answers
    }

    [HttpPost("quizzes/{id:int}/attempts")]
    public async Task<IActionResult> Submit(int id, AttemptRequest req)
    {
        var user = await RequireUserAsync();
        var quiz = await LoadQuizAsync(id);
        if (!await IsEnrolledAsync(user.Id, quiz.CourseId))
            throw new ApiException(403, "Enroll in this course to take its quizzes");

        var score = 0;
        var correct = new Dictionary<int, int>();
        foreach (var question in quiz.Questions)
        {
            var right = question.Choices.FirstOrDefault(c => c.IsCorrect);
            if (right is null) continue;
            correct[question.Id] = right.Id;
            if (req.Answers.TryGetValue(question.Id, out var picked) && picked == right.Id) score++;
        }

        var total = quiz.Questions.Count;
        var percent = total == 0 ? 0 : (int)Math.Round(100.0 * score / total, MidpointRounding.AwayFromZero);
        var attempt = new QuizAttempt
        {
            UserId = user.Id, QuizId = quiz.Id, Score = score, Total = total,
            Percent = percent, Passed = percent >= quiz.PassMark,
        };
        Db.QuizAttempts.Add(attempt);
        await Db.SaveChangesAsync();

        return StatusCode(201, new AttemptReview(attempt.ToDto(), correct));
    }

    [HttpGet("quizzes/{id:int}/attempts/me")]
    public async Task<IActionResult> MyAttempts(int id)
    {
        var user = await RequireUserAsync();
        if (!await Db.Quizzes.AnyAsync(q => q.Id == id)) throw new ApiException(404, "Quiz not found");
        var uid = user.Id;
        var attempts = await Db.QuizAttempts.Where(a => a.QuizId == id && a.UserId == uid)
            .OrderByDescending(a => a.CreatedAt).ToListAsync();
        return Ok(attempts.Select(a => a.ToDto()).ToList());
    }
}
