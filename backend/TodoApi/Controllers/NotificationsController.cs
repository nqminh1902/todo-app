using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;

namespace TodoApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationsController(
    AppDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<NotificationListResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] int limit = 30,
        [FromQuery] bool unreadOnly = false,
        CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var clampedLimit = Math.Clamp(limit, 1, 100);

        var unreadCount = await db.NotificationLogs
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId.Value && !n.IsRead, ct);

        var query = db.NotificationLogs
            .AsNoTracking()
            .Where(n => n.UserId == userId.Value);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(clampedLimit)
            .Select(n => new NotificationLogResponse(
                n.Id,
                n.TodoId,
                n.ReminderId,
                n.ScheduledFor,
                n.Title,
                n.Body,
                n.IsRead,
                n.PushStatus,
                n.CreatedAt,
                n.ReadAt))
            .ToListAsync(ct);

        return Ok(new NotificationListResponse(unreadCount, items));
    }

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var item = await db.NotificationLogs
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId.Value, ct);

        if (item is null)
        {
            return NotFound();
        }

        if (!item.IsRead)
        {
            item.IsRead = true;
            item.ReadAt = timeProvider.GetUtcNow();
            await db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var unread = await db.NotificationLogs
            .Where(n => n.UserId == userId.Value && !n.IsRead)
            .ToListAsync(ct);

        if (unread.Count > 0)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var item in unread)
            {
                item.IsRead = true;
                item.ReadAt = now;
            }
            await db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
