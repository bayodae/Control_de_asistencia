using Sicad.Api.Services;

namespace Sicad.Api.UnitTests;

public sealed class HorarioRulesTests
{
    [Theory]
    [InlineData("08:00", "10:00", "09:00", "11:00", true)]
    [InlineData("08:00", "10:00", "08:00", "10:00", true)]
    [InlineData("08:00", "10:00", "10:00", "12:00", false)]
    [InlineData("10:00", "12:00", "08:00", "10:00", false)]
    public void TimeRangesOverlap_UsesHalfOpenIntervals(
        string firstStart,
        string firstEnd,
        string secondStart,
        string secondEnd,
        bool expected)
    {
        var result = HorarioConflictService.TimeRangesOverlap(
            TimeOnly.Parse(firstStart, System.Globalization.CultureInfo.InvariantCulture),
            TimeOnly.Parse(firstEnd, System.Globalization.CultureInfo.InvariantCulture),
            TimeOnly.Parse(secondStart, System.Globalization.CultureInfo.InvariantCulture),
            TimeOnly.Parse(secondEnd, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(expected, result);
    }
}
