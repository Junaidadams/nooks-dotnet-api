namespace NooksApi.Endpoints.Photos;

public static class PhotoEndpoints
{
    public static IEndpointRouteBuilder MapPhotos(this IEndpointRouteBuilder endpoint)
    {
        new UploadListingPhotoEndpoint().MapEndpoint(endpoint);
        new DeleteListingPhotoEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}
