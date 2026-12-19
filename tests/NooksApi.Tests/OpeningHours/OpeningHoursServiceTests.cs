using NooksApi.Services;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.OpeningHours;

public class OpeningHoursServiceTests
{
    [Fact]
    public void ConvertsUtcToSouthAfricanTime()
    {
        var service = new OpeningHoursService(new FixedTimeProvider(new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero)));

        var moment = service.GetCurrentMoment();

        Assert.Equal(DayOfWeek.Friday, moment.Day);
        Assert.Equal(DayOfWeek.Thursday, moment.PreviousDay);
        Assert.Equal(new TimeOnly(12, 0), moment.Time);
    }

    [Fact]
    public void RollsOverToTheNextLocalDay()
    {
        var service = new OpeningHoursService(new FixedTimeProvider(new DateTimeOffset(2026, 12, 18, 22, 30, 0, TimeSpan.Zero)));

        var moment = service.GetCurrentMoment();

        Assert.Equal(DayOfWeek.Saturday, moment.Day);
        Assert.Equal(DayOfWeek.Friday, moment.PreviousDay);
        Assert.Equal(new TimeOnly(0, 30), moment.Time);
    }
}
