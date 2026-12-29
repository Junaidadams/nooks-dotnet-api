namespace NooksApi.Endpoints.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuth(this IEndpointRouteBuilder endpoint)
    {
        new RegisterEndpoint().MapEndpoint(endpoint);
        new ConfirmEmailEndpoint().MapEndpoint(endpoint);
        new ResendConfirmationEndpoint().MapEndpoint(endpoint);
        new LoginEndpoint().MapEndpoint(endpoint);
        new LogoutEndpoint().MapEndpoint(endpoint);
        new ForgotPasswordEndpoint().MapEndpoint(endpoint);
        new ResetPasswordEndpoint().MapEndpoint(endpoint);
        new GoogleLoginEndpoint().MapEndpoint(endpoint);
        new GoogleCallbackEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}
