using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace Courseway.Tests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail(string prefix) => $"{prefix}-{Guid.NewGuid():N}@test.dev";

    // Dates inside the cycle created by the tests below
    private static readonly string Today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
    private static string In(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days).ToString("yyyy-MM-dd");

    private Task<(HttpStatusCode Status, JsonNode? Body)> Call(
        HttpMethod method, string url, object? body = null, string? token = null) =>
        _client.CallAsync(method, url, body, token);

    private async Task<string> LoginAsync(string email, string password)
    {
        var (status, body) = await Call(HttpMethod.Post, "/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, status);
        return body.Str("access_token");
    }

    private async Task<(string Token, string StudentId)> RegisterStudentAsync(string email, string name = "Stu Dent")
    {
        var (status, body) = await Call(HttpMethod.Post, "/api/auth/register",
            new { email, student_name = name, password = "Password123", birth_date = "2000-05-17", phone_no = "+358401234567" });
        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.Contains("Check your email", body!.Str("message"));
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "Password123" })).Status);

        var token = VerificationToken(factory.EmailSender.LastVerificationUrl);
        var verified = await Call(HttpMethod.Post, "/api/auth/verify-email", new { token });
        Assert.Equal(HttpStatusCode.OK, verified.Status);

        var accessToken = await LoginAsync(email, "Password123");
        var me = await Call(HttpMethod.Get, "/api/auth/me", token: accessToken);
        Assert.Equal("student", me.Body.Str("role"));
        return (accessToken, me.Body.Str("student_id"));
    }

    private static string VerificationToken(string? verificationUrl)
    {
        Assert.NotNull(verificationUrl);
        return Uri.UnescapeDataString(new Uri(verificationUrl).Query["?token=".Length..]);
    }

    [Fact]
    public async Task Whole_course_lifecycle_follows_the_reference_schema()
    {
        var admin = await LoginAsync("admin@test.dev", "AdminPass123");
        var suffix = Guid.NewGuid().ToString("N")[..4];
        var cat = "CAT" + suffix;      // varchar(10) codes, as in the reference diagram
        var cycle = "CY" + suffix;
        var course = "CO" + suffix;

        // ---- admin builds the catalog: Categories, Cycles, Courses, CoursesPerCycle ----
        Assert.Equal(HttpStatusCode.Created, (await Call(HttpMethod.Post, "/api/categories",
            new { category_id = cat, category_description = "Testing" }, admin)).Status);
        Assert.Equal(HttpStatusCode.Created, (await Call(HttpMethod.Post, "/api/cycles", new
        {
            cycle_id = cycle, cycle_description = "Test cycle",
            cycle_start_date = In(-30), cycle_end_date = In(120),
            vacation_start_date = In(100), vacation_end_date = In(120),
        }, admin)).Status);
        Assert.Equal(HttpStatusCode.Created, (await Call(HttpMethod.Post, "/api/courses", new
        {
            course_id = course, course_description = "Intro to ASP.NET", @abstract = "Short abstract", bibliography = "A book",
            category_id = cat,
        }, admin)).Status);
        var updatedCourse = await Call(HttpMethod.Put, $"/api/courses/{course}", new
        {
            course_description = "Updated ASP.NET",
            @abstract = "Updated abstract",
            bibliography = "Updated bibliography",
            category_id = cat,
        }, admin);
        Assert.Equal(HttpStatusCode.OK, updatedCourse.Status);
        Assert.Equal("Updated ASP.NET", updatedCourse.Body.Str("course_description"));
        Assert.Equal("Updated abstract", updatedCourse.Body.Str("abstract"));
        Assert.Equal("Updated bibliography", updatedCourse.Body.Str("bibliography"));

        // a course that is not offered yet is a draft: invisible to visitors
        Assert.Equal(HttpStatusCode.NotFound, (await Call(HttpMethod.Get, $"/api/courses/{course}")).Status);

        // dates outside the cycle are rejected
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Call(HttpMethod.Post, "/api/offerings", new
        {
            course_id = course, cycle_id = cycle, course_start_date = In(-60), course_end_date = In(10),
        }, admin)).Status);
        Assert.Equal(HttpStatusCode.Created, (await Call(HttpMethod.Post, "/api/offerings", new
        {
            course_id = course, cycle_id = cycle, course_start_date = In(-10), course_end_date = In(90),
        }, admin)).Status);

        // ---- admin creates a teacher (profile + login) and assigns them: Teachers, TeachersPerCourse ----
        var teacherEmail = NewEmail("teach");
        var createdTeacher = await Call(HttpMethod.Post, "/api/admin/teachers",
            new { teacher_name = "Tina Teacher", email = teacherEmail, password = "Password123" }, admin);
        Assert.Equal(HttpStatusCode.Created, createdTeacher.Status);
        var teacherId = createdTeacher.Body.Str("teacher_id");
        Assert.StartsWith("T", teacherId);

        var assigned = await Call(HttpMethod.Put, $"/api/offerings/{course}/{cycle}/teachers",
            new { teacher_ids = new[] { teacherId } }, admin);
        Assert.Equal(HttpStatusCode.OK, assigned.Status);
        Assert.Single(assigned.Body!["teachers"]!.AsArray());

        var teacher = await LoginAsync(teacherEmail, "Password123");
        var me = await Call(HttpMethod.Get, "/api/auth/me", token: teacher);
        Assert.Equal("teacher", me.Body.Str("role"));
        Assert.Equal(teacherId, me.Body.Str("teacher_id"));

        // ---- the teacher builds content ----
        var mid = (await Call(HttpMethod.Post, $"/api/courses/{course}/modules", new { title = "Basics" }, teacher)).Body.Int("module_id");
        var l1 = (await Call(HttpMethod.Post, $"/api/modules/{mid}/lessons",
            new { title = "Hello", kind = "video", video_url = "https://youtu.be/abc" }, teacher)).Body.Int("lesson_id");
        var l2 = (await Call(HttpMethod.Post, $"/api/modules/{mid}/lessons",
            new { title = "Routing", body = "text", resource_url = "https://example.com/slides.pdf" }, teacher)).Body.Int("lesson_id");

        var quiz = await Call(HttpMethod.Post, $"/api/courses/{course}/quizzes", new
        {
            title = "Check",
            pass_mark = 50,
            questions = new[]
            {
                new { text = "2+2?", choices = new[] { new { text = "4", is_correct = true }, new { text = "5", is_correct = false } } },
                new { text = "3+3?", choices = new[] { new { text = "6", is_correct = true }, new { text = "7", is_correct = false } } },
            },
        }, teacher);
        Assert.Equal(HttpStatusCode.Created, quiz.Status);
        var qid = quiz.Body.Int("quiz_id");

        // a teacher who is not assigned cannot edit this course
        var other = await Call(HttpMethod.Post, "/api/admin/teachers",
            new { teacher_name = "Olli Other", email = NewEmail("other"), password = "Password123" }, admin);
        var otherToken = await LoginAsync(other.Body.Str("email"), "Password123");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Call(HttpMethod.Post, $"/api/courses/{course}/modules", new { title = "Nope" }, otherToken)).Status);

        // ---- the course is public now (it has an offering) ----
        var detail = await Call(HttpMethod.Get, $"/api/courses/{course}");
        Assert.Equal(HttpStatusCode.OK, detail.Status);
        Assert.Equal(2, detail.Body!["modules"]![0]!["lessons"]!.AsArray().Count);
        var offerings = await Call(HttpMethod.Get, $"/api/offerings?category_id={cat}");
        var listed = Assert.Single(offerings.Body!.AsArray());
        Assert.Equal(course, listed.Str("course_id"));

        // ---- a student registers, enrolls: Students, Enrollments ----
        var (student, studentId) = await RegisterStudentAsync(NewEmail("stu"));
        Assert.StartsWith("S", studentId);
        Assert.Equal(HttpStatusCode.Forbidden, (await Call(HttpMethod.Get, $"/api/lessons/{l1}", token: student)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(HttpMethod.Post, "/api/enrollments",
            new { course_id = course, cycle_id = cycle })).Status);

        var enrolled = await Call(HttpMethod.Post, "/api/enrollments", new { course_id = course, cycle_id = cycle }, student);
        Assert.Equal(HttpStatusCode.OK, enrolled.Status);
        Assert.False(enrolled.Body!["cancelled"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.OK, (await Call(HttpMethod.Get, $"/api/lessons/{l1}", token: student)).Status);

        // ---- lessons and progress ----
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Post, $"/api/lessons/{l1}/complete", token: student)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Post, $"/api/lessons/{l1}/complete", token: student)).Status);
        var progress = (await Call(HttpMethod.Get, $"/api/progress/courses/{course}", token: student)).Body;
        Assert.Equal(1, progress.Int("completed_lessons"));
        Assert.Equal(50, progress.Int("percent"));
        Assert.NotEqual(l1, l2);

        // ---- quiz: students never see the correct answers before submitting ----
        var shown = (await Call(HttpMethod.Get, $"/api/quizzes/{qid}", token: student)).Body!;
        var questions = shown["questions"]!.AsArray();
        Assert.All(questions, q => Assert.All(q!["choices"]!.AsArray(), c => Assert.Null(c!["is_correct"])));
        var answers = questions.ToDictionary(q => q.Int("question_id").ToString(), q => q!["choices"]![0].Int("choice_id"));
        var graded = await Call(HttpMethod.Post, $"/api/quizzes/{qid}/attempts", new { answers }, student);
        Assert.Equal(HttpStatusCode.Created, graded.Status);
        Assert.Equal(100, graded.Body!["attempt"].Int("percent"));

        // ---- teacher schedules a class (Classes) and records attendance (Attendance) ----
        var cls = await Call(HttpMethod.Post, $"/api/offerings/{course}/{cycle}/classes", new
        {
            class_title = "Kick-off", class_date = Today, start_time = "09:00:00", end_time = "10:30:00",
        }, teacher);
        Assert.Equal(HttpStatusCode.Created, cls.Status);
        Assert.Equal(1, cls.Body.Int("class_no"));

        var before = (await Call(HttpMethod.Get, $"/api/offerings/{course}/{cycle}/classes/1/attendance", token: teacher)).Body!.AsArray();
        Assert.False(Assert.Single(before)!["present"]!.GetValue<bool>());

        var saved = await Call(HttpMethod.Put, $"/api/offerings/{course}/{cycle}/classes/1/attendance", new
        {
            entries = new[] { new { student_id = studentId, present = true, time_arrive = "09:05:00", time_leave = "10:30:00" } },
        }, teacher);
        Assert.Equal(HttpStatusCode.OK, saved.Status);
        Assert.True(Assert.Single(saved.Body!.AsArray())!["present"]!.GetValue<bool>());

        // class end before start is rejected
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Call(HttpMethod.Post, $"/api/offerings/{course}/{cycle}/classes", new
        {
            class_title = "Bad", class_date = Today, start_time = "11:00:00", end_time = "10:00:00",
        }, teacher)).Status);

        // ---- the student sees it all in My learning ----
        var mine = (await Call(HttpMethod.Get, "/api/me/enrollments", token: student)).Body!.AsArray();
        var entry = Assert.Single(mine);
        Assert.Equal(50, entry.Int("lesson_percent"));
        Assert.Equal(1, entry.Int("classes_attended"));
        Assert.Equal(100, entry!["quizzes"]![0].Int("best_percent"));
        var myClasses = (await Call(HttpMethod.Get, "/api/me/classes", token: student)).Body!.AsArray();
        Assert.True(Assert.Single(myClasses)!["attended"]!.GetValue<bool>());

        // ---- the teacher sees the roster with progress ----
        var roster = (await Call(HttpMethod.Get, $"/api/offerings/{course}/{cycle}/roster", token: teacher)).Body!.AsArray();
        var row = Assert.Single(roster);
        Assert.Equal(studentId, row.Str("student_id"));
        Assert.Equal(100, row.Int("best_quiz_percent"));
        Assert.Equal(1, row.Int("classes_attended"));

        // ---- cancelling and re-enrolling reuse the same Enrollments row ----
        var cancelled = await Call(HttpMethod.Post, $"/api/enrollments/{course}/{cycle}/cancel", new { reason = "Schedule clash" }, student);
        Assert.True(cancelled.Body!["cancelled"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.Forbidden, (await Call(HttpMethod.Get, $"/api/lessons/{l1}", token: student)).Status);
        var again = await Call(HttpMethod.Post, "/api/enrollments", new { course_id = course, cycle_id = cycle }, student);
        Assert.False(again.Body!["cancelled"]!.GetValue<bool>());

        // ---- admin dashboard ----
        var stats = await Call(HttpMethod.Get, "/api/admin/stats", token: admin);
        Assert.Equal(HttpStatusCode.OK, stats.Status);
        Assert.True(stats.Body.Int("active_enrollments") >= 1);
        Assert.True(stats.Body.Int("classes_held") >= 1);
        Assert.Equal(HttpStatusCode.Forbidden, (await Call(HttpMethod.Get, "/api/admin/stats", token: student)).Status);

        // ---- referential rules: delete order matters ----
        Assert.Equal(HttpStatusCode.Conflict, (await Call(HttpMethod.Delete, $"/api/courses/{course}", token: admin)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Delete, $"/api/offerings/{course}/{cycle}", token: admin)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await Call(HttpMethod.Delete, $"/api/courses/{course}", token: admin)).Status);
    }

    [Fact]
    public async Task Auth_rules_and_validation_errors()
    {
        var email = NewEmail("dup");
        await RegisterStudentAsync(email);

        var duplicate = await Call(HttpMethod.Post, "/api/auth/register",
            new { email, student_name = "x", password = "Password123", birth_date = "2000-01-01" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "wrong-pass" })).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(HttpMethod.Get, "/api/auth/me")).Status);

        // validation errors use the {"detail": [...]} shape the React app already reads
        var weak = await Call(HttpMethod.Post, "/api/auth/register",
            new { email = NewEmail("weak"), student_name = "x", password = "short", birth_date = "2000-01-01" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, weak.Status);
        Assert.NotEmpty(weak.Body!["detail"]!.AsArray());

        // a bad code (more than 10 characters) is rejected for varchar(10) keys
        var admin = await LoginAsync("admin@test.dev", "AdminPass123");
        var tooLong = await Call(HttpMethod.Post, "/api/categories",
            new { category_id = "THIS-IS-WAY-TOO-LONG", category_description = "x" }, admin);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooLong.Status);

        Assert.Equal("ok", (await Call(HttpMethod.Get, "/api/health")).Body.Str("status"));
    }

    [Fact]
    public async Task Registration_requires_verification_and_resend_replaces_the_old_link()
    {
        var email = NewEmail("verify");
        var registration = await Call(HttpMethod.Post, "/api/auth/register", new
        {
            email,
            student_name = "Verify User",
            password = "Password123",
            birth_date = "2000-05-17",
        });
        Assert.Equal(HttpStatusCode.Accepted, registration.Status);
        var firstToken = VerificationToken(factory.EmailSender.LastVerificationUrl);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "Password123" })).Status);

        Assert.Equal(HttpStatusCode.Accepted, (await Call(HttpMethod.Post, "/api/auth/resend-verification", new { email })).Status);
        var secondToken = VerificationToken(factory.EmailSender.LastVerificationUrl);
        Assert.NotEqual(firstToken, secondToken);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Call(HttpMethod.Post, "/api/auth/verify-email", new { token = firstToken })).Status);
        Assert.Equal(HttpStatusCode.OK,
            (await Call(HttpMethod.Post, "/api/auth/verify-email", new { token = secondToken })).Status);
        Assert.Equal(HttpStatusCode.OK,
            (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "Password123" })).Status);
    }

    [Fact]
    public async Task Password_reset_works_for_every_role_and_tokens_are_single_use()
    {
        var studentEmail = NewEmail("reset-student");
        await RegisterStudentAsync(studentEmail);

        var adminToken = await LoginAsync("admin@test.dev", "AdminPass123");
        var teacherEmail = NewEmail("reset-teacher");
        Assert.Equal(HttpStatusCode.Created, (await Call(HttpMethod.Post, "/api/admin/teachers",
            new { teacher_name = "Reset Teacher", email = teacherEmail, password = "Password123" }, adminToken)).Status);

        var unknown = await Call(HttpMethod.Post, "/api/auth/request-password-reset", new { email = NewEmail("unknown") });
        Assert.Equal(HttpStatusCode.Accepted, unknown.Status);
        const string genericMessage = "If an active account with that email exists, a password reset link has been sent.";
        Assert.Equal(genericMessage, unknown.Body.Str("message"));

        foreach (var (email, oldPassword) in new[]
                 {
                     (studentEmail, "Password123"),
                     (teacherEmail, "Password123"),
                     ("admin@test.dev", "AdminPass123"),
                 })
        {
            var requested = await Call(HttpMethod.Post, "/api/auth/request-password-reset", new { email });
            Assert.Equal(HttpStatusCode.Accepted, requested.Status);
            Assert.Equal(genericMessage, requested.Body.Str("message"));
            var resetToken = VerificationToken(factory.EmailSender.LastPasswordResetUrl);

            var completed = await Call(HttpMethod.Post, "/api/auth/reset-password",
                new { token = resetToken, new_password = "ResetPass123" });
            Assert.Equal(HttpStatusCode.OK, completed.Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await Call(HttpMethod.Post, "/api/auth/reset-password",
                new { token = resetToken, new_password = "ResetAgain123" })).Status);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = oldPassword })).Status);
            Assert.Equal(HttpStatusCode.OK,
                (await Call(HttpMethod.Post, "/api/auth/login", new { email, password = "ResetPass123" })).Status);
        }

        // Restore the shared fixture admin credentials for other tests.
        Assert.Equal(HttpStatusCode.NoContent,
            (await Call(HttpMethod.Post, "/api/auth/change-password",
                new { current_password = "ResetPass123", new_password = "AdminPass123" }, adminToken)).Status);
    }

    [Fact]
    public async Task Admin_manages_accounts_and_passwords()
    {
        var adminLogin = await Call(HttpMethod.Post, "/api/auth/login", new { email = "admin@test.dev", password = "AdminPass123" });
        var admin = adminLogin.Body.Str("access_token");
        var adminUserId = adminLogin.Body!["user"].Int("id");

        var email = NewEmail("pw");
        var (student, studentId) = await RegisterStudentAsync(email);

        var students = (await Call(HttpMethod.Get, "/api/admin/students", token: admin)).Body!.AsArray();
        var target = Assert.Single(students, s => s.Str("student_id") == studentId);

        // admin sets a new password; the student can change it again
        Assert.Equal(HttpStatusCode.NoContent,
            (await Call(HttpMethod.Post, $"/api/admin/users/{target.Int("user_id")}/password", new { new_password = "Another1234" }, admin)).Status);
        var token = await LoginAsync(email, "Another1234");
        Assert.Equal(HttpStatusCode.NoContent,
            (await Call(HttpMethod.Post, "/api/auth/change-password", new { current_password = "Another1234", new_password = "Third123456" }, token)).Status);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Call(HttpMethod.Post, "/api/auth/change-password", new { current_password = "wrong", new_password = "Fourth12345" }, token)).Status);

        // deactivated accounts are locked out immediately, even with an existing token
        Assert.Equal(HttpStatusCode.NoContent,
            (await Call(HttpMethod.Patch, $"/api/admin/users/{target.Int("user_id")}", new { is_active = false }, admin)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(HttpMethod.Get, "/api/auth/me", token: student)).Status);

        // admins cannot lock themselves out
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Call(HttpMethod.Patch, $"/api/admin/users/{adminUserId}", new { is_active = false }, admin)).Status);
    }
}
