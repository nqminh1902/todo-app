namespace TodoApi.Models;

public static class NotificationPushStatuses
{
    public const string Pending = "pending";
    public const string Sent = "sent";
    public const string Partial = "partial";
    public const string NoSubscription = "no_subscription";
    public const string Failed = "failed";
}

public class NotificationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? TodoId { get; set; }
    public Guid? ReminderId { get; set; }
    public DateTimeOffset ScheduledFor { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string PushStatus { get; set; } = NotificationPushStatuses.Pending;
    public string? PushError { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }

    public User User { get; set; } = null!;
    public TodoItem? Todo { get; set; }
    public TodoReminder? Reminder { get; set; }
}
