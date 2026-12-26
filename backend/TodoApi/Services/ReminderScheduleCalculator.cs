using System.Globalization;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services;

public sealed record NormalizedReminderSpec(
    string Type,
    int? OffsetMinutes,
    string? TimeOfDay,
    string? DaysOfWeekCsv,
    DateTimeOffset? CustomFireAtUtc,
    string TimeZone,
    bool IsEnabled
);

public interface IReminderScheduleCalculator
{
    (NormalizedReminderSpec? Spec, string? Error) ValidateAndNormalize(
        TodoReminderInput input,
        DateTimeOffset? todoDueDateUtc);

    DateTimeOffset? ComputeNextFireAtUtc(
        TodoReminder reminder,
        DateTimeOffset? todoDueDateUtc,
        DateTimeOffset fromUtc);

    int[] ParseDaysOfWeek(string? csv);

    (string Title, string Body) BuildNotificationContent(
        TodoItem todo,
        TodoReminder reminder);
}

public class ReminderScheduleCalculator : IReminderScheduleCalculator
{
    public const string DefaultTimeZone = "Asia/Ho_Chi_Minh";
    public const int MaxOffsetMinutes = 43200; // 30 days
    public const int MaxRemindersPerTodo = 10;

    public (NormalizedReminderSpec? Spec, string? Error) ValidateAndNormalize(
        TodoReminderInput input,
        DateTimeOffset? todoDueDateUtc)
    {
        var type = ReminderTypes.Normalize(input.Type);
        if (!ReminderTypes.IsValid(type))
        {
            return (null, "Kiểu nhắc nhở không hợp lệ. Chỉ chấp nhận: before_due, daily, weekly, custom_datetime.");
        }

        var timeZone = string.IsNullOrWhiteSpace(input.TimeZone)
            ? DefaultTimeZone
            : input.TimeZone.Trim();

        if (!TryResolveTimeZone(timeZone, out _))
        {
            return (null, $"Múi giờ '{timeZone}' không hợp lệ.");
        }

        switch (type)
        {
            case ReminderTypes.BeforeDue:
            {
                if (todoDueDateUtc is null)
                {
                    return (null, "Lịch nhắc 'Trước hạn' yêu cầu công việc phải có hạn hoàn thành (ngày & giờ).");
                }

                var offset = input.OffsetMinutes ?? 0;
                if (offset < 0 || offset > MaxOffsetMinutes)
                {
                    return (null, $"Thời gian nhắc trước hạn phải từ 0 đến {MaxOffsetMinutes} phút (tối đa 30 ngày).");
                }

                return (new NormalizedReminderSpec(
                    type,
                    offset,
                    null,
                    null,
                    null,
                    timeZone,
                    input.IsEnabled), null);
            }

            case ReminderTypes.Daily:
            {
                if (!TryParseTimeOfDay(input.TimeOfDay, out var normalizedTime))
                {
                    return (null, "Lịch nhắc hằng ngày yêu cầu khung giờ hợp lệ định dạng HH:mm (ví dụ 08:30 hoặc 17:00).");
                }

                return (new NormalizedReminderSpec(
                    type,
                    null,
                    normalizedTime,
                    null,
                    null,
                    timeZone,
                    input.IsEnabled), null);
            }

            case ReminderTypes.Weekly:
            {
                if (!TryParseTimeOfDay(input.TimeOfDay, out var normalizedTime))
                {
                    return (null, "Lịch nhắc theo thứ yêu cầu khung giờ hợp lệ định dạng HH:mm.");
                }

                if (input.DaysOfWeek is null || input.DaysOfWeek.Length == 0)
                {
                    return (null, "Lịch nhắc theo thứ phải chọn ít nhất 1 ngày trong tuần (0=CN .. 6=T7).");
                }

                if (input.DaysOfWeek.Any(d => d < 0 || d > 6))
                {
                    return (null, "Ngày trong tuần không hợp lệ. Giá trị hợp lệ từ 0 (Chủ nhật) đến 6 (Thứ bảy).");
                }

                var normalizedDays = input.DaysOfWeek.Distinct().OrderBy(d => d).ToArray();
                var csv = string.Join(',', normalizedDays);

                return (new NormalizedReminderSpec(
                    type,
                    null,
                    normalizedTime,
                    csv,
                    null,
                    timeZone,
                    input.IsEnabled), null);
            }

            case ReminderTypes.CustomDatetime:
            {
                if (input.CustomFireAt is null)
                {
                    return (null, "Lịch nhắc ngày giờ cụ thể yêu cầu chọn thời điểm nhắc.");
                }

                return (new NormalizedReminderSpec(
                    type,
                    null,
                    null,
                    null,
                    input.CustomFireAt.Value.ToUniversalTime(),
                    timeZone,
                    input.IsEnabled), null);
            }

            default:
                return (null, "Kiểu nhắc nhở không được hỗ trợ.");
        }
    }

    public DateTimeOffset? ComputeNextFireAtUtc(
        TodoReminder reminder,
        DateTimeOffset? todoDueDateUtc,
        DateTimeOffset fromUtc)
    {
        if (!reminder.IsEnabled)
        {
            return null;
        }

        var utcNow = fromUtc.ToUniversalTime();

        switch (reminder.Type)
        {
            case ReminderTypes.BeforeDue:
            {
                if (todoDueDateUtc is null)
                {
                    return null;
                }

                var offset = Math.Max(0, reminder.OffsetMinutes ?? 0);
                var targetUtc = todoDueDateUtc.Value.ToUniversalTime().AddMinutes(-offset);

                if (reminder.LastFiredAt is not null && reminder.LastFiredAt.Value >= targetUtc)
                {
                    return null;
                }

                // Allow a 1-minute grace window so creating a reminder for the current minute still fires once
                return targetUtc >= utcNow.AddMinutes(-1) ? targetUtc : null;
            }

            case ReminderTypes.CustomDatetime:
            {
                if (reminder.CustomFireAt is null)
                {
                    return null;
                }

                var targetUtc = reminder.CustomFireAt.Value.ToUniversalTime();
                if (reminder.LastFiredAt is not null && reminder.LastFiredAt.Value >= targetUtc)
                {
                    return null;
                }

                return targetUtc >= utcNow.AddMinutes(-1) ? targetUtc : null;
            }

            case ReminderTypes.Daily:
            {
                if (!TryParseTimeOfDay(reminder.TimeOfDay, out var hhmm)
                    || !TryResolveTimeZone(reminder.TimeZone, out var tz))
                {
                    return null;
                }

                var tod = TimeOnly.ParseExact(hhmm, "HH:mm", CultureInfo.InvariantCulture);
                var localNow = TimeZoneInfo.ConvertTime(utcNow, tz);
                var localDate = DateOnly.FromDateTime(localNow.DateTime);

                for (var dayOffset = 0; dayOffset <= 2; dayOffset++)
                {
                    var candidateUtc = ConvertLocalToUtcSafely(localDate.AddDays(dayOffset), tod, tz);
                    if (candidateUtc > utcNow)
                    {
                        return candidateUtc;
                    }
                }

                return null;
            }

            case ReminderTypes.Weekly:
            {
                var days = ParseDaysOfWeek(reminder.DaysOfWeek);
                if (days.Length == 0
                    || !TryParseTimeOfDay(reminder.TimeOfDay, out var hhmm)
                    || !TryResolveTimeZone(reminder.TimeZone, out var tz))
                {
                    return null;
                }

                var daySet = days.ToHashSet();
                var tod = TimeOnly.ParseExact(hhmm, "HH:mm", CultureInfo.InvariantCulture);
                var localNow = TimeZoneInfo.ConvertTime(utcNow, tz);
                var localDate = DateOnly.FromDateTime(localNow.DateTime);

                for (var dayOffset = 0; dayOffset <= 8; dayOffset++)
                {
                    var candidateDate = localDate.AddDays(dayOffset);
                    if (!daySet.Contains((int)candidateDate.DayOfWeek))
                    {
                        continue;
                    }

                    var candidateUtc = ConvertLocalToUtcSafely(candidateDate, tod, tz);
                    if (candidateUtc > utcNow)
                    {
                        return candidateUtc;
                    }
                }

                return null;
            }

            default:
                return null;
        }
    }

    public int[] ParseDaysOfWeek(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return [];
        }

        return csv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var v) ? v : -1)
            .Where(v => v is >= 0 and <= 6)
            .Distinct()
            .OrderBy(v => v)
            .ToArray();
    }

    public (string Title, string Body) BuildNotificationContent(TodoItem todo, TodoReminder reminder)
    {
        var title = $"Nhắc việc: {todo.Title}";
        if (title.Length > 200)
        {
            title = title[..197] + "...";
        }

        string body;
        if (reminder.Type == ReminderTypes.BeforeDue && todo.DueDate is not null)
        {
            var dueLabel = FormatLocalDateTime(todo.DueDate.Value, reminder.TimeZone);
            var offset = reminder.OffsetMinutes ?? 0;
            body = offset == 0
                ? $"Đã đến giờ hạn hoàn thành ({dueLabel})."
                : $"Đến hạn lúc {dueLabel} (còn {FormatOffsetVietnamese(offset)}).";
        }
        else if (reminder.Type == ReminderTypes.Daily)
        {
            body = $"Lịch nhắc hằng ngày lúc {reminder.TimeOfDay ?? "--:--"}.";
        }
        else if (reminder.Type == ReminderTypes.Weekly)
        {
            var dayLabels = ParseDaysOfWeek(reminder.DaysOfWeek).Select(FormatDayOfWeekVietnamese);
            body = $"Lịch nhắc {string.Join(", ", dayLabels)} lúc {reminder.TimeOfDay ?? "--:--"}.";
        }
        else
        {
            body = !string.IsNullOrWhiteSpace(todo.Description)
                ? todo.Description
                : "Đã đến lịch nhắc công việc của bạn.";
        }

        if (body.Length > 500)
        {
            body = body[..497] + "...";
        }

        return (title, body);
    }

    public static bool TryResolveTimeZone(string timeZoneId, out TimeZoneInfo tz)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out tz!))
        {
            return true;
        }

        // Cross-platform fallback for Windows/Linux IANA conversion
        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var winId)
            && TimeZoneInfo.TryFindSystemTimeZoneById(winId, out tz!))
        {
            return true;
        }

        tz = TimeZoneInfo.Utc;
        return false;
    }

    private static bool TryParseTimeOfDay(string? raw, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var trimmed = raw.Trim();
        if (!TimeOnly.TryParseExact(trimmed, ["HH:mm", "H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return false;
        }

        normalized = parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
        return true;
    }

    private static DateTimeOffset ConvertLocalToUtcSafely(DateOnly date, TimeOnly time, TimeZoneInfo tz)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);

        // Handle spring-forward DST gap by advancing until valid
        var guard = 0;
        while (tz.IsInvalidTime(local) && guard < 8)
        {
            local = local.AddMinutes(15);
            guard++;
        }

        if (tz.IsAmbiguousTime(local))
        {
            var offsets = tz.GetAmbiguousTimeOffsets(local);
            var earliestOffset = offsets.Max();
            return new DateTimeOffset(local, earliestOffset).ToUniversalTime();
        }

        var utc = TimeZoneInfo.ConvertTimeToUtc(local, tz);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    private static string FormatLocalDateTime(DateTimeOffset utc, string timeZoneId)
    {
        var tz = TryResolveTimeZone(timeZoneId, out var resolved) ? resolved : TimeZoneInfo.Utc;
        var local = TimeZoneInfo.ConvertTime(utc, tz);
        return local.ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);
    }

    private static string FormatOffsetVietnamese(int minutes)
    {
        if (minutes % 1440 == 0)
        {
            return $"{minutes / 1440} ngày";
        }

        if (minutes % 60 == 0)
        {
            return $"{minutes / 60} giờ";
        }

        return $"{minutes} phút";
    }

    private static string FormatDayOfWeekVietnamese(int day) => day switch
    {
        0 => "CN",
        1 => "T2",
        2 => "T3",
        3 => "T4",
        4 => "T5",
        5 => "T6",
        6 => "T7",
        _ => "?"
    };
}
