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

    public async Task<List<ListingShortDto>> GetAllListingsAsync(CancellationToken cancellationToken = default)
    {
        var listings = await _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Active)
            .Select(ListingShortDto.QueryProjection)
            .ToListAsync(cancellationToken);

        return listings;
    }
    
    public async Task<ListingLongDto?> GetListingByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var listing = await _dbContext.Listings
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ListingLongDto.QueryProjection)
            .FirstOrDefaultAsync(cancellationToken);
        
        return listing;
    }
}