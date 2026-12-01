using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Courseway.Api.Infrastructure;

/// <summary>Thrown by controllers; the middleware in Program.cs turns it into {"detail": "..."} like the old API did.</summary>
public sealed class ApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public static class ValidationResponse
{
    private static readonly JsonNamingPolicy Snake = JsonNamingPolicy.SnakeCaseLower;

    /// <summary>422 with {"detail":[{"loc":["body","field"],"msg":"..."}]}, the shape the React app already understands.</summary>
    public static IActionResult Create(ActionContext context)
    {
        var detail = context.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .SelectMany(kv => kv.Value!.Errors.Select(e => new
            {
                loc = new[] { "body", ToSnake(kv.Key) },
                msg = string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value" : e.ErrorMessage,
            }))
            .ToList();

        return new ObjectResult(new { detail }) { StatusCode = StatusCodes.Status422UnprocessableEntity };
    }

    private static string ToSnake(string key) =>
        string.Join(".", key.Replace("$.", "").Split('.').Select(part =>
        {
            var bracket = part.IndexOf('[');
            return bracket < 0
                ? Snake.ConvertName(part)
                : Snake.ConvertName(part[..bracket]) + part[bracket..];
        }));
}
