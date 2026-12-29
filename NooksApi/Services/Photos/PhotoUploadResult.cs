using NooksApi.Dtos.ListingPhotos;

namespace NooksApi.Services.Photos;

public enum PhotoUploadStatus
{
    Created = 0,
    ListingNotFound = 1,
    TooManyPhotos = 2,
    DailyLimitReached = 3,
    StorageFull = 4,
    FileTooLarge = 5,
    UnsupportedImage = 6,
    DimensionsTooLarge = 7
}

public sealed record PhotoUploadResult(PhotoUploadStatus Status, ListingPhotoShortDto? Photo = null);
