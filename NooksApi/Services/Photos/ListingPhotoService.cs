using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.ListingPhotos;
using NooksApi.Options;
using NooksApi.Services.Storage;

namespace NooksApi.Services.Photos;

public enum PhotoDeleteStatus
{
    Deleted = 0,
    NotFound = 1,
    Forbidden = 2
}

public class ListingPhotoService
{
    private readonly NooksDbContext _dbContext;
    private readonly IStorageService _storage;
    private readonly PhotoProcessor _processor;
    private readonly PhotoUploadSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ListingPhotoService> _logger;

    public ListingPhotoService(
        NooksDbContext dbContext,
        IStorageService storage,
        PhotoProcessor processor,
        IOptions<PhotoUploadSettings> settings,
        TimeProvider timeProvider,
        ILogger<ListingPhotoService> logger)
    {
        _dbContext = dbContext;
        _storage = storage;
        _processor = processor;
        _settings = settings.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<PhotoUploadResult> UploadAsync(
        Guid userId,
        string slug,
        Stream body,
        long? contentLength,
        CancellationToken cancellationToken = default)
    {
        if (contentLength > _settings.MaxBytes)
        {
            return new PhotoUploadResult(PhotoUploadStatus.FileTooLarge);
        }

        var listingId = await _dbContext.Listings
            .Where(x => x.Slug == slug && x.Active && x.Status == ListingStatus.Approved)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (listingId is null)
        {
            return new PhotoUploadResult(PhotoUploadStatus.ListingNotFound);
        }

        var photoCount = await _dbContext.ListingPhotos
            .CountAsync(x => x.ListingId == listingId && x.Active, cancellationToken);

        if (photoCount >= _settings.MaxPhotosPerListing)
        {
            return new PhotoUploadResult(PhotoUploadStatus.TooManyPhotos);
        }

        var since = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-1);
        var uploadsToday = await _dbContext.ListingPhotos
            .CountAsync(x => x.UploadedById == userId && x.CreatedAt >= since, cancellationToken);

        if (uploadsToday >= _settings.MaxUploadsPerUserPerDay)
        {
            return new PhotoUploadResult(PhotoUploadStatus.DailyLimitReached);
        }

        var storedBytes = await _dbContext.ListingPhotos.SumAsync(x => x.SizeBytes, cancellationToken);

        if (storedBytes >= _settings.TotalStorageLimitBytes)
        {
            return new PhotoUploadResult(PhotoUploadStatus.StorageFull);
        }

        using var buffer = await ReadWithLimitAsync(body, cancellationToken);

        if (buffer is null)
        {
            return new PhotoUploadResult(PhotoUploadStatus.FileTooLarge);
        }

        var processed = await Task.Run(() => _processor.Process(buffer), cancellationToken);

        if (processed.Status == PhotoProcessingStatus.UnsupportedImage)
        {
            return new PhotoUploadResult(PhotoUploadStatus.UnsupportedImage);
        }

        if (processed.Status == PhotoProcessingStatus.DimensionsTooLarge)
        {
            return new PhotoUploadResult(PhotoUploadStatus.DimensionsTooLarge);
        }

        var key = StorageKeys.ListingPhoto(listingId.Value, PhotoConstants.WebpExtension);

        using (var content = new MemoryStream(processed.Content))
        {
            await _storage.UploadAsync(StorageBucket.Public, key, content, PhotoConstants.WebpContentType, cancellationToken);
        }

        var highestSortOrder = await _dbContext.ListingPhotos
            .Where(x => x.ListingId == listingId)
            .MaxAsync(x => (int?)x.SortOrder, cancellationToken);

        var photo = new ListingPhoto
        {
            ListingId = listingId.Value,
            StorageKey = key,
            SortOrder = (highestSortOrder ?? 0) + 1,
            SizeBytes = processed.Content.Length,
            Width = processed.Width,
            Height = processed.Height,
            UploadedById = userId
        };

        try
        {
            _dbContext.ListingPhotos.Add(photo);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await DeleteStoredObjectAsync(key);
            throw;
        }

        return new PhotoUploadResult(PhotoUploadStatus.Created, new ListingPhotoShortDto
        {
            Id = photo.Id,
            Url = _storage.GetPublicUrl(key),
            SortOrder = photo.SortOrder,
            Width = photo.Width,
            Height = photo.Height
        });
    }

    public async Task<PhotoDeleteStatus> DeleteAsync(
        Guid userId,
        string slug,
        Guid photoId,
        CancellationToken cancellationToken = default)
    {
        var photo = await _dbContext.ListingPhotos
            .FirstOrDefaultAsync(x => x.Id == photoId && x.Listing!.Slug == slug, cancellationToken);

        if (photo is null)
        {
            return PhotoDeleteStatus.NotFound;
        }

        if (photo.UploadedById != userId)
        {
            return PhotoDeleteStatus.Forbidden;
        }

        var key = photo.StorageKey;

        _dbContext.ListingPhotos.Remove(photo);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await DeleteStoredObjectAsync(key);

        return PhotoDeleteStatus.Deleted;
    }

    private async Task<MemoryStream?> ReadWithLimitAsync(Stream body, CancellationToken cancellationToken)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[PhotoConstants.CopyBufferSize];

        var read = await body.ReadAsync(chunk, cancellationToken);

        while (read > 0)
        {
            if (buffer.Length + read > _settings.MaxBytes)
            {
                await buffer.DisposeAsync();
                return null;
            }

            buffer.Write(chunk, 0, read);
            read = await body.ReadAsync(chunk, cancellationToken);
        }

        buffer.Position = 0;

        return buffer;
    }

    private async Task DeleteStoredObjectAsync(string key)
    {
        try
        {
            await _storage.DeleteAsync(StorageBucket.Public, key);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Could not delete stored object {Key}", key);
        }
    }
}
