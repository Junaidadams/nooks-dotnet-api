using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.OpeningPeriods;

public sealed record OpeningPeriodShortDto
{
    public required Guid Id { get; init; }
    public required DayOfWeek Day { get; init; }
    public required TimeOnly OpensAt { get; init; }
    public required TimeOnly ClosesAt { get; init; }

    public static Expression<Func<OpeningPeriod, OpeningPeriodShortDto>> QueryProjection => x =>
        new OpeningPeriodShortDto
        {
            Id = x.Id,
            Day = x.Day,
            OpensAt = x.OpensAt,
            ClosesAt = x.ClosesAt
        };
}
