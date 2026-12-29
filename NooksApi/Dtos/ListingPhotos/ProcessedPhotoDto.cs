using NooksApi.Data.Enums;

namespace NooksApi.Dtos.ListingPhotos;

public sealed record ProcessedPhotoDto(PhotoProcessingStatus Status, byte[] Content, int Width, int Height)
{
    public static ProcessedPhotoDto Failed(PhotoProcessingStatus status) => new(status, [], 0, 0);
}
