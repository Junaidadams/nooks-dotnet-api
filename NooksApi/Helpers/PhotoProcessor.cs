using Microsoft.Extensions.Options;
using NooksApi.Constants;
using NooksApi.Data.Enums;
using NooksApi.Dtos.ListingPhotos;
using NooksApi.Options;
using SkiaSharp;

namespace NooksApi.Helpers;

public class PhotoProcessor
{
    private readonly PhotoUploadSettings _settings;

    public PhotoProcessor(IOptions<PhotoUploadSettings> settings)
    {
        _settings = settings.Value;
    }

    public ProcessedPhotoDto Process(Stream source)
    {
        using var codec = SKCodec.Create(source);

        if (codec is null || !PhotoConstants.AllowedFormats.Contains(codec.EncodedFormat))
        {
            return ProcessedPhotoDto.Failed(PhotoProcessingStatus.UnsupportedImage);
        }

        if ((long)codec.Info.Width * codec.Info.Height > _settings.MaxPixels)
        {
            return ProcessedPhotoDto.Failed(PhotoProcessingStatus.DimensionsTooLarge);
        }

        using var decoded = SKBitmap.Decode(codec);

        if (decoded is null)
        {
            return ProcessedPhotoDto.Failed(PhotoProcessingStatus.UnsupportedImage);
        }

        using var resized = ResizeToLongEdge(decoded);
        using var oriented = ApplyOrientation(resized ?? decoded, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(oriented);
        using var data = image.Encode(SKEncodedImageFormat.Webp, _settings.WebpQuality);

        if (data is null)
        {
            return ProcessedPhotoDto.Failed(PhotoProcessingStatus.UnsupportedImage);
        }

        return new ProcessedPhotoDto(PhotoProcessingStatus.Processed, data.ToArray(), oriented.Width, oriented.Height);
    }

    private SKBitmap? ResizeToLongEdge(SKBitmap source)
    {
        var longEdge = Math.Max(source.Width, source.Height);

        if (longEdge <= _settings.MaxLongEdgePixels)
        {
            return null;
        }

        var scale = (double)_settings.MaxLongEdgePixels / longEdge;
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));

        return source.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
    }

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft)
        {
            return source.Copy();
        }

        var swapsAxes = origin is SKEncodedOrigin.LeftTop
            or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;

        var width = source.Width;
        var height = source.Height;
        var target = new SKBitmap(swapsAxes ? height : width, swapsAxes ? width : height);

        using var canvas = new SKCanvas(target);

        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Translate(width, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.Translate(width, height);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Translate(0, height);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.SetMatrix(new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1));
                break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(height, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.SetMatrix(new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1));
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, width);
                canvas.RotateDegrees(-90);
                break;
        }

        canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), null);

        return target;
    }
}
