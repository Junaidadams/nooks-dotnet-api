using System.Collections.Concurrent;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Storage;
using NooksApi.Services.Storage;

namespace NooksApi.Tests.Infrastructure;

public sealed class InMemoryStorageService : IStorageService
{
    private const string BaseUrl = "https://img.test/";

    private readonly ConcurrentDictionary<(StorageBucket Bucket, string Key), StoredFile> _files = new();

    public sealed record StoredFile(byte[] Content, string ContentType);

    public string PublicBaseUrl => BaseUrl;

    public IReadOnlyCollection<string> Keys(StorageBucket bucket)
        => _files.Keys.Where(x => x.Bucket == bucket).Select(x => x.Key).ToList();

    public StoredFile? Get(StorageBucket bucket, string key)
        => _files.GetValueOrDefault((bucket, key));

    public string GetPublicUrl(string key) => $"{BaseUrl}{key}";

    public async Task UploadAsync(
        StorageBucket bucket,
        string key,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        _files[(bucket, key)] = new StoredFile(buffer.ToArray(), contentType);
    }

    public Task<string> CreateUploadUrlAsync(
        StorageBucket bucket,
        string key,
        string contentType,
        CancellationToken cancellationToken = default)
        => Task.FromResult($"https://upload.test/{bucket}/{key}");

    public Task<string> CreatePrivateDownloadUrlAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult($"https://download.test/{key}");

    public Task<StoredObjectInfoDto?> GetObjectInfoAsync(
        StorageBucket bucket,
        string key,
        CancellationToken cancellationToken = default)
    {
        var file = Get(bucket, key);

        return Task.FromResult(file is null ? null : new StoredObjectInfoDto(file.Content.Length, file.ContentType));
    }

    public Task DeleteAsync(StorageBucket bucket, string key, CancellationToken cancellationToken = default)
    {
        _files.TryRemove((bucket, key), out _);

        return Task.CompletedTask;
    }
}
