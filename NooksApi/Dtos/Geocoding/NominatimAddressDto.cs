using System.Text.Json.Serialization;

namespace NooksApi.Services.Geocoding;

public sealed record NominatimAddressDto
{
    [JsonPropertyName("house_number")]
    public string? HouseNumber { get; init; }

    [JsonPropertyName("road")]
    public string? Road { get; init; }

    [JsonPropertyName("suburb")]
    public string? Suburb { get; init; }

    [JsonPropertyName("neighbourhood")]
    public string? Neighbourhood { get; init; }

    [JsonPropertyName("city_district")]
    public string? CityDistrict { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("town")]
    public string? Town { get; init; }

    [JsonPropertyName("village")]
    public string? Village { get; init; }

    [JsonPropertyName("postcode")]
    public string? Postcode { get; init; }
}
