using Microsoft.EntityFrameworkCore;
using NooksApi.Data;
using NooksApi.Dtos.Listings;

namespace NooksApi.Services;

public class ListingService
{
    private readonly NooksDbContext _dbContext;

    public ListingService(NooksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ListingShortDto>> GetAllListings(CancellationToken cancellationToken = default)
    {
        var listings = await _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Active)
            .Select(ListingShortDto.QueryProjection)
            .ToListAsync(cancellationToken);

        return listings;
    }
}