using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TodoApi.Controllers;
using TodoApi.DTOs;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Tests;

public class NotificationIntegrationTests
{
    private static async Task<(HttpClient Client, AuthResponse Auth)> CreateAuthenticatedClientAsync(
        TodoApiFactory factory,
        string email,
        string fullName = "Reminder User",
        string password = "Password123!")
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, fullName, password));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    [Fact]
    public async Task CronDispatch_RequiresValidSecretHeader()
    {
        using var factory = new TodoApiFactory();
        var client = factory.CreateClient();

        // Missing header -> 401
        var noHeader = await client.PostAsync("/api/internal/notifications/dispatch", null);
        Assert.Equal(HttpStatusCode.Unauthorized, noHeader.StatusCode);

        // Wrong header -> 401
        using var badReq = new HttpRequestMessage(HttpMethod.Post, "/api/internal/notifications/dispatch");
        badReq.Headers.Add(InternalNotificationsController.CronSecretHeaderName, "wrong-secret");
        var badRes = await client.SendAsync(badReq);
        Assert.Equal(HttpStatusCode.Unauthorized, badRes.StatusCode);

        // Valid header -> 200
        using var okReq = new HttpRequestMessage(HttpMethod.Post, "/api/internal/notifications/dispatch");
        okReq.Headers.Add(InternalNotificationsController.CronSecretHeaderName, TodoApiFactory.TestCronSecret);
        var okRes = await client.SendAsync(okReq);
        Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
    }

    [Fact]
    public async Task TaskWithMultipleReminders_DispatchesWebPushIdempotentlyAndRollsOverDaily()
    {
        using var factory = new TodoApiFactory();
        // Start at 2026-12-26 15:00 VN (08:00 UTC)
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 26, 8, 0, 0, TimeSpan.Zero));

        var (client, _) = await CreateAuthenticatedClientAsync(factory, "notify@example.com");

        // Register a push subscription
        var subRes = await client.PostAsJsonAsync("/api/push/subscriptions", new PushSubscriptionRequest(
            "https://fcm.googleapis.com/fcm/send/device-1",
            "p256dh-test-key",
            "auth-test-secret"));
        Assert.Equal(HttpStatusCode.NoContent, subRes.StatusCode);

        // Create a task due at 17:00 VN (10:00 UTC) with:
        // 1) before_due 15 min -> 16:45 VN (09:45 UTC)
        // 2) daily at 17:00 VN -> 17:00 VN (10:00 UTC)
        var dueUtc = new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        var createRes = await client.PostAsJsonAsync("/api/todos", new CreateTodoRequest(
            "Họp team lúc 5pm",
            "Tổng kết sprint",
            "high",
            dueUtc,
            [
                new TodoReminderInput("before_due", 15, null, null, null, "Asia/Ho_Chi_Minh"),
                new TodoReminderInput("daily", null, "17:00", null, null, "Asia/Ho_Chi_Minh")
            ]));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var todo = await createRes.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(todo);
        Assert.Equal(2, todo.Reminders.Count);

        // Advance clock to 16:45 VN (09:45 UTC) -> only before_due fires
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 26, 9, 45, 0, TimeSpan.Zero));
        var dispatch1 = await TriggerDispatchAsync(factory);
        Assert.Equal(1, dispatch1.NotificationsCreated);
        Assert.Equal(1, dispatch1.PushSent);
        Assert.Single(factory.PushSender.SentMessages);

        // Calling dispatch again immediately -> idempotent, zero duplicates
        var dispatchDup = await TriggerDispatchAsync(factory);
        Assert.Equal(0, dispatchDup.NotificationsCreated);
        Assert.Equal(0, dispatchDup.PushSent);

        // Advance clock to 17:00 VN (10:00 UTC) -> daily reminder fires and advances to next day
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
        var dispatch2 = await TriggerDispatchAsync(factory);
        Assert.Equal(1, dispatch2.NotificationsCreated);
        Assert.Equal(1, dispatch2.PushSent);
        Assert.Equal(2, factory.PushSender.SentMessages.Count);

        // Verify nextFireAt updated: before_due -> null, daily -> tomorrow 10:00 UTC
        var refreshed = await client.GetFromJsonAsync<TodoResponse>($"/api/todos/{todo.Id}");
        var beforeDueReminder = refreshed!.Reminders.Single(r => r.Type == ReminderTypes.BeforeDue);
        var dailyReminder = refreshed.Reminders.Single(r => r.Type == ReminderTypes.Daily);
        Assert.Null(beforeDueReminder.NextFireAt);
        Assert.Equal(new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero), dailyReminder.NextFireAt);

        // Verify In-App Notification Center list + mark read
        var list = await client.GetFromJsonAsync<NotificationListResponse>("/api/notifications");
        Assert.NotNull(list);
        Assert.Equal(2, list.UnreadCount);
        Assert.Equal(2, list.Items.Count);

        var markOne = await client.PatchAsync($"/api/notifications/{list.Items[0].Id}/read", null);
        Assert.Equal(HttpStatusCode.NoContent, markOne.StatusCode);

        var afterOne = await client.GetFromJsonAsync<NotificationListResponse>("/api/notifications");
        Assert.Equal(1, afterOne!.UnreadCount);

        var markAll = await client.PostAsync("/api/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.NoContent, markAll.StatusCode);

        var afterAll = await client.GetFromJsonAsync<NotificationListResponse>("/api/notifications");
        Assert.Equal(0, afterAll!.UnreadCount);
    }

    [Fact]
    public async Task CompletedTask_PausesRemindersAndExpiredSubscription_IsCleanedUp()
    {
        using var factory = new TodoApiFactory();
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 26, 8, 0, 0, TimeSpan.Zero));

        var (client, _) = await CreateAuthenticatedClientAsync(factory, "cleanup@example.com");

        const string expiredEndpoint = "https://fcm.googleapis.com/fcm/send/expired-device";
        factory.PushSender.EndpointOverrides[expiredEndpoint] =
            new PushDeliveryResult(PushDeliveryOutcome.Expired, "HTTP 410");

        await client.PostAsJsonAsync("/api/push/subscriptions", new PushSubscriptionRequest(
            expiredEndpoint,
            "p256dh-expired",
            "auth-expired"));

        // Send test push -> triggers automatic removal of expired 410 subscription
        var testRes = await client.PostAsync("/api/push/test", null);
        Assert.Equal(HttpStatusCode.OK, testRes.StatusCode);

        var status = await client.GetFromJsonAsync<PushStatusResponse>("/api/push/subscriptions/status");
        Assert.Equal(0, status!.SubscribedCount);

        // Create a task with daily reminder at 16:00 VN (09:00 UTC) and mark it completed before due time
        var createRes = await client.PostAsJsonAsync("/api/todos", new CreateTodoRequest(
            "Task hoàn thành sớm",
            null,
            "medium",
            null,
            [new TodoReminderInput("daily", null, "16:00", null, null, "Asia/Ho_Chi_Minh")]));
        var todo = await createRes.Content.ReadFromJsonAsync<TodoResponse>();

        // Toggle completed -> reminder paused
        var toggleRes = await client.PatchAsync($"/api/todos/{todo!.Id}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleRes.StatusCode);

        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 26, 9, 5, 0, TimeSpan.Zero));
        var dispatchWhileCompleted = await TriggerDispatchAsync(factory);
        Assert.Equal(0, dispatchWhileCompleted.NotificationsCreated);

        // Toggle back to active -> daily reminder resumes for tomorrow 16:00 VN (09:00 UTC)
        var uncompleteRes = await client.PatchAsync($"/api/todos/{todo.Id}/toggle", null);
        var resumedTodo = await uncompleteRes.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.Equal(
            new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero),
            resumedTodo!.Reminders.Single().NextFireAt);

        // Update reminders to weekly Mon/Wed/Fri at 09:00 VN
        var updateRes = await client.PutAsJsonAsync($"/api/todos/{todo.Id}", new UpdateTodoRequest(
            "Task cập nhật lịch tuần",
            null,
            false,
            "high",
            null,
            [new TodoReminderInput("weekly", null, "09:00", [1, 3, 5], null, "Asia/Ho_Chi_Minh")]));
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updatedTodo = await updateRes.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.Single(updatedTodo!.Reminders);
        Assert.Equal(ReminderTypes.Weekly, updatedTodo.Reminders[0].Type);
        Assert.Equal([1, 3, 5], updatedTodo.Reminders[0].DaysOfWeek);
    }

    private static async Task<DispatchResultResponse> TriggerDispatchAsync(TodoApiFactory factory)
    {
        var client = factory.CreateClient();
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/internal/notifications/dispatch");
        req.Headers.Add(InternalNotificationsController.CronSecretHeaderName, TodoApiFactory.TestCronSecret);
        var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<DispatchResultResponse>();
        Assert.NotNull(body);
        return body;
    }
}
