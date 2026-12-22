using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services;

public interface ITodoService
{
    Task<IReadOnlyList<TodoResponse>> ListAsync(Guid userId, TodoQueryParams query, CancellationToken ct = default);
    Task<TodoResponse?> GetByIdAsync(Guid userId, Guid todoId, CancellationToken ct = default);
    Task<(TodoResponse? Data, string? Error)> CreateAsync(Guid userId, CreateTodoRequest request, CancellationToken ct = default);
    Task<(TodoResponse? Data, string? Error, bool NotFound)> UpdateAsync(Guid userId, Guid todoId, UpdateTodoRequest request, CancellationToken ct = default);
    Task<TodoResponse?> ToggleAsync(Guid userId, Guid todoId, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid userId, Guid todoId, CancellationToken ct = default);
}

public class TodoService(AppDbContext db) : ITodoService
{
    public async Task<IReadOnlyList<TodoResponse>> ListAsync(Guid userId, TodoQueryParams query, CancellationToken ct = default)
    {
        var q = db.Todos.AsNoTracking().Where(t => t.UserId == userId);

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim().ToLowerInvariant();
            q = status switch
            {
                "active" => q.Where(t => !t.IsCompleted),
                "completed" => q.Where(t => t.IsCompleted),
                _ => q
            };
        }

        if (!string.IsNullOrWhiteSpace(query.Priority))
        {
            var priority = query.Priority.Trim().ToLowerInvariant();
            if (TodoPriorities.IsValid(priority))
            {
                q = q.Where(t => t.Priority == priority);
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var keyword = query.Search.Trim().ToLowerInvariant();
            q = q.Where(t => t.Title.ToLower().Contains(keyword)
                || (t.Description != null && t.Description.ToLower().Contains(keyword)));
        }

        var items = await q
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.CreatedAt)
            .Select(t => ToResponse(t))
            .ToListAsync(ct);

        return items;
    }

    public async Task<TodoResponse?> GetByIdAsync(Guid userId, Guid todoId, CancellationToken ct = default)
    {
        var item = await db.Todos.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == todoId && t.UserId == userId, ct);

        return item is null ? null : ToResponse(item);
    }

    public async Task<(TodoResponse? Data, string? Error)> CreateAsync(Guid userId, CreateTodoRequest request, CancellationToken ct = default)
    {
        var priority = TodoPriorities.Normalize(request.Priority);
        if (!TodoPriorities.IsValid(priority))
        {
            return (null, "Mức ưu tiên không hợp lệ. Chỉ chấp nhận: low, medium, high.");
        }

        var title = request.Title.Trim();
        if (title.Length == 0)
        {
            return (null, "Tiêu đề công việc không được để trống.");
        }

        var now = DateTimeOffset.UtcNow;
        var item = new TodoItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsCompleted = false,
            Priority = priority,
            DueDate = request.DueDate?.ToUniversalTime(),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Todos.Add(item);
        await db.SaveChangesAsync(ct);

        return (ToResponse(item), null);
    }

    public async Task<(TodoResponse? Data, string? Error, bool NotFound)> UpdateAsync(
        Guid userId,
        Guid todoId,
        UpdateTodoRequest request,
        CancellationToken ct = default)
    {
        var item = await db.Todos
            .FirstOrDefaultAsync(t => t.Id == todoId && t.UserId == userId, ct);

        if (item is null)
        {
            return (null, null, true);
        }

        var priority = TodoPriorities.Normalize(request.Priority);
        if (!TodoPriorities.IsValid(priority))
        {
            return (null, "Mức ưu tiên không hợp lệ. Chỉ chấp nhận: low, medium, high.", false);
        }

        var title = request.Title.Trim();
        if (title.Length == 0)
        {
            return (null, "Tiêu đề công việc không được để trống.", false);
        }

        item.Title = title;
        item.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        item.IsCompleted = request.IsCompleted;
        item.Priority = priority;
        item.DueDate = request.DueDate?.ToUniversalTime();
        item.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return (ToResponse(item), null, false);
    }

    public async Task<TodoResponse?> ToggleAsync(Guid userId, Guid todoId, CancellationToken ct = default)
    {
        var item = await db.Todos
            .FirstOrDefaultAsync(t => t.Id == todoId && t.UserId == userId, ct);

        if (item is null)
        {
            return null;
        }

        item.IsCompleted = !item.IsCompleted;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ToResponse(item);
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid todoId, CancellationToken ct = default)
    {
        var item = await db.Todos
            .FirstOrDefaultAsync(t => t.Id == todoId && t.UserId == userId, ct);

        if (item is null)
        {
            return false;
        }

        db.Todos.Remove(item);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static TodoResponse ToResponse(TodoItem item) =>
        new(
            item.Id,
            item.Title,
            item.Description,
            item.IsCompleted,
            item.Priority,
            item.DueDate,
            item.CreatedAt,
            item.UpdatedAt
        );
}
