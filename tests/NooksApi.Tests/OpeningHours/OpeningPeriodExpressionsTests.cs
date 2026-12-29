using NooksApi.Data.Entities;
using NooksApi.Dtos.OpeningPeriods;
using NooksApi.Helpers;
using Xunit;

namespace NooksApi.Tests.OpeningHours;

public class OpeningPeriodExpressionsTests
{
    private static OpeningPeriod Period(DayOfWeek day, string opensAt, string closesAt, bool active = true)
    {
        var period = new OpeningPeriod
        {
            Day = day,
            OpensAt = TimeOnly.Parse(opensAt),
            ClosesAt = TimeOnly.Parse(closesAt)
        };

        if (!active)
        {
            period.Deactivate();
        }

        return period;
    }

    private static bool IsOpen(OpeningPeriod[] periods, DayOfWeek day, string time)
    {
        var moment = new OpeningMomentDto(day, day == DayOfWeek.Sunday ? DayOfWeek.Saturday : day - 1, TimeOnly.Parse(time));
        var isOpen = OpeningPeriodExpressions.IsOpenAt(moment).Compile();

        return periods.Any(isOpen);
    }

    [Theory]
    [InlineData("08:59", false)]
    [InlineData("09:00", true)]
    [InlineData("12:00", true)]
    [InlineData("16:59", true)]
    [InlineData("17:00", false)]
    public void SinglePeriodOpensInclusiveAndClosesExclusive(string time, bool expected)
    {
        var periods = new[] { Period(DayOfWeek.Monday, "09:00", "17:00") };

        Assert.Equal(expected, IsOpen(periods, DayOfWeek.Monday, time));
    }

    [Theory]
    [InlineData("10:00", true)]
    [InlineData("12:30", false)]
    [InlineData("13:00", false)]
    [InlineData("14:00", true)]
    [InlineData("16:59", true)]
    [InlineData("17:00", false)]
    public void FridaySplitForJumuahIsClosedBetweenPeriods(string time, bool expected)
    {
        var periods = new[]
        {
            Period(DayOfWeek.Friday, "09:00", "12:30"),
            Period(DayOfWeek.Friday, "14:00", "17:00")
        };

        Assert.Equal(expected, IsOpen(periods, DayOfWeek.Friday, time));
    }

    [Theory]
    [InlineData(DayOfWeek.Saturday, "17:59", false)]
    [InlineData(DayOfWeek.Saturday, "18:00", true)]
    [InlineData(DayOfWeek.Saturday, "23:59", true)]
    [InlineData(DayOfWeek.Sunday, "00:00", true)]
    [InlineData(DayOfWeek.Sunday, "01:59", true)]
    [InlineData(DayOfWeek.Sunday, "02:00", false)]
    [InlineData(DayOfWeek.Sunday, "18:00", false)]
    public void OvernightPeriodSpillsIntoTheNextDay(DayOfWeek day, string time, bool expected)
    {
        var periods = new[] { Period(DayOfWeek.Saturday, "18:00", "02:00") };

        Assert.Equal(expected, IsOpen(periods, day, time));
    }

    [Theory]
    [InlineData(DayOfWeek.Saturday, "23:59", true)]
    [InlineData(DayOfWeek.Sunday, "00:00", false)]
    public void PeriodClosingAtMidnightEndsAtMidnight(DayOfWeek day, string time, bool expected)
    {
        var periods = new[] { Period(DayOfWeek.Saturday, "18:00", "00:00") };

        Assert.Equal(expected, IsOpen(periods, day, time));
    }

    [Theory]
    [InlineData("00:00")]
    [InlineData("12:00")]
    [InlineData("23:59")]
    public void IdenticalOpenAndCloseTimesMeanOpenAllDay(string time)
    {
        var periods = new[] { Period(DayOfWeek.Wednesday, "00:00", "00:00") };

        Assert.True(IsOpen(periods, DayOfWeek.Wednesday, time));
        Assert.False(IsOpen(periods, DayOfWeek.Thursday, time));
    }

    [Fact]
    public void DayWithoutPeriodsIsClosed()
    {
        var periods = new[] { Period(DayOfWeek.Monday, "09:00", "17:00") };

        Assert.False(IsOpen(periods, DayOfWeek.Sunday, "12:00"));
    }

    [Fact]
    public void InactivePeriodsAreIgnored()
    {
        var periods = new[] { Period(DayOfWeek.Monday, "09:00", "17:00", active: false) };

        Assert.False(IsOpen(periods, DayOfWeek.Monday, "12:00"));
    }
}
