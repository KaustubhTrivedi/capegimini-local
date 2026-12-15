namespace Alms.Leaves.Application.Options;

/// <summary>Configuration section <c>Leaves</c>.</summary>
public sealed class LeaveCreditOptions
{
    public const string SectionName = "Leaves";

    /// <summary>Days credited on the first of every month, by grade, e.g. <c>"G1": 1.0</c>.</summary>
    public Dictionary<string, decimal> MonthlyCredit { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Days for <paramref name="grade"/> (case-insensitive), or null when the grade is not configured.</summary>
    public decimal? DaysFor(string? grade)
    {
        if (string.IsNullOrWhiteSpace(grade)) return null;
        var key = grade.Trim();
        foreach (var (name, days) in MonthlyCredit)
            if (string.Equals(name.Trim(), key, StringComparison.OrdinalIgnoreCase))
                return days;
        return null;
    }
}
