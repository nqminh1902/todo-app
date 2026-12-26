using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TodoApi.DTOs;
using TodoApi.Services;

namespace TodoApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/internal/notifications")]
public class InternalNotificationsController(
    INotificationDispatcher dispatcher,
    IOptions<NotificationSchedulerOptions> schedulerOptions) : ControllerBase
{
    public const string CronSecretHeaderName = "X-Cron-Secret";

    [HttpPost("dispatch")]
    [ProducesResponseType<DispatchResultResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Dispatch(CancellationToken ct)
    {
        var expectedSecret = schedulerOptions.Value.CronSecret?.Trim();
        if (string.IsNullOrEmpty(expectedSecret))
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Cron dispatch not configured",
                detail: "Notifications:CronSecret chưa được cấu hình.");
        }

        if (!Request.Headers.TryGetValue(CronSecretHeaderName, out var providedValues)
            || providedValues.Count == 0)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: "Thiếu header X-Cron-Secret.");
        }

        var providedSecret = providedValues[0]?.Trim() ?? string.Empty;
        if (!FixedTimeEquals(expectedSecret, providedSecret))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: "X-Cron-Secret không hợp lệ.");
        }

        var result = await dispatcher.DispatchDueRemindersAsync(ct);
        return Ok(result);
    }

    private static bool FixedTimeEquals(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        return expectedBytes.Length == providedBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
