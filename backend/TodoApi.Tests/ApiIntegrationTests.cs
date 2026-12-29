using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Services;

namespace TodoApi.Tests;

public class ApiIntegrationTests
{
    private static async Task<(HttpClient Client, AuthResponse Auth)> CreateAuthenticatedClientAsync(
        TodoApiFactory factory,
        string email,
        string fullName = "Test User",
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
    public async Task Health_ReturnsOk()
    {
        using var factory = new TodoApiFactory();
        var client = factory.CreateClient();

        var res = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Auth_Login_MigratesHashWithOutdatedWorkFactor_OnlyOnCorrectPassword()
    {
        using var factory = new TodoApiFactory();
        const string email = "legacy@example.com";
        const string password = "StrongPass123!";
        await CreateAuthenticatedClientAsync(factory, email, password: password);

        var legacyHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Users.SingleAsync()).PasswordHash = legacyHash;
            await db.SaveChangesAsync();
        }

        async Task<string> StoredHashAsync()
        {
            using var scope = factory.Services.CreateScope();
            return (await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.SingleAsync()).PasswordHash;
        }

        var client = factory.CreateClient();
        var bad = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPassword"));
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        Assert.Equal(legacyHash, await StoredHashAsync());

        var ok = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.StartsWith($"$2a${AuthService.PasswordWorkFactor}$", await StoredHashAsync());

        var again = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task Auth_RegisterLoginAndMe_FlowWorks()
    {
        using var factory = new TodoApiFactory();
        var client = factory.CreateClient();

        // /me without token -> 401
        var unauthMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthMe.StatusCode);

        // Register (mixed case email normalized)
        var regRes = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("  Minh@Example.COM ", "Quang Minh", "StrongPass123!"));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);
        var regData = await regRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(regData);
        Assert.Equal("minh@example.com", regData.User.Email);

        // Duplicate email -> 409
        var dupRes = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("minh@example.com", "Duplicate", "StrongPass123!"));
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // Wrong password -> 401
        var badLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("minh@example.com", "WrongPassword"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        // Valid login -> 200
        var loginRes = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("MINH@example.com", "StrongPass123!"));
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var loginData = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(loginData);

        // /me with token -> 200
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginData.AccessToken);
        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var me = await meRes.Content.ReadFromJsonAsync<UserResponse>();
        Assert.Equal("minh@example.com", me!.Email);
    }

    [Fact]
    public async Task Todos_FullCrudAndFilters_Work()
    {
        using var factory = new TodoApiFactory();
        var (client, _) = await CreateAuthenticatedClientAsync(factory, "crud@example.com");

        // Invalid priority -> 400
        var badCreate = await client.PostAsJsonAsync("/api/todos",
            new CreateTodoRequest("Bad item", null, "urgent", null));
        Assert.Equal(HttpStatusCode.BadRequest, badCreate.StatusCode);

        // Create two todos
        var r1 = await client.PostAsJsonAsync("/api/todos",
            new CreateTodoRequest("Học EF Core", "Tạo migration", "high", DateTimeOffset.UtcNow.AddDays(1)));
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        var t1 = await r1.Content.ReadFromJsonAsync<TodoResponse>();

        var r2 = await client.PostAsJsonAsync("/api/todos",
            new CreateTodoRequest("Deploy Render", "Docker multi-stage", "low", null));
        Assert.Equal(HttpStatusCode.Created, r2.StatusCode);
        var t2 = await r2.Content.ReadFromJsonAsync<TodoResponse>();

        // Toggle t1 completed
        var toggleRes = await client.PatchAsync($"/api/todos/{t1!.Id}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleRes.StatusCode);
        var toggled = await toggleRes.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.True(toggled!.IsCompleted);

        // Filter completed
        var completed = await client.GetFromJsonAsync<List<TodoResponse>>("/api/todos?status=completed");
        Assert.NotNull(completed);
        Assert.Single(completed);
        Assert.Equal(t1.Id, completed[0].Id);

        // Filter priority=low + search
        var filtered = await client.GetFromJsonAsync<List<TodoResponse>>("/api/todos?priority=low&search=render");
        Assert.NotNull(filtered);
        Assert.Single(filtered);
        Assert.Equal(t2!.Id, filtered[0].Id);

        // Update t2
        var updateRes = await client.PutAsJsonAsync($"/api/todos/{t2.Id}",
            new UpdateTodoRequest("Deploy Render + Neon", "Updated desc", true, "medium", null));
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = await updateRes.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.Equal("Deploy Render + Neon", updated!.Title);
        Assert.True(updated.IsCompleted);
        Assert.Equal("medium", updated.Priority);

        // Delete t2 -> 204, then GET -> 404
        var delRes = await client.DeleteAsync($"/api/todos/{t2.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
        var getDeleted = await client.GetAsync($"/api/todos/{t2.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);
    }

    [Fact]
    public async Task Todos_EnforcePerUserOwnership()
    {
        using var factory = new TodoApiFactory();
        var (clientA, _) = await CreateAuthenticatedClientAsync(factory, "user-a@example.com", "User A");
        var (clientB, _) = await CreateAuthenticatedClientAsync(factory, "user-b@example.com", "User B");

        // User A creates a private todo
        var createRes = await clientA.PostAsJsonAsync("/api/todos",
            new CreateTodoRequest("Private task A", "Secret", "high", null));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var todoA = await createRes.Content.ReadFromJsonAsync<TodoResponse>();

        // User B sees empty list and cannot read/update/toggle/delete User A's todo
        var listB = await clientB.GetFromJsonAsync<List<TodoResponse>>("/api/todos");
        Assert.Empty(listB!);

        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/todos/{todoA!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.PatchAsync($"/api/todos/{todoA.Id}/toggle", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.DeleteAsync($"/api/todos/{todoA.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.PutAsJsonAsync($"/api/todos/{todoA.Id}",
            new UpdateTodoRequest("Hacked", null, true, "low", null))).StatusCode);

        // User A's todo is untouched
        var stillThere = await clientA.GetFromJsonAsync<TodoResponse>($"/api/todos/{todoA.Id}");
        Assert.Equal("Private task A", stillThere!.Title);
        Assert.False(stillThere.IsCompleted);
    }
}
