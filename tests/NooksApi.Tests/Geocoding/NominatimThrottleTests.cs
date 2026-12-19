using System.Diagnostics;
using NooksApi.Options;
using NooksApi.Services.Geocoding;
using Xunit;

namespace NooksApi.Tests.Geocoding;

public class NominatimThrottleTests
{
    [Fact]
    public async Task SpacesRequestsByTheMinimumInterval()
    {
        using var throttle = new NominatimThrottle(Microsoft.Extensions.Options.Options.Create(new NominatimSettings
        {
            BaseUrl = "https://example.test/",
            UserAgent = "Tests",
            MinimumRequestIntervalMilliseconds = 300
        }));

        var started = Stopwatch.GetTimestamp();

        await throttle.WaitAsync();
        await throttle.WaitAsync();
        await throttle.WaitAsync();

        Assert.True(Stopwatch.GetElapsedTime(started) >= TimeSpan.FromMilliseconds(550));
    }
}
