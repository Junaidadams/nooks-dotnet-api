using NooksApi.Constants;
using NooksApi.Dtos.Auth;
using NooksApi.Extensions;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class ForgotPasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/auth/forgot-password",
                async (ForgotPasswordRequest request, AuthService service, CancellationToken cancellationToken) =>
                {
                    await service.ForgotPasswordAsync(request.Email, cancellationToken);

                    return Results.Accepted();
                })
            .WithValidation<ForgotPasswordRequest>()
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("ForgotPassword")
            .WithTags("Auth")
            .Produces(StatusCodes.Status202Accepted);
    }
}
