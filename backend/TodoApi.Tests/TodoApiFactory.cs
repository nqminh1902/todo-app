using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TodoApi.Data;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Tests;

public sealed class MutableTimeProvider(DateTimeOffset initialUtc) : TimeProvider
{
    private DateTimeOffset _utcNow = initialUtc.ToUniversalTime();

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void SetUtcNow(DateTimeOffset value) => _utcNow = value.ToUniversalTime();

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
}

public sealed record SentPushRecord(string Endpoint, PushNotificationPayload Payload);

public sealed class FakeWebPushSender : IWebPushSender
{
    public bool IsConfigured { get; set; } = true;
    public ConcurrentBag<SentPushRecord> SentMessages { get; } = [];
    public ConcurrentDictionary<string, PushDeliveryResult> EndpointOverrides { get; } = new();

    public Task<PushDeliveryResult> SendAsync(
        UserPushSubscription subscription,
        PushNotificationPayload payload,
        CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            return Task.FromResult(new PushDeliveryResult(PushDeliveryOutcome.NotConfigured, "Not configured"));
        }

        if (EndpointOverrides.TryGetValue(subscription.Endpoint, out var customResult))
        {
            if (customResult.Outcome == PushDeliveryOutcome.Sent)
            {
                SentMessages.Add(new SentPushRecord(subscription.Endpoint, payload));
            }
            return Task.FromResult(customResult);
        }

        SentMessages.Add(new SentPushRecord(subscription.Endpoint, payload));
        return Task.FromResult(new PushDeliveryResult(PushDeliveryOutcome.Sent));
    }
}

public class TodoApiFactory : WebApplicationFactory<Program>
{
    public const string TestCronSecret = "test-cron-secret-value-12345";

    private readonly string _dbName = $"TodoTestDb_{Guid.NewGuid():N}";

    public MutableTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 26, 8, 0, 0, TimeSpan.Zero));
    public FakeWebPushSender PushSender { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "");
        builder.UseSetting("Jwt:Key", "test-jwt-signing-key-must-be-at-least-32-bytes-long!");
        builder.UseSetting("Jwt:Issuer", "TodoApiTest");
        builder.UseSetting("Jwt:Audience", "TodoAppTest");
        builder.UseSetting("Jwt:ExpiryMinutes", "60");
        builder.UseSetting("Database:AutoMigrate", "false");
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:5173");
        builder.UseSetting("WebPush:Subject", "mailto:test@example.com");
        builder.UseSetting("WebPush:PublicKey", "BTestPublicKeyForUnitTestsOnly");
        builder.UseSetting("WebPush:PrivateKey", "TestPrivateKeyForUnitTestsOnly");
        builder.UseSetting("Notifications:BackgroundWorkerEnabled", "false");
        builder.UseSetting("Notifications:CronSecret", TestCronSecret);

        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                         || d.ServiceType == typeof(DbContextOptions))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            services.RemoveAll<IWebPushSender>();
            services.AddSingleton<IWebPushSender>(PushSender);
        });
    }
}
