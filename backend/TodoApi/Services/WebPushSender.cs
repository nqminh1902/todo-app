using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Options;
using TodoApi.Models;

namespace TodoApi.Services;

public enum PushDeliveryOutcome
{
    Sent,
    Expired,
    NotConfigured,
    Failed
}

public sealed record PushDeliveryResult(PushDeliveryOutcome Outcome, string? Error = null);

public sealed record PushNotificationPayload(
    string Title,
    string Body,
    Guid? TodoId,
    Guid? NotificationId,
    string Url
);

public interface IWebPushSender
{
    bool IsConfigured { get; }
    Task<PushDeliveryResult> SendAsync(
        UserPushSubscription subscription,
        PushNotificationPayload payload,
        CancellationToken ct = default);
}

public class WebPushSender(
    PushServiceClient pushClient,
    IOptions<WebPushOptions> options,
    ILogger<WebPushSender> logger) : IWebPushSender
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly WebPushOptions _options = options.Value;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<PushDeliveryResult> SendAsync(
        UserPushSubscription subscription,
        PushNotificationPayload payload,
        CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            return new PushDeliveryResult(PushDeliveryOutcome.NotConfigured, "Web Push VAPID keys are not configured.");
        }

        var webPushSub = new PushSubscription
        {
            Endpoint = subscription.Endpoint,
            Keys = new Dictionary<string, string>
            {
                ["p256dh"] = subscription.P256dh,
                ["auth"] = subscription.Auth
            }
        };

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var message = new PushMessage(json)
        {
            Urgency = PushMessageUrgency.Normal,
            TimeToLive = 3600
        };

        using var auth = new VapidAuthentication(_options.PublicKey.Trim(), _options.PrivateKey.Trim())
        {
            Subject = _options.Subject.Trim()
        };

        try
        {
            await pushClient.RequestPushMessageDeliveryAsync(webPushSub, message, auth, ct);
            return new PushDeliveryResult(PushDeliveryOutcome.Sent);
        }
        catch (PushServiceClientException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
        {
            logger.LogInformation(
                "Push subscription {SubscriptionId} expired with HTTP {StatusCode}.",
                subscription.Id,
                (int)ex.StatusCode);
            return new PushDeliveryResult(PushDeliveryOutcome.Expired, $"HTTP {(int)ex.StatusCode}");
        }
        catch (PushServiceClientException ex)
        {
            logger.LogWarning(
                ex,
                "Push service rejected delivery for subscription {SubscriptionId} with HTTP {StatusCode}.",
                subscription.Id,
                (int)ex.StatusCode);
            return new PushDeliveryResult(PushDeliveryOutcome.Failed, $"HTTP {(int)ex.StatusCode}: {ex.Message}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unexpected error sending Web Push to subscription {SubscriptionId}.", subscription.Id);
            return new PushDeliveryResult(PushDeliveryOutcome.Failed, ex.Message);
        }
    }
}
