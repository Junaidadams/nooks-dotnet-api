using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.ListingPhotos;

public sealed record ListingPhotoLongDto
{
    public required Guid Id { get; init; }
    public required Guid ListingId { get; init; }
    public required string StorageKey { get; init; }
    public required int SortOrder { get; init; }
    public Guid? UploadedById { get; init; }
    public required bool Active { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }

    public static Expression<Func<ListingPhoto, ListingPhotoLongDto>> QueryProjection => x =>
        new ListingPhotoLongDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            StorageKey = x.StorageKey,
            SortOrder = x.SortOrder,
            UploadedById = x.UploadedById,
            Active = x.Active,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        };
}
