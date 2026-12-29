using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;
using NooksApi.Extensions;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class ResendConfirmationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/auth/resend-confirmation",
                async (ResendConfirmationRequest request, AccountService service, CancellationToken cancellationToken) =>
                {
                    await service.ResendConfirmationAsync(request.Email, cancellationToken);

                    return Results.Accepted();
                })
            .WithValidation<ResendConfirmationRequest>()
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("ResendConfirmation")
            .WithTags("Auth")
            .Produces(StatusCodes.Status202Accepted);
    }
}
