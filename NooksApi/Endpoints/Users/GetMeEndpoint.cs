using System.Security.Claims;
using NooksApi.Dtos.Users;
using NooksApi.Extensions;
using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Users;

public sealed class GetMeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/me",
                async (ClaimsPrincipal user, AccountService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetRequiredUserId();

                    var profile = await service.GetProfileAsync(userId, cancellationToken);

                    return profile is null ? Results.NotFound() : Results.Ok(profile);
                })
            .RequireAuthorization()
            .WithName("GetMe")
            .WithTags("Users")
            .Produces<UserLongDto>()
            .Produces(StatusCodes.Status404NotFound);
    }
}
