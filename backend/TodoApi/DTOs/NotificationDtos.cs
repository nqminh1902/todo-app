using System.ComponentModel.DataAnnotations;

namespace TodoApi.DTOs;

public record TodoReminderInput(
    [Required] string Type,
    int? OffsetMinutes,
    string? TimeOfDay,
    int[]? DaysOfWeek,
    DateTimeOffset? CustomFireAt,
    string? TimeZone,
    bool IsEnabled = true
);

public record TodoReminderResponse(
    Guid Id,
    string Type,
    int? OffsetMinutes,
    string? TimeOfDay,
    int[] DaysOfWeek,
    DateTimeOffset? CustomFireAt,
    string TimeZone,
    bool IsEnabled,
    DateTimeOffset? NextFireAt,
    DateTimeOffset? LastFiredAt
);

public record VapidPublicKeyResponse(
    bool Enabled,
    string? PublicKey
);

public record PushSubscriptionRequest(
    [Required, MaxLength(2048)] string Endpoint,
    [Required, MaxLength(256)] string P256dh,
    [Required, MaxLength(128)] string Auth
);

public record UnsubscribePushRequest(
    [Required, MaxLength(2048)] string Endpoint
);

public record PushStatusResponse(
    bool ServerEnabled,
    int SubscribedCount
);

public record NotificationLogResponse(
    Guid Id,
    Guid? TodoId,
    Guid? ReminderId,
    DateTimeOffset ScheduledFor,
    string Title,
    string Body,
    bool IsRead,
    string PushStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt
);

public record NotificationListResponse(
    int UnreadCount,
    IReadOnlyList<NotificationLogResponse> Items
);

public record DispatchResultResponse(
    int ProcessedReminders,
    int NotificationsCreated,
    int PushSent,
    int PushFailed,
    int ExpiredSubscriptionsRemoved,
    DateTimeOffset Timestamp
);
