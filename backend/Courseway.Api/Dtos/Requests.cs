using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Courseway.Api.Dtos;

public class RegisterRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(120, MinimumLength = 1)] public string FullName { get; set; } = "";
    [Required, StringLength(64, MinimumLength = 8)] public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class EmailTokenRequest
{
    [Required] public string Token { get; set; } = "";
}

public class EmailAddressRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
}

public class PasswordResetRequest
{
    [Required] public string Token { get; set; } = "";
    [Required, StringLength(64, MinimumLength = 8)] public string Password { get; set; } = "";
}

public class DeleteAccountRequest
{
    [Required] public string Password { get; set; } = "";
}

public class UserAdminUpdateRequest
{
    [RegularExpression("^(student|instructor|admin)$")] public string? Role { get; set; }
    public bool? IsActive { get; set; }
}

public class CourseCreateRequest
{
    [Required, StringLength(200, MinimumLength = 1)] public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    [RegularExpression("^(beginner|intermediate|advanced)$")] public string Level { get; set; } = "beginner";
}

public class CourseUpdateRequest
{
    [StringLength(200, MinimumLength = 1)] public string? Title { get; set; }
    public string? Description { get; set; }
    [RegularExpression("^(beginner|intermediate|advanced)$")] public string? Level { get; set; }
    public bool? IsPublished { get; set; }
}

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
