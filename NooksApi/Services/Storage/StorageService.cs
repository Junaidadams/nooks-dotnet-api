using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Storage;
using NooksApi.Options;

namespace NooksApi.Services.Storage;

public class StorageService : IStorageService
{
    private readonly IAmazonS3 _s3;
    private readonly StorageSettings _settings;
    private readonly TimeProvider _timeProvider;

    public StorageService(IAmazonS3 s3, IOptions<StorageSettings> settings, TimeProvider timeProvider)
    {
        _s3 = s3;
        _settings = settings.Value;
        _timeProvider = timeProvider;
    }

    public string PublicBaseUrl => $"{_settings.PublicBaseUrl.TrimEnd('/')}/";

    public string GetPublicUrl(string key) => $"{PublicBaseUrl}{key}";

    public Task UploadAsync(
        StorageBucket bucket,
        string key,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = GetBucketName(bucket),
            Key = key,
            InputStream = content,
            ContentType = contentType,
            UseChunkEncoding = false,
            DisablePayloadSigning = true
        };

        return _s3.PutObjectAsync(request, cancellationToken);
    }

    public Task<string> CreateUploadUrlAsync(
        StorageBucket bucket,
        string key,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = GetBucketName(bucket),
            Key = key,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Expires = _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(_settings.UploadUrlExpiryMinutes)
        };

        return _s3.GetPreSignedURLAsync(request);
    }

    public Task<string> CreatePrivateDownloadUrlAsync(string key, CancellationToken cancellationToken = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _settings.PrivateBucketName,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(_settings.DownloadUrlExpiryMinutes)
        };

        return _s3.GetPreSignedURLAsync(request);
    }

    public async Task<StoredObjectInfoDto?> GetObjectInfoAsync(
        StorageBucket bucket,
        string key,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _s3.GetObjectMetadataAsync(GetBucketName(bucket), key, cancellationToken);

            return new StoredObjectInfoDto(response.ContentLength, response.Headers.ContentType);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task DeleteAsync(StorageBucket bucket, string key, CancellationToken cancellationToken = default)
        => _s3.DeleteObjectAsync(GetBucketName(bucket), key, cancellationToken);

    private string GetBucketName(StorageBucket bucket) => bucket switch
    {
        StorageBucket.Public => _settings.PublicBucketName,
        StorageBucket.Private => _settings.PrivateBucketName,
        _ => throw new ArgumentOutOfRangeException(nameof(bucket), bucket, null)
    };
}