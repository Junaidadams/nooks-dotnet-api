namespace NooksApi.Options;

public record NominatimSettings
{
    public required string BaseUrl { get; set; }
    public required string UserAgent { get; set; }
    public int MinimumRequestIntervalMilliseconds { get; set; } = 1100;
    public int CacheDays { get; set; } = 30;
}
