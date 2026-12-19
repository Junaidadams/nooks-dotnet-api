using System.Diagnostics;
using Microsoft.Extensions.Options;
using NooksApi.Options;

namespace NooksApi.Services.Geocoding;

public sealed class NominatimThrottle : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeSpan _minimumInterval;
    private long _lastRequestTimestamp;

    public NominatimThrottle(IOptions<NominatimSettings> settings)
    {
        _minimumInterval = TimeSpan.FromMilliseconds(settings.Value.MinimumRequestIntervalMilliseconds);
    }

    public async Task WaitAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var remaining = _minimumInterval - Stopwatch.GetElapsedTime(_lastRequestTimestamp);

            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining, cancellationToken);
            }

            _lastRequestTimestamp = Stopwatch.GetTimestamp();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();
}
