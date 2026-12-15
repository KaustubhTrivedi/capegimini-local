using Alms.Leaves.Domain.Entities;

namespace Alms.Leaves.Tests;

public sealed class WorkingDaysTests
{
    [Theory]
    [InlineData("2026-12-07", "2026-12-07", 1)] // Monday
    [InlineData("2026-12-07", "2026-12-11", 5)] // Mon-Fri
    [InlineData("2026-12-07", "2026-12-13", 5)] // Mon-Sun
    [InlineData("2026-12-12", "2026-12-13", 0)] // weekend only
    [InlineData("2026-12-11", "2026-12-14", 2)] // Fri-Mon
    [InlineData("2026-12-01", "2026-12-31", 23)]
    [InlineData("2026-01-01", "2026-12-31", 261)]
    [InlineData("2026-12-08", "2026-12-07", 0)] // end before start
    public void Counts_monday_to_friday(string start, string end, int expected) =>
        Assert.Equal(expected, WorkingDays.Count(DateOnly.Parse(start), DateOnly.Parse(end)));

    [Fact]
    public void Matches_day_by_day_count_for_every_short_range()
    {
        var origin = new DateOnly(2026, 11, 1);
        for (var offset = 0; offset < 14; offset++)
        for (var length = 0; length < 40; length++)
        {
            var start = origin.AddDays(offset);
            var end = start.AddDays(length);
            var expected = Enumerable.Range(0, length + 1).Count(i => WorkingDays.IsWorkingDay(start.AddDays(i)));
            Assert.Equal(expected, WorkingDays.Count(start, end));
        }
    }

    [Fact]
    public void Counts_only_the_part_inside_a_range()
    {
        // Leave Mon 2026-11-30 .. Fri 2026-12-04; December part is Tue-Fri.
        Assert.Equal(4, WorkingDays.CountWithin(new(2026, 11, 30), new(2026, 12, 4), new(2026, 12, 1), new(2026, 12, 31)));
        Assert.Equal(0, WorkingDays.CountWithin(new(2026, 11, 2), new(2026, 11, 6), new(2026, 12, 1), new(2026, 12, 31)));
    }
}
