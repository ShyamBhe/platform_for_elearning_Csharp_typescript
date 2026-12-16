namespace Courseway.Api.Domain;

// =====================================================================================
// IDENTITY (extension): login accounts. Students and Teachers each point to one account.
// =====================================================================================
public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string HashedPassword { get; set; } = "";
    public string Role { get; set; } = "student"; // student | teacher | admin
    public bool IsActive { get; set; } = true;
    public bool IsEmailVerified { get; set; } = true;
    public string? VerificationTokenHash { get; set; }
    public DateTimeOffset? VerificationTokenExpiresAt { get; set; }
    public string? PasswordResetTokenHash { get; set; }
    public DateTimeOffset? PasswordResetTokenExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// =====================================================================================
// CORE MODEL: the 10 tables of the reference diagram (names, columns and keys as drawn).
// Keys are Varchar(10) codes; several tables use composite primary keys.
// =====================================================================================
public class Student
{
    public string StudentId { get; set; } = "";          // PK, varchar(10)
    public string StudentName { get; set; } = "";        // varchar(100)
    public string Email { get; set; } = "";              // varchar(100)
    public DateOnly BirthDate { get; set; }
    public string? PhoneNo { get; set; }                 // varchar(30), optional
    public int UserId { get; set; }                      // extension: login account
    public AppUser User { get; set; } = null!;
}

public class Teacher
{
    public string TeacherId { get; set; } = "";          // PK, varchar(10)
    public string TeacherName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNo { get; set; }                 // varchar(100), optional
    public int UserId { get; set; }                      // extension: login account
    public AppUser User { get; set; } = null!;
}

public class Category
{
    public string CategoryId { get; set; } = "";         // PK
    public string CategoryDescription { get; set; } = "";
    public List<Course> Courses { get; set; } = new();
}

public class Course
{
    public string CourseId { get; set; } = "";           // PK
    public string CourseDescription { get; set; } = "";  // varchar(100)
    public string Abstract { get; set; } = "";           // text(1000)
    public string Bibliography { get; set; } = "";       // text(1000)
    public string CategoryId { get; set; } = "";         // FK to Categories
    public Category Category { get; set; } = null!;

    public List<CoursePerCycle> Offerings { get; set; } = new();
    public List<CourseModule> Modules { get; set; } = new();   // extension: learning content
    public List<Quiz> Quizzes { get; set; } = new();           // extension: quizzes
}

public class Cycle
{
    public string CycleId { get; set; } = "";            // PK
    public string CycleDescription { get; set; } = "";
    public DateOnly CycleStartDate { get; set; }
    public DateOnly CycleEndDate { get; set; }
    public DateOnly? VacationStartDate { get; set; }
    public DateOnly? VacationEndDate { get; set; }
}

/// <summary>Table CoursesPerCycle: a course offered in a cycle (PK: CourseId + CycleId).</summary>
public class CoursePerCycle
{
    public string CourseId { get; set; } = "";
    public Course Course { get; set; } = null!;
    public string CycleId { get; set; } = "";
    public Cycle Cycle { get; set; } = null!;
    public DateOnly CourseStartDate { get; set; }
    public DateOnly CourseEndDate { get; set; }

    public List<TeacherPerCourse> Teachers { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();
    public List<ClassSession> Classes { get; set; } = new();
}

/// <summary>Table TeachersPerCourse (PK: CourseId + CycleId + TeacherId).</summary>
public class TeacherPerCourse
{
    public string CourseId { get; set; } = "";
    public string CycleId { get; set; } = "";
    public string TeacherId { get; set; } = "";
    public CoursePerCycle Offering { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
}

/// <summary>Table Enrollments (PK: CourseId + CycleId + StudentId).</summary>
public class Enrollment
{
    public string CourseId { get; set; } = "";
    public string CycleId { get; set; } = "";
    public string StudentId { get; set; } = "";
    public DateOnly EnrollmentDate { get; set; }
    public bool Cancelled { get; set; }
    public string? CancellationReason { get; set; }      // varchar(100), optional
    public CoursePerCycle Offering { get; set; } = null!;
    public Student Student { get; set; } = null!;
}

/// <summary>Table Classes: one scheduled class of an offering (PK: CourseId + CycleId + ClassNo).</summary>
public class ClassSession
{
    public string CourseId { get; set; } = "";
    public string CycleId { get; set; } = "";
    public int ClassNo { get; set; }
    public string TeacherId { get; set; } = "";
    public Teacher Teacher { get; set; } = null!;
    public string ClassTitle { get; set; } = "";
    public DateOnly ClassDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public CoursePerCycle Offering { get; set; } = null!;
    public List<Attendance> Attendance { get; set; } = new();
}

/// <summary>Table Attendance (PK: CourseId + CycleId + ClassNo + StudentId). A row means "was present".</summary>
public class Attendance
{
    public string CourseId { get; set; } = "";
    public string CycleId { get; set; } = "";
    public int ClassNo { get; set; }
    public string StudentId { get; set; } = "";
    public TimeOnly? TimeArrive { get; set; }
    public TimeOnly? TimeLeave { get; set; }
    public ClassSession Class { get; set; } = null!;
    public Student Student { get; set; } = null!;
}

// =====================================================================================
// LEARNING CONTENT (extension): lessons, videos, materials, quizzes and progress.
// Content belongs to a Course, so it is shared by every cycle the course is offered in.
// =====================================================================================
public class CourseModule
{
    public int ModuleId { get; set; }
    public string CourseId { get; set; } = "";
    public Course Course { get; set; } = null!;
    public string Title { get; set; } = "";
    public int Position { get; set; }
    public List<Lesson> Lessons { get; set; } = new();
}

public class Lesson
{
    public int LessonId { get; set; }
    public int ModuleId { get; set; }
    public CourseModule Module { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Kind { get; set; } = "reading";        // video | reading
    public string? VideoUrl { get; set; }
    public string Body { get; set; } = "";
    public string? ResourceUrl { get; set; }
    public int Position { get; set; }
}

public class LessonProgress
{
    public string StudentId { get; set; } = "";
    public Student Student { get; set; } = null!;
    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}

public class Quiz
{
    public int QuizId { get; set; }
    public string CourseId { get; set; } = "";
    public Course Course { get; set; } = null!;
    public string Title { get; set; } = "";
    public int PassMark { get; set; } = 70;              // percent
    public List<Question> Questions { get; set; } = new();
}

public class Question
{
    public int QuestionId { get; set; }
    public int QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
    public string Text { get; set; } = "";
    public int Position { get; set; }
    public List<Choice> Choices { get; set; } = new();
}

public class Choice
{
    public int ChoiceId { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public string Text { get; set; } = "";
    public bool IsCorrect { get; set; }
}

public class QuizAttempt
{
    public int AttemptId { get; set; }
    public string StudentId { get; set; } = "";
    public Student Student { get; set; } = null!;
    public int QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
    public int Score { get; set; }
    public int Total { get; set; }
    public int Percent { get; set; }
    public bool Passed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
