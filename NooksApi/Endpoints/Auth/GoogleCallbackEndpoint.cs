using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class GoogleCallbackEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet(AuthConstants.GoogleCallbackPath,
                async (string? returnUrl, ExternalLoginService service) =>
                {
                    var redirectUrl = await service.CompleteGoogleLoginAsync(returnUrl);

                    return Results.Redirect(redirectUrl);
                })
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("GoogleCallback")
            .WithTags("Auth")
            .Produces(StatusCodes.Status302Found);
    }
}
