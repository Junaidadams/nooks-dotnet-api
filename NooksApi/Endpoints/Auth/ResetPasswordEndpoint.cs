using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;
using NooksApi.Extensions;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class ResetPasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/auth/reset-password",
                async (ResetPasswordRequest request, AccountService service) =>
                {
                    var result = await service.ResetPasswordAsync(request);

                    return result.Succeeded ? Results.NoContent() : Results.ValidationProblem(result.Errors!);
                })
            .WithValidation<ResetPasswordRequest>()
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("ResetPassword")
            .WithTags("Auth")
            .Produces(StatusCodes.Status204NoContent);
    }
}
