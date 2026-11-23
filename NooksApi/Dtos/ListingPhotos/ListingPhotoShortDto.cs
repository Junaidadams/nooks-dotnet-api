using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.ListingPhotos;

public sealed record ListingPhotoShortDto
{
    public required Guid Id { get; init; }
    public required string StorageKey { get; init; }
    public required int SortOrder { get; init; }

    public static Expression<Func<ListingPhoto, ListingPhotoShortDto>> QueryProjection => x =>
        new ListingPhotoShortDto
        {
            Id = x.Id,
            StorageKey = x.StorageKey,
            SortOrder = x.SortOrder
        };
}
