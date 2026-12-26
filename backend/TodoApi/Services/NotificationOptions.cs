namespace TodoApi.Services;

public class WebPushOptions
{
    public const string SectionName = "WebPush";

    public string Subject { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(PublicKey)
        && !string.IsNullOrWhiteSpace(PrivateKey)
        && !string.IsNullOrWhiteSpace(Subject);
}

public class NotificationSchedulerOptions
{
    public const string SectionName = "Notifications";

    public bool BackgroundWorkerEnabled { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 30;
    public int BatchSize { get; set; } = 50;
    public string CronSecret { get; set; } = string.Empty;
}
