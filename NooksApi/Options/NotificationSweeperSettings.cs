namespace NooksApi.Options;

public record NotificationSweeperSettings
{
    public int BatchSize { get; set; } = 200;
    public int SweepIntervalMinutes { get; set; } = 5;
    public int MaxAttempts { get; set; } = 5;
}
