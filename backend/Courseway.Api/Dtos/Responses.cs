namespace Courseway.Api.Dtos;

// JSON is written in snake_case (see Program.cs), so these match frontend/src/types.ts exactly.

public record UserOut(int Id, string Email, string FullName, string Role, bool IsActive, bool IsEmailVerified, DateTime CreatedAt);

public record TokenOut(string AccessToken, string TokenType, UserOut User);

public record CourseOut(
    int Id, string Title, string Description, string Level, bool IsPublished,
    int InstructorId, string InstructorName, int LessonCount, bool Enrolled, DateTime CreatedAt);

public record LessonOutline(int Id, string Title, string Kind, int Position);

public record ModuleOut(int Id, string Title, int Position, List<LessonOutline> Lessons);

public record QuizSummary(int Id, string Title, int PassMark);

public record CourseDetailOut(
    int Id, string Title, string Description, string Level, bool IsPublished,
    int InstructorId, string InstructorName, int LessonCount, bool Enrolled, DateTime CreatedAt,
    List<ModuleOut> Modules, List<QuizSummary> Quizzes)
    : CourseOut(Id, Title, Description, Level, IsPublished, InstructorId, InstructorName, LessonCount, Enrolled, CreatedAt);

public record LessonOut(
    int Id, int ModuleId, string Title, string Kind, string? VideoUrl, string Body, string? ResourceUrl, int Position);

public record ChoiceOut(int Id, string Text, bool? IsCorrect);

public record QuestionOut(int Id, string Text, List<ChoiceOut> Choices);

public record QuizOut(int Id, int CourseId, string Title, int PassMark, List<QuestionOut> Questions);

public record AttemptResult(int Id, int QuizId, int Score, int Total, int Percent, bool Passed, DateTime CreatedAt);

public record AttemptReview(AttemptResult Attempt, Dictionary<int, int> CorrectChoiceIds);

public record QuizProgressOut(int QuizId, string Title, int Attempts, int? BestPercent, bool Passed);

public record CourseProgressOut(
    int CourseId, string Title, int TotalLessons, int CompletedLessons, int Percent,
    List<int> CompletedLessonIds, List<QuizProgressOut> Quizzes);

public record TopCourse(int CourseId, string Title, int Enrollments);

public record AdminStatsOut(
    int Users, int Students, int Instructors, int Admins, int Courses, int PublishedCourses,
    int Enrollments, int LessonsCompleted, int QuizAttempts, int QuizPassRate,
    List<TopCourse> TopCourses, List<UserOut> RecentUsers);
