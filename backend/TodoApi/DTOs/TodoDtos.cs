using System.ComponentModel.DataAnnotations;

namespace TodoApi.DTOs;

public record CreateTodoRequest(
    [Required, MinLength(1), MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    string? Priority,
    DateTimeOffset? DueDate,
    IReadOnlyList<TodoReminderInput>? Reminders = null
);

public record UpdateTodoRequest(
    [Required, MinLength(1), MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    bool IsCompleted,
    string? Priority,
    DateTimeOffset? DueDate,
    IReadOnlyList<TodoReminderInput>? Reminders = null
);

public record TodoResponse(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    string Priority,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<TodoReminderResponse> Reminders
);

public record TodoQueryParams(
    string? Status,
    string? Priority,
    string? Search
);
