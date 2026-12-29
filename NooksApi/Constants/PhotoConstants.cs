using SkiaSharp;

namespace NooksApi.Constants;

public static class PhotoConstants
{
    public const string WebpContentType = "image/webp";
    public const string WebpExtension = "webp";
    public const int CopyBufferSize = 81920;

    public static readonly HashSet<SKEncodedImageFormat> AllowedFormats =
    [
        SKEncodedImageFormat.Jpeg,
        SKEncodedImageFormat.Png,
        SKEncodedImageFormat.Webp
    ];
}
