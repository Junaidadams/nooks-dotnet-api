using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Listings;

public sealed record SearchListingsQuery(
    string Q,
    ListingCategory? Category = null,
    int[]? CertifierIds = null,
    bool IncludeNotCertified = false,
    int Page = 1,
    int PageSize = 20);
