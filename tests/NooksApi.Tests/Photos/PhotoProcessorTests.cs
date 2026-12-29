using System.Text;
using NooksApi.Data.Enums;
using NooksApi.Dtos.ListingPhotos;
using NooksApi.Helpers;
using NooksApi.Options;
using NooksApi.Tests.Infrastructure;
using SkiaSharp;
using Xunit;

namespace NooksApi.Tests.Photos;

public class PhotoProcessorTests
{
    private static PhotoProcessor CreateProcessor()
        => new(Microsoft.Extensions.Options.Options.Create(new PhotoUploadSettings()));

    private static ProcessedPhotoDto Process(byte[] content)
    {
        using var stream = new MemoryStream(content);

        return CreateProcessor().Process(stream);
    }

    private static bool IsWebp(byte[] content)
        => Encoding.ASCII.GetString(content, 0, 4) == "RIFF" && Encoding.ASCII.GetString(content, 8, 4) == "WEBP";

    [Fact]
    public void LargeJpegIsShrunkToTheLongEdgeLimitAndEncodedAsWebp()
    {
        var result = Process(TestImages.Create(3200, 2400));

        Assert.Equal(PhotoProcessingStatus.Processed, result.Status);
        Assert.True(IsWebp(result.Content));
        Assert.Equal(1600, result.Width);
        Assert.Equal(1200, result.Height);
    }

    [Fact]
    public void SmallImageIsNotUpscaled()
    {
        var result = Process(TestImages.Create(400, 300));

        Assert.Equal(PhotoProcessingStatus.Processed, result.Status);
        Assert.Equal(400, result.Width);
        Assert.Equal(300, result.Height);
    }

    [Fact]
    public void PngIsAccepted()
    {
        var result = Process(TestImages.Create(300, 200, SKEncodedImageFormat.Png));

        Assert.Equal(PhotoProcessingStatus.Processed, result.Status);
        Assert.True(IsWebp(result.Content));
    }

    [Fact]
    public void ExifOrientationIsAppliedAndMetadataIsRemoved()
    {
        var rotated = TestImages.WithExifOrientation(TestImages.Create(200, 100), orientation: 6);

        var result = Process(rotated);

        Assert.Equal(PhotoProcessingStatus.Processed, result.Status);
        Assert.Equal(100, result.Width);
        Assert.Equal(200, result.Height);
        Assert.DoesNotContain("Exif", Encoding.ASCII.GetString(result.Content));
    }

    [Fact]
    public void NonImageBytesAreRejected()
    {
        var result = Process(Encoding.UTF8.GetBytes("this is definitely not an image"));

        Assert.Equal(PhotoProcessingStatus.UnsupportedImage, result.Status);
    }

    [Fact]
    public void ImageWithTooManyPixelsIsRejectedBeforeDecoding()
    {
        var result = Process(TestImages.Create(5000, 4000, SKEncodedImageFormat.Png));

        Assert.Equal(PhotoProcessingStatus.DimensionsTooLarge, result.Status);
    }
}
