using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;
using NooksApi.Extensions;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class ConfirmEmailEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/auth/confirm-email",
                async (ConfirmEmailRequest request, AccountService service) =>
                {
                    var result = await service.ConfirmEmailAsync(request);

                    return result.Succeeded ? Results.NoContent() : Results.ValidationProblem(result.Errors!);
                })
            .WithValidation<ConfirmEmailRequest>()
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("ConfirmEmail")
            .WithTags("Auth")
            .Produces(StatusCodes.Status204NoContent);
    }
}
