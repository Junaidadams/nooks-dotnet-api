using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.OpeningPeriods;

public sealed record OpeningPeriodLongDto
{
    public required Guid Id { get; init; }
    public required Guid ListingId { get; init; }
    public required DayOfWeek Day { get; init; }
    public required TimeOnly OpensAt { get; init; }
    public required TimeOnly ClosesAt { get; init; }
    public required bool Active { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }

    public static Expression<Func<OpeningPeriod, OpeningPeriodLongDto>> QueryProjection => x =>
        new OpeningPeriodLongDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            Day = x.Day,
            OpensAt = x.OpensAt,
            ClosesAt = x.ClosesAt,
            Active = x.Active,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        };
}
