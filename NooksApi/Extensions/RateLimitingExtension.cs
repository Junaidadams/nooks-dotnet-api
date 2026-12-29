using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;

namespace NooksApi.Extensions;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                CreateFixedWindowPartition(context, permitLimit: 100));

            options.AddPolicy(RateLimitConstants.AuthStrict, context =>
                CreateFixedWindowPartition(context, permitLimit: 10));

            options.AddPolicy(RateLimitConstants.PublicWrite, context =>
                CreateFixedWindowPartition(context, permitLimit: 20));

            options.AddPolicy(RateLimitConstants.Geocode, context =>
                CreateFixedWindowPartition(context, permitLimit: 20));

            options.AddPolicy(RateLimitConstants.PhotoUpload, _ =>
                RateLimitPartition.GetConcurrencyLimiter(RateLimitConstants.PhotoUpload, _ => new ConcurrencyLimiterOptions
                {
                    PermitLimit = 2,
                    QueueLimit = 0
                }));
        });

        return services;
    }

    private static RateLimitPartition<string> CreateFixedWindowPartition(HttpContext context, int permitLimit)
    {
        return RateLimitPartition.GetFixedWindowLimiter(GetPartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    }

    private static string GetPartitionKey(HttpContext context)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        return userId is not null
            ? $"user:{userId}"
            : $"ip:{context.Connection.RemoteIpAddress}";
    }
}
