using Amazon.Runtime;
using Amazon.S3;
using NooksApi.Options;
using NooksApi.Services.Storage;

namespace NooksApi.Extensions;

public static class StorageExtensions
{
    public static IServiceCollection AddApiStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.TryGetSection<StorageSettings>();

        services.Configure<StorageSettings>(configuration.GetSection(nameof(StorageSettings)));

        services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(
            new BasicAWSCredentials(settings.AccessKeyId, settings.SecretAccessKey),
            new AmazonS3Config
            {
                ServiceURL = $"https://{settings.AccountId}.r2.cloudflarestorage.com",
                AuthenticationRegion = "auto",
                ForcePathStyle = true,
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            }));

        services.AddSingleton<IStorageService, StorageService>();

        return services;
    }
}
