using Courseway.Api.Data;
using Courseway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Infrastructure;

public static class DemoData
{
    /// <summary>Run with:  dotnet Courseway.Api.dll --seed-demo   (see README)</summary>
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == "teacher@example.com"))
        {
            Console.WriteLine("Demo data already present.");
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var category = await db.Categories.FindAsync("PROG")
                       ?? new Category { CategoryId = "PROG", CategoryDescription = "Programming" };

        var cycleId = $"{today.Year}-{(today.Month <= 6 ? "A" : "B")}";
        var cycle = await db.Cycles.FindAsync(cycleId) ?? new Cycle
        {
            CycleId = cycleId,
            CycleDescription = $"Study cycle {cycleId}",
            CycleStartDate = today.AddDays(-30),
            CycleEndDate = today.AddDays(150),
            VacationStartDate = today.AddDays(135),
            VacationEndDate = today.AddDays(150),
        };

        var teacherUser = new AppUser
        {
            Email = "teacher@example.com",
            HashedPassword = Passwords.Hash("Teacher123!"),
            Role = "teacher",
        };
        var teacher = new Teacher
        {
            TeacherId = await Codes.NextAsync(db.Teachers.Select(t => t.TeacherId), "T"),
            TeacherName = "Ines Teacher",
            Email = "teacher@example.com",
            User = teacherUser,
        };

        var course = new Course
        {
            CourseId = "PY101",
            CourseDescription = "Python for Beginners",
            Abstract = "Learn the core of Python: variables, control flow and functions, with short videos, readings, live classes and a quiz.",
            Bibliography = "Python Software Foundation. The Python Tutorial. https://docs.python.org/3/tutorial/",
            Category = category,
            CategoryId = category.CategoryId,
            Modules =
            {
                new CourseModule
                {
                    Title = "Getting started", Position = 0,
                    Lessons =
                    {
                        new Lesson { Title = "What is Python?", Kind = "video", Position = 0,
                            VideoUrl = "https://www.youtube.com/watch?v=kqtD5dpn9C8",
                            Body = "Watch the overview, then continue to the next lesson." },
                        new Lesson { Title = "Variables and types", Kind = "reading", Position = 1,
                            Body = "A variable is a name that points to a value.\n\nage = 30\nname = 'Ada'\n\nPython figures out the type for you." },
                    },
                },
                new CourseModule
                {
                    Title = "Control flow", Position = 1,
                    Lessons =
                    {
                        new Lesson { Title = "If statements", Kind = "reading", Position = 0,
                            Body = "Use if, elif and else to choose between paths.",
                            ResourceUrl = "https://docs.python.org/3/tutorial/controlflow.html" },
                    },
                },
            },
            Quizzes =
            {
                new Quiz
                {
                    Title = "Python basics check", PassMark = 60,
                    Questions =
                    {
                        new Question { Text = "Which keyword starts a conditional?", Position = 0, Choices =
                        {
                            new Choice { Text = "if", IsCorrect = true },
                            new Choice { Text = "when" },
                            new Choice { Text = "check" },
                        }},
                        new Question { Text = "What does age = 30 do?", Position = 1, Choices =
                        {
                            new Choice { Text = "Compares age to 30" },
                            new Choice { Text = "Assigns 30 to age", IsCorrect = true },
                        }},
                    },
                },
            },
        };

        // Offering: PY101 is taught in the current cycle. Offered courses are what students see in the catalog.
        var offering = new CoursePerCycle
        {
            Course = course,
            CourseId = course.CourseId,
            Cycle = cycle,
            CycleId = cycle.CycleId,
            CourseStartDate = today.AddDays(-14),
            CourseEndDate = today.AddDays(120),
            Teachers = { new TeacherPerCourse { CourseId = course.CourseId, CycleId = cycle.CycleId, Teacher = teacher, TeacherId = teacher.TeacherId } },
            Classes =
            {
                new ClassSession { CourseId = course.CourseId, CycleId = cycle.CycleId, ClassNo = 1, Teacher = teacher, TeacherId = teacher.TeacherId, ClassTitle = "Welcome and setup",
                    ClassDate = today.AddDays(-7), StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 30) },
                new ClassSession { CourseId = course.CourseId, CycleId = cycle.CycleId, ClassNo = 2, Teacher = teacher, TeacherId = teacher.TeacherId, ClassTitle = "Variables in practice",
                    ClassDate = today.AddDays(3), StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 30) },
                new ClassSession { CourseId = course.CourseId, CycleId = cycle.CycleId, ClassNo = 3, Teacher = teacher, TeacherId = teacher.TeacherId, ClassTitle = "Conditions and loops",
                    ClassDate = today.AddDays(10), StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 30) },
            },
        };

        db.CoursesPerCycle.Add(offering);
        await db.SaveChangesAsync();
        Console.WriteLine("Demo data created: teacher@example.com / Teacher123!  (course PY101)");
    }
}
