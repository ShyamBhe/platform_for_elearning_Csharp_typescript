using Courseway.Api.Domain;
using Courseway.Api.Dtos;

namespace Courseway.Api.Infrastructure;

public static class Mappers
{
    public static UserOut ToDto(this AppUser u) =>
        new(u.Id, u.Email, u.FullName, u.Role, u.IsActive, u.IsEmailVerified, u.CreatedAt);

    public static LessonOut ToDto(this Lesson l) =>
        new(l.Id, l.ModuleId, l.Title, l.Kind, l.VideoUrl, l.Body, l.ResourceUrl, l.Position);

    public static ModuleOut ToDto(this CourseModule m) =>
        new(m.Id, m.Title, m.Position,
            m.Lessons.OrderBy(l => l.Position).ThenBy(l => l.Id)
                .Select(l => new LessonOutline(l.Id, l.Title, l.Kind, l.Position)).ToList());

    public static AttemptResult ToDto(this QuizAttempt a) =>
        new(a.Id, a.QuizId, a.Score, a.Total, a.Percent, a.Passed, a.CreatedAt);

    public static QuizOut ToDto(this Quiz quiz, bool reveal) =>
        new(quiz.Id, quiz.CourseId, quiz.Title, quiz.PassMark,
            quiz.Questions.OrderBy(q => q.Position).ThenBy(q => q.Id)
                .Select(q => new QuestionOut(q.Id, q.Text,
                    q.Choices.OrderBy(c => c.Id)
                        .Select(c => new ChoiceOut(c.Id, c.Text, reveal ? c.IsCorrect : null)).ToList()))
                .ToList());

    /// <summary>Translated to SQL: instructor name and lesson count are computed by the database.</summary>
    public static IQueryable<CourseOut> ProjectOut(this IQueryable<Course> courses) =>
        courses.Select(c => new CourseOut(
            c.Id, c.Title, c.Description, c.Level, c.IsPublished, c.InstructorId,
            c.Instructor.FullName, c.Modules.Sum(m => m.Lessons.Count), false, c.CreatedAt));
}
