using NooksApi.Constants;

namespace NooksApi.Services;

public class OpeningHoursService
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public OpeningHoursService(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(LocationConstants.TimeZoneId);
    }

    public OpeningMoment GetCurrentMoment()
    {
        var localNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone);

        return new OpeningMoment(
            localNow.DayOfWeek,
            localNow.AddDays(-1).DayOfWeek,
            TimeOnly.FromDateTime(localNow.DateTime));
    }
}
