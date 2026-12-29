namespace NooksApi.Data.Enums;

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
