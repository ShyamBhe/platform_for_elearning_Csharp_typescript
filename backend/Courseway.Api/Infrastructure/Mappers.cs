using Courseway.Api.Domain;
using Courseway.Api.Dtos;

namespace Courseway.Api.Infrastructure;

public static class Mappers
{
    public static CourseOut ToDto(this Course c) =>
        new(c.CourseId, c.CourseDescription, c.Abstract, c.Bibliography, c.CategoryId, c.Category.CategoryDescription);

    public static CycleOut ToDto(this Cycle c) =>
        new(c.CycleId, c.CycleDescription, c.CycleStartDate, c.CycleEndDate, c.VacationStartDate, c.VacationEndDate);

    public static LessonOut ToDto(this Lesson l) =>
        new(l.LessonId, l.ModuleId, l.Title, l.Kind, l.VideoUrl, l.Body, l.ResourceUrl, l.Position);

    public static ModuleOut ToDto(this CourseModule m) =>
        new(m.ModuleId, m.Title, m.Position,
            m.Lessons.OrderBy(l => l.Position).ThenBy(l => l.LessonId)
                .Select(l => new LessonOutline(l.LessonId, l.Title, l.Kind, l.Position)).ToList());

    public static AttemptResult ToDto(this QuizAttempt a) =>
        new(a.AttemptId, a.QuizId, a.Score, a.Total, a.Percent, a.Passed, a.CreatedAt);

    public static QuizOut ToDto(this Quiz quiz, bool reveal) =>
        new(quiz.QuizId, quiz.CourseId, quiz.Title, quiz.PassMark,
            quiz.Questions.OrderBy(q => q.Position).ThenBy(q => q.QuestionId)
                .Select(q => new QuestionOut(q.QuestionId, q.Text,
                    q.Choices.OrderBy(c => c.ChoiceId)
                        .Select(c => new ChoiceOut(c.ChoiceId, c.Text, reveal ? c.IsCorrect : null)).ToList()))
                .ToList());

    /// <summary>Needs the Teacher navigation to be loaded.</summary>
    public static ClassOut ToDto(this ClassSession c) =>
        new(c.CourseId, c.CycleId, c.ClassNo, c.TeacherId, c.Teacher.TeacherName,
            c.ClassTitle, c.ClassDate, c.StartTime, c.EndTime);
}
