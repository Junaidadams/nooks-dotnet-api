namespace NooksApi.Options;

public record PhotoUploadSettings
{
    public long MaxBytes { get; set; } = 5 * 1024 * 1024;
    public long MaxPixels { get; set; } = 16_000_000;
    public int MaxLongEdgePixels { get; set; } = 1600;
    public int WebpQuality { get; set; } = 80;
    public int MaxPhotosPerListing { get; set; } = 8;
    public int MaxUploadsPerUserPerDay { get; set; } = 20;
    public long TotalStorageLimitBytes { get; set; } = 8L * 1024 * 1024 * 1024;
}
