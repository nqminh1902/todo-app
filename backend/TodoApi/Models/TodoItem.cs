namespace TodoApi.Models;

public static class TodoPriorities
{
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";

    public static readonly string[] All = [Low, Medium, High];

    public static bool IsValid(string? priority) =>
        priority is not null && All.Contains(priority.Trim().ToLowerInvariant());

    public static string Normalize(string? priority) =>
        string.IsNullOrWhiteSpace(priority) ? Medium : priority.Trim().ToLowerInvariant();
}

public class TodoItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsCompleted { get; set; }
    public string Priority { get; set; } = TodoPriorities.Medium;
    public DateTimeOffset? DueDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public ICollection<TodoReminder> Reminders { get; set; } = [];
}
