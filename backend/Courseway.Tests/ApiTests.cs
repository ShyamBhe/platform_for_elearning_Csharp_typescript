using System.Net;
using Xunit;

namespace Courseway.Tests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail(string prefix) => $"{prefix}-{Guid.NewGuid():N}@test.dev";

    private Task<(HttpStatusCode Status, System.Text.Json.Nodes.JsonNode? Body)> Call(
        HttpMethod method, string url, object? body = null, string? token = null) =>
        _client.CallAsync(method, url, body, token);

    private async Task<string> RegisterAsync(string email, string name = "Test User")
    {
        var (status, body) = await Call(HttpMethod.Post, "/api/auth/register",
            new { email, full_name = name, password = "Password123" });
        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "Password123" })).Status);

        var mail = Assert.Single(factory.Emails.Sent, m => m.Recipient == email);
        var link = mail.Body.Split('\n').First(line => line.Contains("verify-email?token=", StringComparison.Ordinal));
        var token = Uri.UnescapeDataString(link[(link.IndexOf("token=", StringComparison.Ordinal) + 6)..]);
        Assert.Equal(HttpStatusCode.OK,
            (await Call(HttpMethod.Post, "/api/auth/verify-email", new { token })).Status);
        return await LoginAsync(email, "Password123");
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var (status, body) = await Call(HttpMethod.Post, "/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, status);
        return body.Str("access_token");
    }

    [Fact]
    public async Task Full_learning_flow()
    {
        var admin = await LoginAsync("admin@test.dev", "AdminPass123");
        var student = await RegisterAsync(NewEmail("stu"), "Stu Dent");

        // students cannot create courses; admins can
        Assert.Equal(HttpStatusCode.Forbidden, (await Call(HttpMethod.Post, "/api/courses", new { title = "X" }, student)).Status);
        var created = await Call(HttpMethod.Post, "/api/courses", new { title = "Intro to ASP.NET", level = "beginner" }, admin);
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var cid = created.Body.Int("id");

        // unpublished courses are hidden from the catalog and from anonymous visitors
        var hidden = await Call(HttpMethod.Get, "/api/courses");
        Assert.DoesNotContain(hidden.Body!.AsArray(), c => c.Int("id") == cid);
        Assert.Equal(HttpStatusCode.NotFound, (await Call(HttpMethod.Get, $"/api/courses/{cid}")).Status);

        // build content
        var mid = (await Call(HttpMethod.Post, $"/api/courses/{cid}/modules", new { title = "Basics" }, admin)).Body.Int("id");
        var l1 = (await Call(HttpMethod.Post, $"/api/modules/{mid}/lessons",
            new { title = "Hello", kind = "video", video_url = "https://youtu.be/abc" }, admin)).Body.Int("id");
        var l2 = (await Call(HttpMethod.Post, $"/api/modules/{mid}/lessons",
            new { title = "Routing", body = "text" }, admin)).Body.Int("id");
        Assert.NotEqual(l1, l2);

        var quiz = await Call(HttpMethod.Post, $"/api/courses/{cid}/quizzes", new
        {
            title = "Check",
            pass_mark = 50,
            questions = new[]
            {
                new { text = "2+2?", choices = new[] { new { text = "4", is_correct = true }, new { text = "5", is_correct = false } } },
                new { text = "3+3?", choices = new[] { new { text = "6", is_correct = true }, new { text = "7", is_correct = false } } },
            },
        }, admin);
        Assert.Equal(HttpStatusCode.Created, quiz.Status);
        var qid = quiz.Body.Int("id");

        var bad = await Call(HttpMethod.Post, $"/api/courses/{cid}/quizzes", new
        {
            title = "Bad",
            questions = new[] { new { text = "?", choices = new[] { new { text = "a", is_correct = false }, new { text = "b", is_correct = false } } } },
        }, admin);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.Status);

        // publish
        await Call(HttpMethod.Put, $"/api/courses/{cid}", new { is_published = true }, admin);
        var catalog = await Call(HttpMethod.Get, "/api/courses");
        var listed = Assert.Single(catalog.Body!.AsArray(), c => c.Int("id") == cid);
        Assert.Equal(2, listed.Int("lesson_count"));

        // lessons are locked until enrolled
        Assert.Equal(HttpStatusCode.Forbidden, (await Call(HttpMethod.Get, $"/api/lessons/{l1}", token: student)).Status);
        var enrolled = await Call(HttpMethod.Post, $"/api/courses/{cid}/enroll", token: student);
        Assert.True(enrolled.Body!["enrolled"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.OK, (await Call(HttpMethod.Get, $"/api/lessons/{l1}", token: student)).Status);

        // progress (marking done twice is harmless)
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Post, $"/api/lessons/{l1}/complete", token: student)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Post, $"/api/lessons/{l1}/complete", token: student)).Status);
        var progress = (await Call(HttpMethod.Get, $"/api/progress/courses/{cid}", token: student)).Body;
        Assert.Equal(1, progress.Int("completed_lessons"));
        Assert.Equal(50, progress.Int("percent"));
        Assert.Equal(new[] { l1 }, progress!["completed_lesson_ids"]!.AsArray().Select(n => n!.GetValue<int>()));

        // quiz: students never see the correct answers before submitting
        var shown = (await Call(HttpMethod.Get, $"/api/quizzes/{qid}", token: student)).Body!;
        var questions = shown["questions"]!.AsArray();
        Assert.All(questions, q => Assert.All(q!["choices"]!.AsArray(), c => Assert.Null(c!["is_correct"])));

        var answers = questions.ToDictionary(q => q.Int("id").ToString(), q => q!["choices"]![0].Int("id"));
        var graded = await Call(HttpMethod.Post, $"/api/quizzes/{qid}/attempts", new { answers }, student);
        Assert.Equal(HttpStatusCode.Created, graded.Status);
        Assert.Equal(100, graded.Body!["attempt"].Int("percent"));
        Assert.True(graded.Body!["attempt"]!["passed"]!.GetValue<bool>());

        var mine = (await Call(HttpMethod.Get, "/api/progress/me", token: student)).Body!.AsArray();
        var entry = Assert.Single(mine, p => p.Int("course_id") == cid);
        Assert.Equal(100, entry!["quizzes"]![0].Int("best_percent"));

        // admin dashboard
        var stats = await Call(HttpMethod.Get, "/api/admin/stats", token: admin);
        Assert.Equal(HttpStatusCode.OK, stats.Status);
        Assert.True(stats.Body.Int("enrollments") >= 1);
        Assert.True(stats.Body.Int("quiz_attempts") >= 1);
        Assert.Equal(HttpStatusCode.Forbidden, (await Call(HttpMethod.Get, "/api/admin/stats", token: student)).Status);

        // deleting a course removes everything under it
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Delete, $"/api/courses/{cid}", token: admin)).Status);
        var after = await Call(HttpMethod.Get, "/api/courses");
        Assert.DoesNotContain(after.Body!.AsArray(), c => c.Int("id") == cid);
    }

    [Fact]
    public async Task Auth_rules_and_validation_errors()
    {
        var email = NewEmail("dup");
        await RegisterAsync(email);

        var duplicate = await Call(HttpMethod.Post, "/api/auth/register",
            new { email, full_name = "x", password = "Password123" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "wrong-pass" })).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(HttpMethod.Get, "/api/auth/me")).Status);

        // validation errors use the same {"detail": [...]} shape the React app already reads
        var weak = await Call(HttpMethod.Post, "/api/auth/register",
            new { email = NewEmail("weak"), full_name = "x", password = "short" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, weak.Status);
        Assert.NotEmpty(weak.Body!["detail"]!.AsArray());

        var health = await Call(HttpMethod.Get, "/api/health");
        Assert.Equal("ok", health.Body.Str("status"));
        Assert.Equal(HttpStatusCode.OK, (await Call(HttpMethod.Get, "/api/health/ready")).Status);
    }

    [Fact]
    public async Task Password_reset_uses_one_time_token_and_changes_password()
    {
        var email = NewEmail("reset");
        await RegisterAsync(email);

        var requested = await Call(HttpMethod.Post, "/api/auth/request-password-reset", new { email });
        Assert.Equal(HttpStatusCode.Accepted, requested.Status);
        var mail = Assert.Single(factory.Emails.Sent, m => m.Recipient == email && m.Subject.Contains("Reset"));
        var link = mail.Body.Split('\n').First(line => line.Contains("reset-password?token=", StringComparison.Ordinal));
        var token = Uri.UnescapeDataString(link[(link.IndexOf("token=", StringComparison.Ordinal) + 6)..]);

        Assert.Equal(HttpStatusCode.OK,
            (await Call(HttpMethod.Post, "/api/auth/reset-password", new { token, password = "NewPassword456" })).Status);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "Password123" })).Status);
        Assert.Equal(HttpStatusCode.OK,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "NewPassword456" })).Status);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await Call(HttpMethod.Post, "/api/auth/reset-password", new { token, password = "AnotherPassword789" })).Status);
    }

    [Fact]
    public async Task User_can_export_and_delete_their_account()
    {
        var email = NewEmail("privacy");
        var token = await RegisterAsync(email);

        var export = await Call(HttpMethod.Get, "/api/account/me/export", token: token);
        Assert.Equal(HttpStatusCode.OK, export.Status);
        Assert.Equal(email, export.Body!["user"]!.Str("email"));

        Assert.Equal(HttpStatusCode.BadRequest,
            (await Call(HttpMethod.Delete, "/api/account/me", new { password = "wrong" }, token)).Status);
        Assert.Equal(HttpStatusCode.NoContent,
            (await Call(HttpMethod.Delete, "/api/account/me", new { password = "Password123" }, token)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Call(HttpMethod.Get, "/api/auth/me", token: token)).Status);
    }

    [Fact]
    public async Task Admin_manages_users()
    {
        var adminLogin = await Call(HttpMethod.Post, "/api/auth/login", new { email = "admin@test.dev", password = "AdminPass123" });
        var admin = adminLogin.Body.Str("access_token");
        var adminId = adminLogin.Body!["user"].Int("id");

        var email = NewEmail("promote");
        var student = await RegisterAsync(email);

        var users = (await Call(HttpMethod.Get, "/api/admin/users", token: admin)).Body!.AsArray();
        var target = Assert.Single(users, u => u.Str("email") == email);

        var promoted = await Call(HttpMethod.Patch, $"/api/admin/users/{target.Int("id")}", new { role = "instructor" }, admin);
        Assert.Equal("instructor", promoted.Body.Str("role"));

        // the existing token now carries instructor rights because the role is read from the database
        Assert.Equal(HttpStatusCode.Created,
            (await Call(HttpMethod.Post, "/api/courses", new { title = "Taught by a promoted user" }, student)).Status);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await Call(HttpMethod.Patch, $"/api/admin/users/{adminId}", new { is_active = false }, admin)).Status);
    }
}
