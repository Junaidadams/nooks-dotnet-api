using System.Text.Json.Serialization;

namespace NooksApi.Services.Geocoding;

public sealed record NominatimPlaceDto
{
    [JsonPropertyName("display_name")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("lat")]
    public string? Lat { get; init; }

    [JsonPropertyName("lon")]
    public string? Lon { get; init; }

    [JsonPropertyName("address")]
    public NominatimAddressDto? Address { get; init; }
}
