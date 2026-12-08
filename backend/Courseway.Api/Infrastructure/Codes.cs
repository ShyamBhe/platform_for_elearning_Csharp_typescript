using Microsoft.EntityFrameworkCore;

namespace Courseway.Api.Infrastructure;

/// <summary>Generates the next business code for varchar(10) keys, for example S000001 or T000007.</summary>
public static class Codes
{
    public static async Task<string> NextAsync(
        IQueryable<string> existingIds, string prefix, CancellationToken cancellationToken = default)
    {
        var ids = await existingIds.Where(id => id.StartsWith(prefix)).ToListAsync(cancellationToken);
        var max = ids
            .Select(id => int.TryParse(id.AsSpan(prefix.Length), out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return prefix + (max + 1).ToString("D6");
    }
}
