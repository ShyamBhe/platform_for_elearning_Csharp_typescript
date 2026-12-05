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
        await Db.Quizzes.Include(q => q.Questions).ThenInclude(q => q.Choices).FirstOrDefaultAsync(q => q.QuizId == id)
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

    [HttpPost("courses/{courseId}/quizzes")]
    public async Task<IActionResult> Create(string courseId, QuizRequest req)
    {
        var actor = await RequireStaffAsync();
        await EnsureCanManageCourseAsync(actor, courseId);
        await GetCourseOr404Async(courseId);
        Validate(req);

        var quiz = new Quiz
        {
            CourseId = courseId,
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
        var actor = await RequireStaffAsync();
        var quiz = await LoadQuizAsync(id);
        await EnsureCanManageCourseAsync(actor, quiz.CourseId);
        Validate(req);

        Db.Questions.RemoveRange(quiz.Questions); // choices are removed with them
        var fresh = BuildQuestions(req);
        foreach (var q in fresh) q.QuizId = quiz.QuizId;
        Db.Questions.AddRange(fresh);
        quiz.Title = req.Title.Trim();
        quiz.PassMark = req.PassMark;
        await Db.SaveChangesAsync();

        var result = new Quiz { QuizId = quiz.QuizId, CourseId = quiz.CourseId, Title = quiz.Title, PassMark = quiz.PassMark, Questions = fresh };
        return Ok(result.ToDto(reveal: true));
    }

    [HttpDelete("quizzes/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var actor = await RequireStaffAsync();
        var quiz = await Db.Quizzes.FindAsync(id) ?? throw new ApiException(404, "Quiz not found");
        await EnsureCanManageCourseAsync(actor, quiz.CourseId);
        Db.Quizzes.Remove(quiz);
        await Db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("quizzes/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var actor = await RequireActorAsync();
        var quiz = await LoadQuizAsync(id);
        var manager = await CanManageCourseAsync(actor, quiz.CourseId);
        if (!manager && !await CanViewCourseContentAsync(actor, quiz.CourseId))
            throw new ApiException(403, "Enroll in this course to take its quizzes");

        return Ok(quiz.ToDto(reveal: manager)); // students never receive the correct answers
    }

    [HttpPost("quizzes/{id:int}/attempts")]
    public async Task<IActionResult> Submit(int id, AttemptRequest req)
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;
        var quiz = await LoadQuizAsync(id);
        if (!await IsActivelyEnrolledInCourseAsync(sid, quiz.CourseId))
            throw new ApiException(403, "Enroll in this course to take its quizzes");

        var score = 0;
        var correct = new Dictionary<int, int>();
        foreach (var question in quiz.Questions)
        {
            var right = question.Choices.FirstOrDefault(c => c.IsCorrect);
            if (right is null) continue;
            correct[question.QuestionId] = right.ChoiceId;
            if (req.Answers.TryGetValue(question.QuestionId, out var picked) && picked == right.ChoiceId) score++;
        }

        var total = quiz.Questions.Count;
        var percent = Percent(score, total);
        var attempt = new QuizAttempt
        {
            StudentId = sid, QuizId = quiz.QuizId, Score = score, Total = total,
            Percent = percent, Passed = percent >= quiz.PassMark,
        };
        Db.QuizAttempts.Add(attempt);
        await Db.SaveChangesAsync();

        return StatusCode(201, new AttemptReview(attempt.ToDto(), correct));
    }

    [HttpGet("quizzes/{id:int}/attempts/me")]
    public async Task<IActionResult> MyAttempts(int id)
    {
        var actor = await RequireStudentAsync();
        var sid = actor.Student!.StudentId;
        if (!await Db.Quizzes.AnyAsync(q => q.QuizId == id)) throw new ApiException(404, "Quiz not found");
        var attempts = await Db.QuizAttempts.Where(a => a.QuizId == id && a.StudentId == sid)
            .OrderByDescending(a => a.CreatedAt).ToListAsync();
        return Ok(attempts.Select(a => a.ToDto()).ToList());
    }
}
