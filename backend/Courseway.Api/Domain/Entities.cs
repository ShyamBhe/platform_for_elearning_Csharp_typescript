namespace Courseway.Api.Domain;

public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string HashedPassword { get; set; } = "";
    public string Role { get; set; } = "student"; // student | instructor | admin
    public bool IsActive { get; set; } = true;
    public bool IsEmailVerified { get; set; }
    public string? EmailVerificationTokenHash { get; set; }
    public DateTime? EmailVerificationExpiresAt { get; set; }
    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Course
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Level { get; set; } = "beginner";
    public bool IsPublished { get; set; }
    public int InstructorId { get; set; }
    public AppUser Instructor { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CourseModule> Modules { get; set; } = new();
    public List<Quiz> Quizzes { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();
}

public class CourseModule
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public string Title { get; set; } = "";
    public int Position { get; set; }

    public List<Lesson> Lessons { get; set; } = new();
}

public class Lesson
{
    public int Id { get; set; }
    public int ModuleId { get; set; }
    public CourseModule Module { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Kind { get; set; } = "reading"; // video | reading
    public string? VideoUrl { get; set; }
    public string Body { get; set; } = "";
    public string? ResourceUrl { get; set; }
    public int Position { get; set; }
}

public class Enrollment
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}

public class LessonProgress
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}

public class Quiz
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public string Title { get; set; } = "";
    public int PassMark { get; set; } = 70; // percent

    public List<Question> Questions { get; set; } = new();
}

public class Question
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
    public string Text { get; set; } = "";
    public int Position { get; set; }

    public List<Choice> Choices { get; set; } = new();
}

public class Choice
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public string Text { get; set; } = "";
    public bool IsCorrect { get; set; }
}

public class QuizAttempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
    public int Score { get; set; }
    public int Total { get; set; }
    public int Percent { get; set; }
    public bool Passed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
