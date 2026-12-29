using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class GoogleLoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/auth/google",
                async (string? returnUrl, ExternalLoginService service) =>
                {
                    var properties = await service.CreateGoogleChallengeAsync(returnUrl);

                    return properties is null
                        ? Results.NotFound()
                        : Results.Challenge(properties, [AuthConstants.GoogleScheme]);
                })
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("GoogleLogin")
            .WithTags("Auth")
            .Produces(StatusCodes.Status302Found)
            .Produces(StatusCodes.Status404NotFound);
    }
}
