using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Courseway.Api.Dtos;

public static class Rules
{
    /// <summary>Business codes (CourseId, CycleId, CategoryId ...) are varchar(10): letters, digits, - and _.</summary>
    public const string Code = "^[A-Za-z0-9_-]{1,10}$";
}

// ---------- accounts ----------
public class RegisterRequest
{
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 1)] public string StudentName { get; set; } = "";
    [Required, StringLength(64, MinimumLength = 8)] public string Password { get; set; } = "";
    [Required] public DateOnly? BirthDate { get; set; }
    [StringLength(30)] public string? PhoneNo { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class VerifyEmailRequest
{
    [Required] public string Token { get; set; } = "";
}

public class ResendVerificationRequest
{
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
}

public class RequestPasswordResetRequest
{
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
}

public class CompletePasswordResetRequest
{
    [Required] public string Token { get; set; } = "";
    [Required, StringLength(64, MinimumLength = 8)] public string NewPassword { get; set; } = "";
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(64, MinimumLength = 8)] public string NewPassword { get; set; } = "";
}

// ---------- admin: people ----------
public class TeacherCreateRequest
{
    [Required, StringLength(100, MinimumLength = 1)] public string TeacherName { get; set; } = "";
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
    [StringLength(100)] public string? PhoneNo { get; set; }
    [Required, StringLength(64, MinimumLength = 8)] public string Password { get; set; } = "";
}

public class TeacherUpdateRequest
{
    [StringLength(100, MinimumLength = 1)] public string? TeacherName { get; set; }
    [EmailAddress, StringLength(100)] public string? Email { get; set; }
    [StringLength(100)] public string? PhoneNo { get; set; }
}

public class UserActiveRequest
{
    public bool IsActive { get; set; }
}

public class PasswordResetRequest
{
    [Required, StringLength(64, MinimumLength = 8)] public string NewPassword { get; set; } = "";
}

// ---------- catalog ----------
public class CategoryRequest
{
    [Required, RegularExpression(Rules.Code)] public string CategoryId { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 1)] public string CategoryDescription { get; set; } = "";
}

public class CategoryUpdateRequest
{
    [Required, StringLength(100, MinimumLength = 1)] public string CategoryDescription { get; set; } = "";
}

public class CycleRequest
{
    [Required, RegularExpression(Rules.Code)] public string CycleId { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 1)] public string CycleDescription { get; set; } = "";
    [Required] public DateOnly? CycleStartDate { get; set; }
    [Required] public DateOnly? CycleEndDate { get; set; }
    public DateOnly? VacationStartDate { get; set; }
    public DateOnly? VacationEndDate { get; set; }
}

public class CourseCreateRequest
{
    [Required, RegularExpression(Rules.Code)] public string CourseId { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 1)] public string CourseDescription { get; set; } = "";
    [StringLength(1000)] public string Abstract { get; set; } = "";
    [StringLength(1000)] public string Bibliography { get; set; } = "";
    [Required, RegularExpression(Rules.Code)] public string CategoryId { get; set; } = "";
}

public class CourseUpdateRequest
{
    [StringLength(100, MinimumLength = 1)] public string? CourseDescription { get; set; }
    [StringLength(1000)] public string? Abstract { get; set; }
    [StringLength(1000)] public string? Bibliography { get; set; }
    [RegularExpression(Rules.Code)] public string? CategoryId { get; set; }
}

public class OfferingRequest
{
    [Required, RegularExpression(Rules.Code)] public string CourseId { get; set; } = "";
    [Required, RegularExpression(Rules.Code)] public string CycleId { get; set; } = "";
    [Required] public DateOnly? CourseStartDate { get; set; }
    [Required] public DateOnly? CourseEndDate { get; set; }
}

public class OfferingUpdateRequest
{
    [Required] public DateOnly? CourseStartDate { get; set; }
    [Required] public DateOnly? CourseEndDate { get; set; }
}

public class TeacherAssignRequest
{
    [Required] public List<string> TeacherIds { get; set; } = new();
}

// ---------- enrollments, classes, attendance ----------
public class EnrollRequest
{
    [Required, RegularExpression(Rules.Code)] public string CourseId { get; set; } = "";
    [Required, RegularExpression(Rules.Code)] public string CycleId { get; set; } = "";
}

public class CancelEnrollmentRequest
{
    [StringLength(100)] public string? Reason { get; set; }
}

public class ClassRequest
{
    [Required, StringLength(100, MinimumLength = 1)] public string ClassTitle { get; set; } = "";
    [Required] public DateOnly? ClassDate { get; set; }
    [Required] public TimeOnly? StartTime { get; set; }
    [Required] public TimeOnly? EndTime { get; set; }
    public string? TeacherId { get; set; }
}

public class AttendanceEntry
{
    [Required] public string StudentId { get; set; } = "";
    public bool Present { get; set; }
    public TimeOnly? TimeArrive { get; set; }
    public TimeOnly? TimeLeave { get; set; }
}

public class AttendanceUpdateRequest
{
    [Required] public List<AttendanceEntry> Entries { get; set; } = new();
}

// ---------- learning content ----------
public class ModuleRequest
{
    [Required, StringLength(200, MinimumLength = 1)] public string Title { get; set; } = "";
    public int? Position { get; set; }
}

public class LessonRequest
{
    [Required, StringLength(200, MinimumLength = 1)] public string Title { get; set; } = "";
    [RegularExpression("^(video|reading)$")] public string Kind { get; set; } = "reading";
    public string? VideoUrl { get; set; }
    public string Body { get; set; } = "";
    public string? ResourceUrl { get; set; }
    public int? Position { get; set; }
}

/// <summary>
/// Partial update. Title, Kind, Body and Position change only when sent. VideoUrl and ResourceUrl
/// may be set to null explicitly, so we remember whether the JSON contained them.
/// </summary>
public class LessonUpdateRequest
{
    [StringLength(200, MinimumLength = 1)] public string? Title { get; set; }
    [RegularExpression("^(video|reading)$")] public string? Kind { get; set; }
    public string? Body { get; set; }
    public int? Position { get; set; }

    private string? _videoUrl;
    private string? _resourceUrl;

    [JsonIgnore] public bool VideoUrlSet { get; private set; }
    [JsonIgnore] public bool ResourceUrlSet { get; private set; }

    public string? VideoUrl { get => _videoUrl; set { _videoUrl = value; VideoUrlSet = true; } }
    public string? ResourceUrl { get => _resourceUrl; set { _resourceUrl = value; ResourceUrlSet = true; } }
}

public class ChoiceRequest
{
    [Required, StringLength(500, MinimumLength = 1)] public string Text { get; set; } = "";
    public bool IsCorrect { get; set; }
}

public class QuestionRequest
{
    [Required] public string Text { get; set; } = "";
    [Required, MinLength(2), MaxLength(8)] public List<ChoiceRequest> Choices { get; set; } = new();
}

public class QuizRequest
{
    [Required, StringLength(200, MinimumLength = 1)] public string Title { get; set; } = "";
    [Range(1, 100)] public int PassMark { get; set; } = 70;
    [Required, MinLength(1)] public List<QuestionRequest> Questions { get; set; } = new();
}

public class AttemptRequest
{
    /// <summary>question id to chosen choice id</summary>
    public Dictionary<int, int> Answers { get; set; } = new();
}
