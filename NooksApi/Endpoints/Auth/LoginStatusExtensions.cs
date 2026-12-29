using NooksApi.Services.Auth;

namespace NooksApi.Endpoints.Auth;

public static class LoginStatusExtensions
{
    public static IResult ToHttpResult(this LoginStatus status) => status switch
    {
        LoginStatus.Succeeded => Results.NoContent(),
        LoginStatus.EmailNotConfirmed => Results.Problem(
            title: "Confirm your email before signing in.",
            statusCode: StatusCodes.Status403Forbidden),
        LoginStatus.LockedOut => Results.Problem(
            title: "Too many failed attempts. Try again later.",
            statusCode: StatusCodes.Status429TooManyRequests),
        _ => Results.Problem(
            title: "Invalid email or password.",
            statusCode: StatusCodes.Status401Unauthorized)
    };
}
