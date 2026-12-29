using NooksApi.Constants;
using NooksApi.Dtos.Auth;
using NooksApi.Extensions;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class RegisterEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/auth/register",
                async (RegisterRequest request, AuthService service, CancellationToken cancellationToken) =>
                {
                    var result = await service.RegisterAsync(request, cancellationToken);

                    return result.Succeeded ? Results.Accepted() : Results.ValidationProblem(result.Errors!);
                })
            .WithValidation<RegisterRequest>()
            .RequireRateLimiting(RateLimitConstants.AuthStrict)
            .WithName("Register")
            .WithTags("Auth")
            .Produces(StatusCodes.Status202Accepted);
    }
}
