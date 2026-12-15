namespace Alms.Leaves.Domain.Entities;

/// <summary>Working days are Monday to Friday. Public holidays are not modelled.</summary>
public static class WorkingDays
{
    public static bool IsWorkingDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    /// <summary>Working days from <paramref name="start"/> to <paramref name="end"/>, both included. 0 when end is before start.</summary>
    public static int Count(DateOnly start, DateOnly end)
    {
        if (end < start) return 0;
        var total = end.DayNumber - start.DayNumber + 1;
        var weeks = total / 7;
        var count = weeks * 5;
        // The remaining 0-6 days after the whole weeks.
        for (var day = start.AddDays(weeks * 7); day <= end; day = day.AddDays(1))
            if (IsWorkingDay(day)) count++;
        return count;
    }

    /// <summary>Working days of the range <paramref name="start"/>..<paramref name="end"/> that fall inside <paramref name="from"/>..<paramref name="to"/>.</summary>
    public static int CountWithin(DateOnly start, DateOnly end, DateOnly from, DateOnly to) =>
        Count(start > from ? start : from, end < to ? end : to);
}
