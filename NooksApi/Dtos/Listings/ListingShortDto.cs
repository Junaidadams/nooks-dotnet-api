using System.Linq.Expressions;
using System.Text.Json.Serialization;
using NetTopologySuite.Geometries;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.ListingPhotos;
using NooksApi.Dtos.OpeningPeriods;
using NooksApi.Helpers;

namespace NooksApi.Dtos.Listings;

public sealed record ListingShortDto
{
    public required Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required ListingCategory Category { get; init; }
    public required string Suburb { get; init; }
    [JsonIgnore]
    public Point Location { get; init; } = null!;
    public double Latitude => Location.Y;
    public double Longitude => Location.X;
    public double? DistanceMeters { get; init; }
    public required double RatingAverage { get; init; }
    public required int RatingCount { get; init; }
    public required ListingStatus Status { get; init; }
    public required HalaalStatus HalaalStatus { get; init; }
    public string? CertifierShortName { get; init; }
    public required int LikeCount { get; init; }
    public bool? IsOpenNow { get; init; }
    public required List<ListingPhotoShortDto> Photos { get; init; }

    public static Expression<Func<Listing, ListingShortDto>> QueryProjection(OpeningMomentDto moment, string publicBaseUrl, Point? origin = null)
    {
        var isOpen = OpeningPeriodExpressions.IsOpenAt(moment);

        return x => new ListingShortDto
        {
            Id = x.Id,
            Slug = x.Slug,
            Name = x.Name,
            Category = x.Category,
            Suburb = x.Suburb,
            Location = x.Location,
            DistanceMeters = origin == null ? null : (double?)x.Location.Distance(origin),
            RatingAverage = x.RatingAverage,
            RatingCount = x.RatingCount,
            Status = x.Status,
            HalaalStatus = x.HalaalStatus,
            CertifierShortName = x.Certifier != null ? x.Certifier.ShortName : null,
            LikeCount = x.Likes.Count,
            IsOpenNow = x.OpeningPeriods.Any(o => o.Active)
                ? (bool?)x.OpeningPeriods.AsQueryable().Any(isOpen)
                : null,
            Photos = x.Photos
                .AsQueryable()
                .Where(p => p.Active)
                .OrderBy(p => p.SortOrder)
                .Select(ListingPhotoShortDto.QueryProjection(publicBaseUrl))
                .ToList()
        };
    }
}
