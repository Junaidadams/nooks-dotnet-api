namespace NooksApi.Options;

public record StorageSettings
{
    public required string AccountId { get; set; }
    public required string AccessKeyId { get; set; }
    public required string SecretAccessKey { get; set; }
    public required string PublicBucketName { get; set; }
    public required string PrivateBucketName { get; set; }
    public required string PublicBaseUrl { get; set; }
    public int UploadUrlExpiryMinutes { get; set; } = 15;
    public int DownloadUrlExpiryMinutes { get; set; } = 5;
}
