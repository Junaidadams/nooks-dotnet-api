namespace NooksApi.Options;

public record CorsSettings
{
    public required string[] AllowedOrigins { get; set; }
}
