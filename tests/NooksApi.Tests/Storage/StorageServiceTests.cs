using Amazon.Runtime;
using Amazon.S3;
using NooksApi.Data.Enums;
using NooksApi.Options;
using NooksApi.Services.Storage;
using Xunit;

namespace NooksApi.Tests.Storage;

public class StorageServiceTests
{
    private static StorageService CreateService(string publicBaseUrl = "https://img.test/")
    {
        var settings = new StorageSettings
        {
            AccountId = "test-account",
            AccessKeyId = "test-access-key",
            SecretAccessKey = "test-secret-key",
            PublicBucketName = "media-public",
            PrivateBucketName = "documents-private",
            PublicBaseUrl = publicBaseUrl
        };

        var s3 = new AmazonS3Client(
            new BasicAWSCredentials(settings.AccessKeyId, settings.SecretAccessKey),
            new AmazonS3Config
            {
                ServiceURL = $"https://{settings.AccountId}.r2.cloudflarestorage.com",
                AuthenticationRegion = "auto",
                ForcePathStyle = true
            });

        return new StorageService(
            s3,
            Microsoft.Extensions.Options.Options.Create(settings),
            TimeProvider.System);
    }

    [Theory]
    [InlineData("https://img.test")]
    [InlineData("https://img.test/")]
    public void PublicUrlJoinsBaseUrlAndKeyWithASingleSlash(string baseUrl)
    {
        var service = CreateService(baseUrl);

        Assert.Equal("https://img.test/", service.PublicBaseUrl);
        Assert.Equal("https://img.test/listings/abc/photo.webp", service.GetPublicUrl("listings/abc/photo.webp"));
    }

    [Theory]
    [InlineData(StorageBucket.Public, "media-public")]
    [InlineData(StorageBucket.Private, "documents-private")]
    public async Task UploadUrlTargetsTheRequestedBucketAndSignsTheContentType(StorageBucket bucket, string bucketName)
    {
        var service = CreateService();

        var url = new Uri(await service.CreateUploadUrlAsync(bucket, "listings/abc/photo.webp", "image/webp"));

        Assert.Equal("test-account.r2.cloudflarestorage.com", url.Host);
        Assert.Equal($"/{bucketName}/listings/abc/photo.webp", url.AbsolutePath);
        Assert.Contains("X-Amz-Signature=", url.Query);
        Assert.Contains("content-type", url.Query.ToLowerInvariant());
        Assert.Contains("X-Amz-Expires=900", url.Query);
    }

    [Fact]
    public async Task PrivateDownloadUrlUsesThePrivateBucketAndAShortExpiry()
    {
        var service = CreateService();

        var url = new Uri(await service.CreatePrivateDownloadUrlAsync("claims/abc/proof.jpg"));

        Assert.Equal("/documents-private/claims/abc/proof.jpg", url.AbsolutePath);
        Assert.Contains("X-Amz-Expires=300", url.Query);
    }
}
