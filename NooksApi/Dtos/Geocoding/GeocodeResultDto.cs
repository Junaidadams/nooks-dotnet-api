namespace NooksApi.Dtos.Geocoding;

public sealed record GeocodeResultDto
{
    public required string DisplayName { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public string? AddressLine { get; init; }
    public string? Suburb { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
}
