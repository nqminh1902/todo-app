using Microsoft.Extensions.Options;

namespace TodoApi.Services;

public class ReminderBackgroundService(
    INotificationDispatcher dispatcher,
    IOptions<NotificationSchedulerOptions> options,
    ILogger<ReminderBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = options.Value;
        if (!config.BackgroundWorkerEnabled)
        {
            logger.LogInformation("ReminderBackgroundService is disabled by configuration.");
            return;
        }

        var intervalSeconds = Math.Clamp(config.PollIntervalSeconds, 5, 3600);
        logger.LogInformation(
            "ReminderBackgroundService started with poll interval {IntervalSeconds}s.",
            intervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await dispatcher.DispatchDueRemindersAsync(stoppingToken);
                if (result.NotificationsCreated > 0)
                {
                    logger.LogInformation(
                        "Dispatched {Created} reminder notifications (Push sent: {Sent}, failed: {Failed}, expired removed: {Expired}).",
                        result.NotificationsCreated,
                        result.PushSent,
                        result.PushFailed,
                        result.ExpiredSubscriptionsRemoved);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred while dispatching due reminders.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
