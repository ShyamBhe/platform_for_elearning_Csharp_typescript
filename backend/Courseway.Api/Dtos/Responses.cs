namespace Courseway.Api.Dtos;

// JSON is written in snake_case (see Program.cs), so these match frontend/src/types.ts exactly.
// Dates are "2026-12-31", times are "09:30:00".

// ---------- accounts ----------
public record MeOut(int Id, string Email, string Role, string Name, string? StudentId, string? TeacherId);

public record MessageOut(string Message);

public record TokenOut(string AccessToken, string TokenType, MeOut User);

// ---------- catalog ----------
public record CategoryOut(string CategoryId, string CategoryDescription, int CourseCount);

public record CycleOut(
    string CycleId, string CycleDescription, DateOnly CycleStartDate, DateOnly CycleEndDate,
    DateOnly? VacationStartDate, DateOnly? VacationEndDate);

public record CourseOut(
    string CourseId, string CourseDescription, string Abstract, string Bibliography,
    string CategoryId, string CategoryDescription);

public record CourseListItem(
    string CourseId, string CourseDescription, string CategoryId, string CategoryDescription, int OfferingCount);

public record TeacherRef(string TeacherId, string TeacherName);

public record OfferingOut(
    string CourseId, string CycleId, string CourseDescription, string CategoryId, string CategoryDescription,
    string CycleDescription, DateOnly CourseStartDate, DateOnly CourseEndDate,
    List<TeacherRef> Teachers, int EnrolledCount, string? EnrollmentStatus);

public record LessonOutline(int LessonId, string Title, string Kind, int Position);

public record ModuleOut(int ModuleId, string Title, int Position, List<LessonOutline> Lessons);

public record QuizSummary(int QuizId, string Title, int PassMark);

public record CourseDetailOut(
    CourseOut Course, List<OfferingOut> Offerings, List<ModuleOut> Modules, List<QuizSummary> Quizzes);

// ---------- enrollments, classes, attendance ----------
public record EnrollmentOut(
    string CourseId, string CycleId, string StudentId, DateOnly EnrollmentDate, bool Cancelled, string? CancellationReason);

public record MyEnrollmentOut(
    string CourseId, string CycleId, string CourseDescription, string CycleDescription,
    DateOnly CourseStartDate, DateOnly CourseEndDate, DateOnly EnrollmentDate, bool Cancelled, string? CancellationReason,
    int TotalLessons, int CompletedLessons, int LessonPercent, int ClassesHeld, int ClassesAttended,
    List<QuizProgressOut> Quizzes);

public record ClassOut(
    string CourseId, string CycleId, int ClassNo, string TeacherId, string TeacherName,
    string ClassTitle, DateOnly ClassDate, TimeOnly StartTime, TimeOnly EndTime);

public record MyClassOut(
    string CourseId, string CycleId, int ClassNo, string CourseDescription, string TeacherName,
    string ClassTitle, DateOnly ClassDate, TimeOnly StartTime, TimeOnly EndTime, bool Attended);

public record AttendanceRow(string StudentId, string StudentName, bool Present, TimeOnly? TimeArrive, TimeOnly? TimeLeave);

public record RosterRow(
    string StudentId, string StudentName, string Email, DateOnly EnrollmentDate, bool Cancelled,
    string? CancellationReason, int LessonPercent, int ClassesAttended, int ClassesHeld, int? BestQuizPercent);

// ---------- learning content ----------
public record LessonOut(
    int LessonId, int ModuleId, string Title, string Kind, string? VideoUrl, string Body, string? ResourceUrl, int Position);

public record ChoiceOut(int ChoiceId, string Text, bool? IsCorrect);

public record QuestionOut(int QuestionId, string Text, List<ChoiceOut> Choices);

public record QuizOut(int QuizId, string CourseId, string Title, int PassMark, List<QuestionOut> Questions);

public record AttemptResult(int AttemptId, int QuizId, int Score, int Total, int Percent, bool Passed, DateTime CreatedAt);

public record AttemptReview(AttemptResult Attempt, Dictionary<int, int> CorrectChoiceIds);

public record QuizProgressOut(int QuizId, string Title, int Attempts, int? BestPercent, bool Passed);

public record CourseProgressOut(
    string CourseId, int TotalLessons, int CompletedLessons, int Percent,
    List<int> CompletedLessonIds, List<QuizProgressOut> Quizzes);

// ---------- admin ----------
public record TeacherOut(string TeacherId, string TeacherName, string Email, string? PhoneNo, int UserId, bool IsActive);

public record StudentOut(
    string StudentId, string StudentName, string Email, DateOnly BirthDate, string? PhoneNo, int UserId, bool IsActive);

public record TopOffering(string CourseId, string CycleId, string CourseDescription, int Enrolled);

public record AdminStatsOut(
    int Students, int Teachers, int Courses, int Cycles, int Offerings,
    int ActiveEnrollments, int CancelledEnrollments, int ClassesHeld, int UpcomingClasses, int AttendanceRate,
    int LessonsCompleted, int QuizAttempts, int QuizPassRate,
    List<TopOffering> TopOfferings, List<StudentOut> RecentStudents);
