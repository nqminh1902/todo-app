using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services;

public interface INotificationDispatcher
{
    Task<DispatchResultResponse> DispatchDueRemindersAsync(CancellationToken ct = default);
    Task<(NotificationLog Log, int SentCount, int FailedCount, int ExpiredRemoved)> SendTestPushAsync(
        Guid userId,
        CancellationToken ct = default);
}

public class NotificationDispatcher(
    IServiceScopeFactory scopeFactory,
    IReminderScheduleCalculator scheduleCalculator,
    TimeProvider timeProvider,
    IOptions<NotificationSchedulerOptions> schedulerOptions,
    ILogger<NotificationDispatcher> logger) : INotificationDispatcher
{
    private readonly SemaphoreSlim _dispatchLock = new(1, 1);

    public async Task<DispatchResultResponse> DispatchDueRemindersAsync(CancellationToken ct = default)
    {
        if (!await _dispatchLock.WaitAsync(TimeSpan.FromSeconds(5), ct))
        {
            return new DispatchResultResponse(0, 0, 0, 0, 0, timeProvider.GetUtcNow());
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var now = timeProvider.GetUtcNow();
            var batchSize = Math.Clamp(schedulerOptions.Value.BatchSize, 1, 200);

            var dueReminders = await db.TodoReminders
                .Include(r => r.Todo)
                .Where(r => r.IsEnabled
                    && r.NextFireAt != null
                    && r.NextFireAt <= now
                    && !r.Todo.IsCompleted)
                .OrderBy(r => r.NextFireAt)
                .Take(batchSize)
                .ToListAsync(ct);

            var processed = 0;
            var created = 0;
            var pushSent = 0;
            var pushFailed = 0;
            var expiredRemoved = 0;

            foreach (var reminder in dueReminders)
            {
                ct.ThrowIfCancellationRequested();
                processed++;

                var scheduledFor = reminder.NextFireAt!.Value;

                // Idempotency guard: skip if this exact (reminder, scheduledFor) slot was already dispatched
                var alreadyDispatched = await db.NotificationLogs.AnyAsync(
                    n => n.ReminderId == reminder.Id && n.ScheduledFor == scheduledFor,
                    ct);

                if (alreadyDispatched)
                {
                    AdvanceReminder(reminder, now);
                    await db.SaveChangesAsync(ct);
                    continue;
                }

                var (title, body) = scheduleCalculator.BuildNotificationContent(reminder.Todo, reminder);
                var log = new NotificationLog
                {
                    Id = Guid.NewGuid(),
                    UserId = reminder.UserId,
                    TodoId = reminder.TodoId,
                    ReminderId = reminder.Id,
                    ScheduledFor = scheduledFor,
                    Title = title,
                    Body = body,
                    IsRead = false,
                    PushStatus = NotificationPushStatuses.Pending,
                    CreatedAt = now
                };

                db.NotificationLogs.Add(log);
                AdvanceReminder(reminder, now);

                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (DbUpdateException ex)
                {
                    // Another instance may have inserted the same (reminder_id, scheduled_for) concurrently
                    logger.LogWarning(
                        ex,
                        "Skipped duplicate notification slot for reminder {ReminderId} at {ScheduledFor}.",
                        reminder.Id,
                        scheduledFor);
                    db.Entry(log).State = EntityState.Detached;
                    continue;
                }

                created++;

                var webPushSender = scope.ServiceProvider.GetRequiredService<IWebPushSender>();
                var (sent, failed, expired) = await DeliverWebPushForLogAsync(db, webPushSender, log, now, ct);
                pushSent += sent;
                pushFailed += failed;
                expiredRemoved += expired;
            }

            return new DispatchResultResponse(
                processed,
                created,
                pushSent,
                pushFailed,
                expiredRemoved,
                now);
        }
        finally
        {
            _dispatchLock.Release();
        }
    }

    public async Task<(NotificationLog Log, int SentCount, int FailedCount, int ExpiredRemoved)> SendTestPushAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var webPushSender = scope.ServiceProvider.GetRequiredService<IWebPushSender>();
        var now = timeProvider.GetUtcNow();

        var log = new NotificationLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TodoId = null,
            ReminderId = null,
            ScheduledFor = now,
            Title = "Thông báo thử nghiệm từ TodoFlow",
            Body = "Web Push đang hoạt động bình thường trên thiết bị này!",
            IsRead = false,
            PushStatus = NotificationPushStatuses.Pending,
            CreatedAt = now
        };

        db.NotificationLogs.Add(log);
        await db.SaveChangesAsync(ct);

        var (sent, failed, expired) = await DeliverWebPushForLogAsync(db, webPushSender, log, now, ct);
        return (log, sent, failed, expired);
    }

    private void AdvanceReminder(TodoReminder reminder, DateTimeOffset now)
    {
        reminder.LastFiredAt = now;
        reminder.UpdatedAt = now;

        if (reminder.Type is ReminderTypes.BeforeDue or ReminderTypes.CustomDatetime)
        {
            reminder.NextFireAt = null;
        }
        else
        {
            reminder.NextFireAt = scheduleCalculator.ComputeNextFireAtUtc(reminder, reminder.Todo.DueDate, now);
        }
    }

    private static async Task<(int Sent, int Failed, int ExpiredRemoved)> DeliverWebPushForLogAsync(
        AppDbContext db,
        IWebPushSender webPushSender,
        NotificationLog log,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var subscriptions = await db.PushSubscriptions
            .Where(s => s.UserId == log.UserId)
            .ToListAsync(ct);

        if (subscriptions.Count == 0)
        {
            log.PushStatus = NotificationPushStatuses.NoSubscription;
            await db.SaveChangesAsync(ct);
            return (0, 0, 0);
        }

        if (!webPushSender.IsConfigured)
        {
            log.PushStatus = NotificationPushStatuses.Failed;
            log.PushError = "Web Push VAPID chưa được cấu hình trên server.";
            await db.SaveChangesAsync(ct);
            return (0, subscriptions.Count, 0);
        }

        var url = log.TodoId is not null ? $"/todos?highlight={log.TodoId}" : "/todos";
        var payload = new PushNotificationPayload(
            log.Title,
            log.Body,
            log.TodoId,
            log.Id,
            url);

        var sent = 0;
        var failed = 0;
        var expiredToRemove = new List<UserPushSubscription>();
        string? lastError = null;

        foreach (var subscription in subscriptions)
        {
            var result = await webPushSender.SendAsync(subscription, payload, ct);
            switch (result.Outcome)
            {
                case PushDeliveryOutcome.Sent:
                    sent++;
                    subscription.LastUsedAt = now;
                    break;
                case PushDeliveryOutcome.Expired:
                    expiredToRemove.Add(subscription);
                    failed++;
                    lastError = result.Error;
                    break;
                default:
                    failed++;
                    lastError = result.Error;
                    break;
            }
        }

        if (expiredToRemove.Count > 0)
        {
            db.PushSubscriptions.RemoveRange(expiredToRemove);
        }

        log.PushStatus = sent switch
        {
            > 0 when failed == 0 => NotificationPushStatuses.Sent,
            > 0 => NotificationPushStatuses.Partial,
            _ => NotificationPushStatuses.Failed
        };
        log.PushError = failed > 0 && lastError is not null
            ? (lastError.Length > 500 ? lastError[..497] + "..." : lastError)
            : null;

        await db.SaveChangesAsync(ct);
        return (sent, failed, expiredToRemove.Count);
    }
}
