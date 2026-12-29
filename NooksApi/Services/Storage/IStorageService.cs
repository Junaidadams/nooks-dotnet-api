using NooksApi.Data.Enums;
using NooksApi.Dtos.Storage;

namespace NooksApi.Services.Storage;

public interface IStorageService
{
    string PublicBaseUrl { get; }

    string GetPublicUrl(string key);

    Task UploadAsync(
        StorageBucket bucket,
        string key,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<string> CreateUploadUrlAsync(StorageBucket bucket, string key, string contentType, CancellationToken cancellationToken = default);

    Task<string> CreatePrivateDownloadUrlAsync(string key, CancellationToken cancellationToken = default);

    Task<StoredObjectInfoDto?> GetObjectInfoAsync(StorageBucket bucket, string key, CancellationToken cancellationToken = default);

    Task DeleteAsync(StorageBucket bucket, string key, CancellationToken cancellationToken = default);
}
