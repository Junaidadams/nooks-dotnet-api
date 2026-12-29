using Microsoft.AspNetCore.Authentication;
using NooksApi.Constants;
using NooksApi.Options;

namespace NooksApi.Extensions;

public static class GoogleAuthExtensions
{
    public static IServiceCollection AddApiGoogleAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(nameof(GoogleAuthSettings)).Get<GoogleAuthSettings>();

        if (settings is null || !settings.IsConfigured)
        {
            return services;
        }

        services.AddAuthentication()
            .AddGoogle(AuthConstants.GoogleScheme, options =>
            {
                options.ClientId = settings.ClientId;
                options.ClientSecret = settings.ClientSecret;
                options.ClaimActions.MapJsonKey(AuthConstants.GoogleEmailVerifiedClaim, "email_verified");
            });

        return services;
    }
}
