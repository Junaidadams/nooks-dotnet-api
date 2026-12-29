using NooksApi.Constants;

namespace NooksApi.Services.Auth;

public static class ReturnPath
{
    public static string Sanitize(string? path)
    {
        var isSafe = !string.IsNullOrWhiteSpace(path)
            && path.StartsWith('/')
            && !path.StartsWith("//", StringComparison.Ordinal)
            && !path.StartsWith("/\\", StringComparison.Ordinal)
            && !path.Any(char.IsControl);

        return isSafe ? path! : AuthConstants.DefaultReturnPath;
    }
}
