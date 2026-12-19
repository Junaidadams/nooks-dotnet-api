using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Listings;

public sealed record NearbyListingsQuery(
    double Latitude,
    double Longitude,
    double RadiusKm = 5,
    ListingCategory? Category = null,
    int[]? CertifierIds = null,
    bool IncludeNotCertified = false,
    bool OpenNow = false,
    int Page = 1,
    int PageSize = 20);
