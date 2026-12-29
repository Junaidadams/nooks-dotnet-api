using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Dtos.OpeningPeriods;

namespace NooksApi.Helpers;

public static class OpeningPeriodExpressions
{
    public static Expression<Func<OpeningPeriod, bool>> IsOpenAt(OpeningMomentDto moment)
    {
        var day = moment.Day;
        var previousDay = moment.PreviousDay;
        var time = moment.Time;

        return period => period.Active && (
            (period.Day == day
             && period.OpensAt <= time
             && (period.ClosesAt > time || period.ClosesAt <= period.OpensAt))
            || (period.Day == previousDay
                && period.ClosesAt <= period.OpensAt
                && period.ClosesAt > time));
    }
}
