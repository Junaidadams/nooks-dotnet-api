using System.Globalization;
using NooksApi.Dtos.Geocoding;

namespace NooksApi.Services.Geocoding;

public class NominatimClient
{
    private const int SearchResultLimit = 5;
    private const string CountryCode = "za";

    private readonly HttpClient _httpClient;
    private readonly NominatimThrottle _throttle;

    public NominatimClient(HttpClient httpClient, NominatimThrottle throttle)
    {
        _httpClient = httpClient;
        _throttle = throttle;
    }

    public async Task<List<GeocodeResultDto>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var url = $"search?q={Uri.EscapeDataString(query)}&format=jsonv2&addressdetails=1&countrycodes={CountryCode}&limit={SearchResultLimit}";

        var places = await GetAsync<List<NominatimPlaceDto>>(url, cancellationToken) ?? [];

        return places
            .Select(ToResult)
            .OfType<GeocodeResultDto>()
            .ToList();
    }

    public async Task<GeocodeResultDto?> ReverseAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var lat = latitude.ToString(CultureInfo.InvariantCulture);
        var lon = longitude.ToString(CultureInfo.InvariantCulture);
        var url = $"reverse?lat={lat}&lon={lon}&format=jsonv2&addressdetails=1&zoom=18";

        var place = await GetAsync<NominatimPlaceDto>(url, cancellationToken);

        return place is null ? null : ToResult(place);
    }

    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
    {
        await _throttle.WaitAsync(cancellationToken);

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
    }

    private static GeocodeResultDto? ToResult(NominatimPlaceDto place)
    {
        var latitudeParsed = double.TryParse(place.Lat, CultureInfo.InvariantCulture, out var latitude);
        var longitudeParsed = double.TryParse(place.Lon, CultureInfo.InvariantCulture, out var longitude);

        if (!latitudeParsed || !longitudeParsed || place.DisplayName is null)
        {
            return null;
        }

        var address = place.Address;
        var addressLine = string.Join(' ', new[] { address?.HouseNumber, address?.Road }.Where(x => !string.IsNullOrWhiteSpace(x)));

        return new GeocodeResultDto
        {
            DisplayName = place.DisplayName,
            Latitude = latitude,
            Longitude = longitude,
            AddressLine = addressLine.Length > 0 ? addressLine : null,
            Suburb = address?.Suburb ?? address?.Neighbourhood ?? address?.CityDistrict,
            City = address?.City ?? address?.Town ?? address?.Village,
            Postcode = address?.Postcode
        };
    }
}
