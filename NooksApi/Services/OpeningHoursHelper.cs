using NooksApi.Constants;

namespace NooksApi.Services;

public static class OpeningHoursHelper
{
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById(LocationConstants.TimeZoneId);

    public static OpeningMoment GetCurrentMoment(TimeProvider timeProvider)
    {
        var localNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), TimeZone);

        return new OpeningMoment(
            localNow.DayOfWeek,
            localNow.AddDays(-1).DayOfWeek,
            TimeOnly.FromDateTime(localNow.DateTime));
    }
}
