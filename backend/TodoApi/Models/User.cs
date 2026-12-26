namespace TodoApi.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<TodoItem> Todos { get; set; } = [];
    public ICollection<UserPushSubscription> PushSubscriptions { get; set; } = [];
    public ICollection<NotificationLog> Notifications { get; set; } = [];
}
