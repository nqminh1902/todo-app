namespace TodoApi.Models;

public static class ReminderTypes
{
    public const string BeforeDue = "before_due";
    public const string Daily = "daily";
    public const string Weekly = "weekly";
    public const string CustomDatetime = "custom_datetime";

    public static readonly string[] All = [BeforeDue, Daily, Weekly, CustomDatetime];

    public static bool IsValid(string? type) =>
        type is not null && All.Contains(type.Trim().ToLowerInvariant());

    public static string Normalize(string? type) =>
        string.IsNullOrWhiteSpace(type) ? string.Empty : type.Trim().ToLowerInvariant();
}

public class TodoReminder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TodoId { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = ReminderTypes.BeforeDue;
    public int? OffsetMinutes { get; set; }
    public string? TimeOfDay { get; set; }
    public string? DaysOfWeek { get; set; }
    public DateTimeOffset? CustomFireAt { get; set; }
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset? NextFireAt { get; set; }
    public DateTimeOffset? LastFiredAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public TodoItem Todo { get; set; } = null!;
    public User User { get; set; } = null!;
}
