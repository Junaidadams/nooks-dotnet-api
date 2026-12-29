using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.ListingPhotos;

public sealed record ListingPhotoShortDto
{
    public required Guid Id { get; init; }
    public required string Url { get; init; }
    public required int SortOrder { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }

    public static Expression<Func<ListingPhoto, ListingPhotoShortDto>> QueryProjection(string publicBaseUrl) => x =>
        new ListingPhotoShortDto
        {
            Id = x.Id,
            Url = publicBaseUrl + x.StorageKey,
            SortOrder = x.SortOrder,
            Width = x.Width,
            Height = x.Height
        };
}
