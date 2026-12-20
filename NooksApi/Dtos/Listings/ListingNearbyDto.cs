using System.Linq.Expressions;
using System.Text.Json.Serialization;
using NetTopologySuite.Geometries;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Services;

namespace NooksApi.Dtos.Listings;

public sealed record ListingNearbyDto
{
    public required Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required ListingCategory Category { get; init; }
    public string? Suburb { get; init; }
    [JsonIgnore]
    public Point Location { get; init; } = null!;
    public double Latitude => Location.Y;
    public double Longitude => Location.X;
    public required double DistanceMeters { get; init; }
    public required double RatingAverage { get; init; }
    public required int RatingCount { get; init; }
    public required HalaalStatus HalaalStatus { get; init; }
    public string? CertifierShortName { get; init; }
    public required int LikeCount { get; init; }
    public bool? IsOpenNow { get; init; }

    public static Expression<Func<Listing, ListingNearbyDto>> QueryProjection(Point origin, OpeningMoment moment)
    {
        var isOpen = OpeningPeriodExpressions.IsOpenAt(moment);

        return x => new ListingNearbyDto
        {
            Id = x.Id,
            Slug = x.Slug,
            Name = x.Name,
            Category = x.Category,
            Suburb = x.Suburb,
            Location = x.Location,
            DistanceMeters = x.Location.Distance(origin),
            RatingAverage = x.RatingAverage,
            RatingCount = x.RatingCount,
            HalaalStatus = x.HalaalStatus,
            CertifierShortName = x.Certifier != null ? x.Certifier.ShortName : null,
            LikeCount = x.Likes.Count,
            IsOpenNow = x.OpeningPeriods.Any(o => o.Active)
                ? (bool?)x.OpeningPeriods.AsQueryable().Any(isOpen)
                : null
        };
    }
}
