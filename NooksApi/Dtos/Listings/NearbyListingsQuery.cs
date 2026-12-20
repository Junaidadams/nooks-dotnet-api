using NooksApi.Constants;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Listings;

public sealed record NearbyListingsQuery(
    double Latitude,
    double Longitude,
    double RadiusKm = LocationConstants.DefaultRadiusKm,
    ListingCategory? Category = null,
    int[]? CertifierIds = null,
    bool IncludeNotCertified = false,
    bool OpenNow = false,
    int Page = PaginationConstants.FirstPage,
    int PageSize = PaginationConstants.DefaultPageSize);
