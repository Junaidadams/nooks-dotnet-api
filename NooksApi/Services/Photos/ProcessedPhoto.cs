namespace NooksApi.Services.Photos;

public enum PhotoProcessingStatus
{
    Processed = 0,
    UnsupportedImage = 1,
    DimensionsTooLarge = 2
}

public sealed record ProcessedPhoto(PhotoProcessingStatus Status, byte[] Content, int Width, int Height)
{
    public static ProcessedPhoto Failed(PhotoProcessingStatus status) => new(status, [], 0, 0);
}
