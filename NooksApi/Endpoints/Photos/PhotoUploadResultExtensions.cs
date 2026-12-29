using NooksApi.Data.Enums;
using NooksApi.Dtos.ListingPhotos;

namespace NooksApi.Endpoints.Photos;

public static class PhotoUploadResultExtensions
{
    public static IResult ToHttpResult(this PhotoUploadResultDto result, string slug) => result.Status switch
    {
        PhotoUploadStatus.Created => Results.Created($"/listings/{slug}", result.Photo),
        PhotoUploadStatus.ListingNotFound => Results.NotFound(),
        PhotoUploadStatus.TooManyPhotos => Problem(
            "This listing already has the maximum number of photos.", StatusCodes.Status409Conflict),
        PhotoUploadStatus.DailyLimitReached => Problem(
            "You have reached the daily upload limit.", StatusCodes.Status429TooManyRequests),
        PhotoUploadStatus.StorageFull => Problem(
            "Photo uploads are temporarily unavailable.", StatusCodes.Status503ServiceUnavailable),
        PhotoUploadStatus.FileTooLarge => Problem(
            "The image is too large.", StatusCodes.Status413PayloadTooLarge),
        PhotoUploadStatus.UnsupportedImage => Problem(
            "The file must be a JPEG, PNG or WebP image.", StatusCodes.Status415UnsupportedMediaType),
        PhotoUploadStatus.DimensionsTooLarge => Problem(
            "The image dimensions are too large.", StatusCodes.Status422UnprocessableEntity),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };

    private static IResult Problem(string title, int statusCode) =>
        Results.Problem(title: title, statusCode: statusCode);
}
