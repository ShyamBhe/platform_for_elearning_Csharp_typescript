using Courseway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseModule> Modules => Set<CourseModule>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<LessonProgress> LessonProgressRows => Set<LessonProgress>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Choice> Choices => Set<Choice>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Table and column names become snake_case (users, quiz_attempts, full_name ...)
        // through UseSnakeCaseNamingConvention() in DatabaseConfig.

        b.Entity<AppUser>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(255);
            e.Property(u => u.FullName).HasMaxLength(120);
            e.Property(u => u.HashedPassword).HasMaxLength(255);
            e.Property(u => u.Role).HasMaxLength(20);
            e.Property(u => u.IsEmailVerified).HasDefaultValue(true);
            e.Property(u => u.EmailVerificationTokenHash).HasMaxLength(64);
            e.Property(u => u.PasswordResetTokenHash).HasMaxLength(64);
            e.HasIndex(u => u.EmailVerificationTokenHash).IsUnique();
            e.HasIndex(u => u.PasswordResetTokenHash).IsUnique();
        });

        b.Entity<Course>(e =>
        {
            e.Property(c => c.Title).HasMaxLength(200);
            e.Property(c => c.Level).HasMaxLength(20);
            e.HasOne(c => c.Instructor).WithMany().HasForeignKey(c => c.InstructorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CourseModule>(e =>
        {
            e.ToTable("modules");
            e.Property(m => m.Title).HasMaxLength(200);
            e.HasOne(m => m.Course).WithMany(c => c.Modules).HasForeignKey(m => m.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Lesson>(e =>
        {
            e.Property(l => l.Title).HasMaxLength(200);
            e.Property(l => l.Kind).HasMaxLength(20);
            e.Property(l => l.VideoUrl).HasMaxLength(500);
            e.Property(l => l.ResourceUrl).HasMaxLength(500);
            e.HasOne(l => l.Module).WithMany(m => m.Lessons).HasForeignKey(l => l.ModuleId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Enrollment>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.CourseId }).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Course).WithMany(c => c.Enrollments).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LessonProgress>(e =>
        {
            e.ToTable("lesson_progress");
            e.HasIndex(x => new { x.UserId, x.LessonId }).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Lesson).WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Quiz>(e =>
        {
            e.Property(q => q.Title).HasMaxLength(200);
            e.HasOne(q => q.Course).WithMany(c => c.Quizzes).HasForeignKey(q => q.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Question>(e =>
            e.HasOne(q => q.Quiz).WithMany(z => z.Questions).HasForeignKey(q => q.QuizId).OnDelete(DeleteBehavior.Cascade));

        b.Entity<Choice>(e =>
        {
            e.Property(c => c.Text).HasMaxLength(500);
            e.HasOne(c => c.Question).WithMany(q => q.Choices).HasForeignKey(c => c.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<QuizAttempt>(e =>
        {
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Quiz).WithMany().HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
