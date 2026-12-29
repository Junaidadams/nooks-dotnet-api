namespace NooksApi.Endpoints.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUsers(this IEndpointRouteBuilder endpoint)
    {
        new GetMeEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}
