using Courseway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Identity (extension)
    public DbSet<AppUser> Users => Set<AppUser>();

    // Core model: the 10 tables of the reference diagram
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Cycle> Cycles => Set<Cycle>();
    public DbSet<CoursePerCycle> CoursesPerCycle => Set<CoursePerCycle>();
    public DbSet<TeacherPerCourse> TeachersPerCourse => Set<TeacherPerCourse>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<ClassSession> Classes => Set<ClassSession>();
    public DbSet<Attendance> AttendanceRecords => Set<Attendance>();

    // Learning content (extension)
    public DbSet<CourseModule> Modules => Set<CourseModule>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonProgress> LessonProgressRows => Set<LessonProgress>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Choice> Choices => Set<Choice>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Column names become snake_case (student_id, course_start_date ...) via UseSnakeCaseNamingConvention.

        b.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(255);
            e.Property(u => u.HashedPassword).HasMaxLength(255);
            e.Property(u => u.Role).HasMaxLength(20);
            e.Property(u => u.IsEmailVerified).HasDefaultValue(true);
            e.Property(u => u.VerificationTokenHash).HasMaxLength(64);
            e.Property(u => u.PasswordResetTokenHash).HasMaxLength(64);
        });

        // ---------- Core model ----------
        b.Entity<Student>(e =>
        {
            e.ToTable("students");
            e.HasKey(x => x.StudentId);
            e.Property(x => x.StudentId).HasMaxLength(10);
            e.Property(x => x.StudentName).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.PhoneNo).HasMaxLength(30);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Teacher>(e =>
        {
            e.ToTable("teachers");
            e.HasKey(x => x.TeacherId);
            e.Property(x => x.TeacherId).HasMaxLength(10);
            e.Property(x => x.TeacherName).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.PhoneNo).HasMaxLength(100);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Category>(e =>
        {
            e.ToTable("categories");
            e.HasKey(x => x.CategoryId);
            e.Property(x => x.CategoryId).HasMaxLength(10);
            e.Property(x => x.CategoryDescription).HasMaxLength(100);
        });

        b.Entity<Course>(e =>
        {
            e.ToTable("courses");
            e.HasKey(x => x.CourseId);
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.CourseDescription).HasMaxLength(100);
            e.Property(x => x.Abstract).HasMaxLength(1000);
            e.Property(x => x.Bibliography).HasMaxLength(1000);
            e.Property(x => x.CategoryId).HasMaxLength(10);
            e.HasOne(x => x.Category).WithMany(c => c.Courses).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Cycle>(e =>
        {
            e.ToTable("cycles");
            e.HasKey(x => x.CycleId);
            e.Property(x => x.CycleId).HasMaxLength(10);
            e.Property(x => x.CycleDescription).HasMaxLength(100);
        });

        b.Entity<CoursePerCycle>(e =>
        {
            e.ToTable("courses_per_cycle");
            e.HasKey(x => new { x.CourseId, x.CycleId });
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.CycleId).HasMaxLength(10);
            e.HasOne(x => x.Course).WithMany(c => c.Offerings).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Cycle).WithMany().HasForeignKey(x => x.CycleId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TeacherPerCourse>(e =>
        {
            e.ToTable("teachers_per_course");
            e.HasKey(x => new { x.CourseId, x.CycleId, x.TeacherId });
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.CycleId).HasMaxLength(10);
            e.Property(x => x.TeacherId).HasMaxLength(10);
            e.HasOne(x => x.Offering).WithMany(o => o.Teachers)
                .HasForeignKey(x => new { x.CourseId, x.CycleId }).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Enrollment>(e =>
        {
            e.ToTable("enrollments");
            e.HasKey(x => new { x.CourseId, x.CycleId, x.StudentId });
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.CycleId).HasMaxLength(10);
            e.Property(x => x.StudentId).HasMaxLength(10);
            e.Property(x => x.CancellationReason).HasMaxLength(100);
            e.HasOne(x => x.Offering).WithMany(o => o.Enrollments)
                .HasForeignKey(x => new { x.CourseId, x.CycleId }).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ClassSession>(e =>
        {
            e.ToTable("classes");
            e.HasKey(x => new { x.CourseId, x.CycleId, x.ClassNo });
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.CycleId).HasMaxLength(10);
            e.Property(x => x.ClassNo).ValueGeneratedNever();
            e.Property(x => x.TeacherId).HasMaxLength(10);
            e.Property(x => x.ClassTitle).HasMaxLength(100);
            e.HasOne(x => x.Offering).WithMany(o => o.Classes)
                .HasForeignKey(x => new { x.CourseId, x.CycleId }).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Attendance>(e =>
        {
            e.ToTable("attendance");
            e.HasKey(x => new { x.CourseId, x.CycleId, x.ClassNo, x.StudentId });
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.CycleId).HasMaxLength(10);
            e.Property(x => x.StudentId).HasMaxLength(10);
            e.HasOne(x => x.Class).WithMany(c => c.Attendance)
                .HasForeignKey(x => new { x.CourseId, x.CycleId, x.ClassNo }).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Learning content (extension) ----------
        b.Entity<CourseModule>(e =>
        {
            e.ToTable("modules");
            e.HasKey(x => x.ModuleId);
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasOne(x => x.Course).WithMany(c => c.Modules).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Lesson>(e =>
        {
            e.ToTable("lessons");
            e.HasKey(x => x.LessonId);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Kind).HasMaxLength(20);
            e.Property(x => x.VideoUrl).HasMaxLength(500);
            e.Property(x => x.ResourceUrl).HasMaxLength(500);
            e.HasOne(x => x.Module).WithMany(m => m.Lessons).HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LessonProgress>(e =>
        {
            e.ToTable("lesson_progress");
            e.HasKey(x => new { x.StudentId, x.LessonId });
            e.Property(x => x.StudentId).HasMaxLength(10);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Lesson).WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Quiz>(e =>
        {
            e.ToTable("quizzes");
            e.HasKey(x => x.QuizId);
            e.Property(x => x.CourseId).HasMaxLength(10);
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasOne(x => x.Course).WithMany(c => c.Quizzes).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Question>(e =>
        {
            e.ToTable("questions");
            e.HasKey(x => x.QuestionId);
            e.HasOne(x => x.Quiz).WithMany(q => q.Questions).HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Choice>(e =>
        {
            e.ToTable("choices");
            e.HasKey(x => x.ChoiceId);
            e.Property(x => x.Text).HasMaxLength(500);
            e.HasOne(x => x.Question).WithMany(q => q.Choices).HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<QuizAttempt>(e =>
        {
            e.ToTable("quiz_attempts");
            e.HasKey(x => x.AttemptId);
            e.Property(x => x.StudentId).HasMaxLength(10);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Quiz).WithMany().HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
