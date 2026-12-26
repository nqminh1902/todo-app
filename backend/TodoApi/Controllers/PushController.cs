using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PushController(
    AppDbContext db,
    IOptions<WebPushOptions> webPushOptions,
    INotificationDispatcher dispatcher,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet("vapid-public-key")]
    [ProducesResponseType<VapidPublicKeyResponse>(StatusCodes.Status200OK)]
    public IActionResult GetVapidPublicKey()
    {
        var opts = webPushOptions.Value;
        return Ok(new VapidPublicKeyResponse(
            opts.IsConfigured,
            opts.IsConfigured ? opts.PublicKey.Trim() : null));
    }

    [HttpGet("subscriptions/status")]
    [ProducesResponseType<PushStatusResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var count = await db.PushSubscriptions
            .AsNoTracking()
            .CountAsync(s => s.UserId == userId.Value, ct);

        return Ok(new PushStatusResponse(webPushOptions.Value.IsConfigured, count));
    }

    [HttpPost("subscriptions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpsertSubscription([FromBody] PushSubscriptionRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var endpoint = request.Endpoint.Trim();
        var p256dh = request.P256dh.Trim();
        var auth = request.Auth.Trim();

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation error",
                detail: "Push endpoint URL không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(p256dh) || string.IsNullOrWhiteSpace(auth))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation error",
                detail: "Thiếu khóa mã hóa p256dh hoặc auth của Web Push.");
        }

        var now = timeProvider.GetUtcNow();
        var userAgent = Request.Headers.UserAgent.ToString();
        if (userAgent.Length > 256)
        {
            userAgent = userAgent[..256];
        }

        var existing = await db.PushSubscriptions
            .FirstOrDefaultAsync(s => s.Endpoint == endpoint, ct);

        if (existing is null)
        {
            db.PushSubscriptions.Add(new UserPushSubscription
            {
                Id = Guid.NewGuid(),
                UserId = userId.Value,
                Endpoint = endpoint,
                P256dh = p256dh,
                Auth = auth,
                UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent,
                CreatedAt = now,
                LastUsedAt = now
            });
        }
        else
        {
            existing.UserId = userId.Value;
            existing.P256dh = p256dh;
            existing.Auth = auth;
            existing.UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent;
            existing.LastUsedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("subscriptions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unsubscribe([FromBody] UnsubscribePushRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var endpoint = request.Endpoint.Trim();
        var existing = await db.PushSubscriptions
            .FirstOrDefaultAsync(s => s.Endpoint == endpoint && s.UserId == userId.Value, ct);

        if (existing is not null)
        {
            db.PushSubscriptions.Remove(existing);
            await db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    [HttpPost("test")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendTest(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var (log, sent, failed, expired) = await dispatcher.SendTestPushAsync(userId.Value, ct);
        return Ok(new
        {
            notificationId = log.Id,
            pushStatus = log.PushStatus,
            sentCount = sent,
            failedCount = failed,
            expiredRemoved = expired,
            error = log.PushError
        });
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
