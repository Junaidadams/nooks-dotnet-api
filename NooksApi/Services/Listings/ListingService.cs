using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Common;
using NooksApi.Dtos.Listings;
using NooksApi.Helpers;
using NooksApi.Services.Storage;

namespace NooksApi.Services.Listings;

public class ListingService
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(LocationConstants.Wgs84Srid);

    private readonly NooksDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly IStorageService _storage;

    public ListingService(NooksDbContext dbContext, TimeProvider timeProvider, IStorageService storage)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _storage = storage;
    }

    public async Task<List<ListingShortDto>> GetAllListingsAsync(CancellationToken cancellationToken = default)
    {
        var listings = await _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Active)
            .Select(ListingShortDto.QueryProjection(OpeningHoursHelper.GetCurrentMoment(_timeProvider), _storage.PublicBaseUrl))
            .ToListAsync(cancellationToken);

        return listings;
    }
    
    public async Task<ListingLongDto?> GetListingByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ListingLongDto.QueryProjection(OpeningHoursHelper.GetCurrentMoment(_timeProvider), _storage.PublicBaseUrl))
            .FirstOrDefaultAsync(cancellationToken);
        
        return listing;
    }

    public async Task<ListingLongDto?> GetListingBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Slug == slug && x.Active && x.Status == ListingStatus.Approved)
            .Select(ListingLongDto.QueryProjection(OpeningHoursHelper.GetCurrentMoment(_timeProvider), _storage.PublicBaseUrl))
            .FirstOrDefaultAsync(cancellationToken);

        return listing;
    }

    public async Task<PagedResultDto<ListingShortDto>> GetNearbyListingsAsync(
        NearbyListingsQuery query,
        CancellationToken cancellationToken = default)
    {
        var origin = GeometryFactory.CreatePoint(new Coordinate(query.Longitude, query.Latitude));
        var radiusMeters = query.RadiusKm * 1000;

        var moment = OpeningHoursHelper.GetCurrentMoment(_timeProvider);

        var listings = FilterPublicListings(query.Category, query.CertifierIds, query.IncludeNotCertified)
            .Where(x => x.Location.IsWithinDistance(origin, radiusMeters));

        if (query.OpenNow)
        {
            var isOpen = OpeningPeriodExpressions.IsOpenAt(moment);
            listings = listings.Where(x => x.OpeningPeriods.AsQueryable().Any(isOpen));
        }

        var totalCount = await listings.CountAsync(cancellationToken);

        var items = await listings
            .OrderBy(x => x.Location.Distance(origin))
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ListingShortDto.QueryProjection(moment, _storage.PublicBaseUrl, origin))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ListingShortDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PagedResultDto<ListingShortDto>> SearchListingsAsync(
        SearchListingsQuery query,
        CancellationToken cancellationToken = default)
    {
        var pattern = $"%{EscapeLikePattern(query.Q.Trim())}%";

        var listings = FilterPublicListings(query.Category, query.CertifierIds, query.IncludeNotCertified)
            .Where(x => EF.Functions.ILike(x.Name, pattern)
                        || EF.Functions.ILike(x.Suburb, pattern));

        var totalCount = await listings.CountAsync(cancellationToken);

        var items = await listings
            .OrderBy(x => x.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ListingShortDto.QueryProjection(OpeningHoursHelper.GetCurrentMoment(_timeProvider), _storage.PublicBaseUrl))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ListingShortDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    private IQueryable<Listing> FilterPublicListings(
        ListingCategory? category,
        int[]? certifierIds,
        bool includeNotCertified)
    {
        var listings = _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Active && x.Status == ListingStatus.Approved);

        if (!includeNotCertified)
        {
            listings = listings.Where(x => x.HalaalStatus == HalaalStatus.Certified);
        }

        if (category.HasValue)
        {
            listings = listings.Where(x => x.Category == category.Value);
        }

        if (certifierIds is { Length: > 0 })
        {
            listings = listings.Where(x => x.CertifierId != null && certifierIds.Contains(x.CertifierId.Value));
        }

        return listings;
    }

    private static string EscapeLikePattern(string value)
        => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
