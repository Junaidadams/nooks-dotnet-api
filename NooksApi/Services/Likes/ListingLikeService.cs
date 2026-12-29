using Microsoft.EntityFrameworkCore;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Common;
using NooksApi.Dtos.Likes;
using NooksApi.Dtos.Listings;
using NooksApi.Helpers;
using NooksApi.Services.Storage;
using Npgsql;

namespace NooksApi.Services.Likes;

public class ListingLikeService
{
    private const int MaxNamedLikers = 10;
    private const string UniqueViolationSqlState = "23505";

    private readonly NooksDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly IStorageService _storage;

    public ListingLikeService(NooksDbContext dbContext, TimeProvider timeProvider, IStorageService storage)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _storage = storage;
    }

    public async Task<bool> LikeAsync(Guid userId, string slug, CancellationToken cancellationToken = default)
    {
        var listingId = await FindPublicListingIdAsync(slug, cancellationToken);

        if (listingId is null)
        {
            return false;
        }

        var alreadyLiked = await _dbContext.ListingLikes
            .AnyAsync(x => x.UserId == userId && x.ListingId == listingId, cancellationToken);

        if (alreadyLiked)
        {
            return true;
        }

        _dbContext.ListingLikes.Add(new ListingLike { UserId = userId, ListingId = listingId.Value });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: UniqueViolationSqlState })
        {
            _dbContext.ChangeTracker.Clear();
        }

        return true;
    }

    public async Task<bool> UnlikeAsync(Guid userId, string slug, CancellationToken cancellationToken = default)
    {
        var listingId = await _dbContext.Listings
            .Where(x => x.Slug == slug)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (listingId is null)
        {
            return false;
        }

        await _dbContext.ListingLikes
            .Where(x => x.UserId == userId && x.ListingId == listingId)
            .ExecuteDeleteAsync(cancellationToken);

        return true;
    }

    public async Task<ListingLikesDto?> GetLikesAsync(string slug, CancellationToken cancellationToken = default)
    {
        var listingId = await FindPublicListingIdAsync(slug, cancellationToken);

        if (listingId is null)
        {
            return null;
        }

        var likeCount = await _dbContext.ListingLikes
            .CountAsync(x => x.ListingId == listingId, cancellationToken);

        var likers = await _dbContext.ListingLikes
            .AsNoTracking()
            .Where(x => x.ListingId == listingId
                        && !x.User!.LikesAreAnonymous
                        && x.User.DisplayName != null
                        && x.User.DisplayName != "")
            .OrderByDescending(x => x.LikedAt)
            .Take(MaxNamedLikers)
            .Select(x => x.User!.DisplayName!)
            .ToListAsync(cancellationToken);

        return new ListingLikesDto
        {
            LikeCount = likeCount,
            Likers = likers
        };
    }

    public async Task<PagedResultDto<ListingShortDto>> GetMyLikesAsync(
        Guid userId,
        MyLikesQuery query,
        CancellationToken cancellationToken = default)
    {
        var likes = _dbContext.ListingLikes
            .AsNoTracking()
            .Where(x => x.UserId == userId
                        && x.Listing!.Active
                        && x.Listing.Status == ListingStatus.Approved);

        var totalCount = await likes.CountAsync(cancellationToken);

        var items = await likes
            .OrderByDescending(x => x.LikedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => x.Listing!)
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

    public Task<List<Guid>> GetMyLikedListingIdsAsync(Guid userId, CancellationToken cancellationToken = default)
        => _dbContext.ListingLikes
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.ListingId)
            .ToListAsync(cancellationToken);

    public Task<LikeSettingsDto?> GetSettingsAsync(Guid userId, CancellationToken cancellationToken = default)
        => _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new LikeSettingsDto { IsAnonymous = x.LikesAreAnonymous })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> UpdateSettingsAsync(Guid userId, bool isAnonymous, CancellationToken cancellationToken = default)
    {
        var updatedRows = await _dbContext.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.LikesAreAnonymous, isAnonymous), cancellationToken);

        return updatedRows > 0;
    }

    private Task<Guid?> FindPublicListingIdAsync(string slug, CancellationToken cancellationToken)
        => _dbContext.Listings
            .Where(x => x.Slug == slug && x.Active && x.Status == ListingStatus.Approved)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
}
