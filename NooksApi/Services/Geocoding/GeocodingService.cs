using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Dtos.Geocoding;
using NooksApi.Options;

namespace NooksApi.Services.Geocoding;

public class GeocodingService
{
    private readonly NooksDbContext _dbContext;
    private readonly NominatimClient _nominatimClient;
    private readonly TimeProvider _timeProvider;
    private readonly NominatimSettings _settings;

    public GeocodingService(
        NooksDbContext dbContext,
        NominatimClient nominatimClient,
        TimeProvider timeProvider,
        IOptions<NominatimSettings> settings)
    {
        _dbContext = dbContext;
        _nominatimClient = nominatimClient;
        _timeProvider = timeProvider;
        _settings = settings.Value;
    }

    public async Task<List<GeocodeResultDto>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var normalizedQuery = string.Join(' ', query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        var cacheKey = $"search:{normalizedQuery.ToLowerInvariant()}";

        var cachedResults = await GetCachedResultsAsync(cacheKey, cancellationToken);

        if (cachedResults is not null)
        {
            return cachedResults;
        }

        var results = await _nominatimClient.SearchAsync(normalizedQuery, cancellationToken);
        await StoreResultsAsync(cacheKey, results, cancellationToken);

        return results;
    }

    public async Task<GeocodeResultDto?> ReverseAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var cacheKey = string.Create(CultureInfo.InvariantCulture, $"reverse:{latitude:F5},{longitude:F5}");

        var cachedResults = await GetCachedResultsAsync(cacheKey, cancellationToken);

        if (cachedResults is not null)
        {
            return cachedResults.FirstOrDefault();
        }

        var result = await _nominatimClient.ReverseAsync(latitude, longitude, cancellationToken);
        var results = result is null ? [] : new List<GeocodeResultDto> { result };
        await StoreResultsAsync(cacheKey, results, cancellationToken);

        return result;
    }

    private async Task<List<GeocodeResultDto>?> GetCachedResultsAsync(string cacheKey, CancellationToken cancellationToken)
    {
        var oldestValid = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-_settings.CacheDays);

        var entry = await _dbContext.GeocodeCacheEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CacheKey == cacheKey && x.CreatedAt > oldestValid, cancellationToken);

        return entry is null
            ? null
            : JsonSerializer.Deserialize<List<GeocodeResultDto>>(entry.ResponseJson);
    }

    private async Task StoreResultsAsync(string cacheKey, List<GeocodeResultDto> results, CancellationToken cancellationToken)
    {
        var responseJson = JsonSerializer.Serialize(results);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var entry = await _dbContext.GeocodeCacheEntries
            .FirstOrDefaultAsync(x => x.CacheKey == cacheKey, cancellationToken);

        if (entry is null)
        {
            _dbContext.GeocodeCacheEntries.Add(new GeocodeCacheEntry
            {
                CacheKey = cacheKey,
                ResponseJson = responseJson,
                CreatedAt = now
            });
        }
        else
        {
            entry.ResponseJson = responseJson;
            entry.CreatedAt = now;
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.ChangeTracker.Clear();
        }
    }
}
