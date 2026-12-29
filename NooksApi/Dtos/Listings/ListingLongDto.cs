using System.Linq.Expressions;
using System.Text.Json.Serialization;
using NetTopologySuite.Geometries;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.ListingPhotos;
using NooksApi.Dtos.OpeningPeriods;
using NooksApi.Helpers;

namespace NooksApi.Dtos.Listings;

public sealed record ListingLongDto
{
    public required Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required ListingCategory Category { get; init; }
    public string? AddressLine { get; init; }
    public required string Suburb { get; init; }
    [JsonIgnore]
    public Point Location { get; init; } = null!;
    public double Latitude => Location.Y;
    public double Longitude => Location.X;
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Website { get; init; }
    public required ListingStatus Status { get; init; }
    public required HalaalStatus HalaalStatus { get; init; }
    public int? CertifierId { get; init; }
    public string? CertifierName { get; init; }
    public string? CertifierShortName { get; init; }
    public DateOnly? CertificateExpiresOn { get; init; }
    public string? HalaalNote { get; init; }
    public DateTime? LastVerifiedAt { get; init; }
    public Guid? LastVerifiedById { get; init; }
    public Guid? SubmittedById { get; init; }
    public required double RatingAverage { get; init; }
    public required int RatingCount { get; init; }
    public required int LikeCount { get; init; }
    public required bool Active { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public required List<ListingPhotoShortDto> Photos { get; init; }
    public required List<OpeningPeriodShortDto> OpeningPeriods { get; init; }
    public bool? IsOpenNow { get; init; }

    public static Expression<Func<Listing, ListingLongDto>> QueryProjection(OpeningMomentDto moment, string publicBaseUrl)
    {
        var isOpen = OpeningPeriodExpressions.IsOpenAt(moment);

        return x => new ListingLongDto
        {
            Id = x.Id,
            Slug = x.Slug,
            Name = x.Name,
            Description = x.Description,
            Category = x.Category,
            AddressLine = x.AddressLine,
            Suburb = x.Suburb,
            Location = x.Location,
            Phone = x.Phone,
            Email = x.Email,
            Website = x.Website,
            Status = x.Status,
            HalaalStatus = x.HalaalStatus,
            CertifierId = x.CertifierId,
            CertifierName = x.Certifier != null ? x.Certifier.Name : null,
            CertifierShortName = x.Certifier != null ? x.Certifier.ShortName : null,
            CertificateExpiresOn = x.CertificateExpiresOn,
            HalaalNote = x.HalaalNote,
            LastVerifiedAt = x.LastVerifiedAt,
            LastVerifiedById = x.LastVerifiedById,
            SubmittedById = x.SubmittedById,
            RatingAverage = x.RatingAverage,
            RatingCount = x.RatingCount,
            LikeCount = x.Likes.Count,
            Active = x.Active,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt,
            Photos = x.Photos
                .AsQueryable()
                .Where(p => p.Active)
                .OrderBy(p => p.SortOrder)
                .Select(ListingPhotoShortDto.QueryProjection(publicBaseUrl))
                .ToList(),
            OpeningPeriods = x.OpeningPeriods
                .AsQueryable()
                .Where(o => o.Active)
                .OrderBy(o => o.Day)
                .ThenBy(o => o.OpensAt)
                .Select(OpeningPeriodShortDto.QueryProjection)
                .ToList(),
            IsOpenNow = x.OpeningPeriods.Any(o => o.Active)
                ? (bool?)x.OpeningPeriods.AsQueryable().Any(isOpen)
                : null
        };
    }
}
