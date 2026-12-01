using Courseway.Api.Data;
using Courseway.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Infrastructure;

public static class DemoData
{
    /// <summary>Run with:  dotnet Courseway.Api.dll --seed-demo   (see README)</summary>
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == "instructor@example.com"))
        {
            Console.WriteLine("Demo data already present.");
            return;
        }

        var teacher = new AppUser
        {
            Email = "instructor@example.com",
            FullName = "Ines Instructor",
            HashedPassword = Passwords.Hash("Instructor123!"),
            Role = "instructor",
            IsEmailVerified = true,
        };

        var course = new Course
        {
            Title = "Python for Beginners",
            Description = "Learn the core of Python: variables, control flow and functions, with short videos, readings and a quiz.",
            Level = "beginner",
            IsPublished = true,
            Instructor = teacher,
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

        db.Courses.Add(course);
        await db.SaveChangesAsync();
        Console.WriteLine("Demo data created.");
    }
}
