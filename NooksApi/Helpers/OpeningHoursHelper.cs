using NooksApi.Constants;
using NooksApi.Dtos.OpeningPeriods;

namespace NooksApi.Helpers;

public static class OpeningHoursHelper
{
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById(LocationConstants.TimeZoneId);

    public static OpeningMomentDto GetCurrentMoment(TimeProvider timeProvider)
    {
        var localNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), TimeZone);

        return new OpeningMomentDto(
            localNow.DayOfWeek,
            localNow.AddDays(-1).DayOfWeek,
            TimeOnly.FromDateTime(localNow.DateTime));
    }
}
