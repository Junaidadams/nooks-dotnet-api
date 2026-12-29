using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/auth/logout",
                async (AccountService service) =>
                {
                    await service.LogoutAsync();

                    return Results.NoContent();
                })
            .RequireAuthorization()
            .WithName("Logout")
            .WithTags("Auth")
            .Produces(StatusCodes.Status204NoContent);
    }
}
