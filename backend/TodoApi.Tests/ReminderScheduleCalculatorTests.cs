using TodoApi.DTOs;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Tests;

public class ReminderScheduleCalculatorTests
{
    private readonly ReminderScheduleCalculator _calculator = new();

    [Theory]
    [InlineData(0, "2026-12-26T10:00:00Z")]     // 17:00 VN (UTC+7) -> 10:00 UTC
    [InlineData(15, "2026-12-26T09:45:00Z")]    // 16:45 VN
    [InlineData(60, "2026-12-26T09:00:00Z")]    // 16:00 VN
    [InlineData(1440, "2026-12-25T10:00:00Z")]  // 17:00 VN previous day
    public void BeforeDue_ComputesExactUtcFireTime(int offsetMinutes, string expectedIso)
    {
        // Due at 2026-12-26 17:00 Asia/Ho_Chi_Minh (10:00 UTC)
        var dueUtc = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        var nowUtc = new DateTimeOffset(2026, 12, 25, 1, 0, 0, TimeSpan.Zero);

        var reminder = new TodoReminder
        {
            Type = ReminderTypes.BeforeDue,
            OffsetMinutes = offsetMinutes,
            TimeZone = "Asia/Ho_Chi_Minh",
            IsEnabled = true
        };

        var nextFire = _calculator.ComputeNextFireAtUtc(reminder, dueUtc, nowUtc);
        Assert.Equal(DateTimeOffset.Parse(expectedIso), nextFire);
    }

    [Fact]
    public void Daily_SchedulesSameDayBeforeTimeAndNextDayAfterTime()
    {
        var reminder = new TodoReminder
        {
            Type = ReminderTypes.Daily,
            TimeOfDay = "17:00",
            TimeZone = "Asia/Ho_Chi_Minh",
            IsEnabled = true
        };

        // 15:00 VN (08:00 UTC) -> fires today 17:00 VN (10:00 UTC)
        var beforeTime = new DateTimeOffset(2026, 12, 26, 8, 0, 0, TimeSpan.Zero);
        var next1 = _calculator.ComputeNextFireAtUtc(reminder, null, beforeTime);
        Assert.Equal(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero), next1);

        // 17:00 VN (10:00 UTC) -> rolls over to tomorrow 17:00 VN (10:00 UTC)
        var atTime = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        var next2 = _calculator.ComputeNextFireAtUtc(reminder, null, atTime);
        Assert.Equal(new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), next2);
    }

    [Fact]
    public void Weekly_SchedulesNextMatchingDayOfWeekInUserTimeZone()
    {
        // 2026-12-26 is Saturday (DayOfWeek = 6). Mon=1, Wed=3, Fri=5.
        var reminder = new TodoReminder
        {
            Type = ReminderTypes.Weekly,
            TimeOfDay = "09:00",
            DaysOfWeek = "1,3,5",
            TimeZone = "Asia/Ho_Chi_Minh",
            IsEnabled = true
        };

        // Saturday 15:00 VN -> next match is Monday 2026-12-28 09:00 VN (02:00 UTC)
        var saturdayUtc = new DateTimeOffset(2026, 12, 26, 8, 0, 0, TimeSpan.Zero);
        var nextFire = _calculator.ComputeNextFireAtUtc(reminder, null, saturdayUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 2, 0, 0, TimeSpan.Zero), nextFire);
    }

    [Fact]
    public void ValidateAndNormalize_RejectsInvalidRules()
    {
        // before_due without dueDate
        var (spec1, err1) = _calculator.ValidateAndNormalize(
            new TodoReminderInput("before_due", 15, null, null, null, "Asia/Ho_Chi_Minh"),
            todoDueDateUtc: null);
        Assert.Null(spec1);
        Assert.NotNull(err1);

        // weekly without days
        var (spec2, err2) = _calculator.ValidateAndNormalize(
            new TodoReminderInput("weekly", null, "09:00", [], null, "Asia/Ho_Chi_Minh"),
            todoDueDateUtc: null);
        Assert.Null(spec2);
        Assert.NotNull(err2);

        // invalid timeOfDay
        var (spec3, err3) = _calculator.ValidateAndNormalize(
            new TodoReminderInput("daily", null, "25:99", null, null, "Asia/Ho_Chi_Minh"),
            todoDueDateUtc: null);
        Assert.Null(spec3);
        Assert.NotNull(err3);

        // invalid timezone
        var (spec4, err4) = _calculator.ValidateAndNormalize(
            new TodoReminderInput("daily", null, "09:00", null, null, "Invalid/Zone"),
            todoDueDateUtc: null);
        Assert.Null(spec4);
        Assert.NotNull(err4);
    }
}
