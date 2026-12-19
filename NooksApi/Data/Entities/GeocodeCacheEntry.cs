namespace NooksApi.Data.Entities;

public class GeocodeCacheEntry
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string CacheKey { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
