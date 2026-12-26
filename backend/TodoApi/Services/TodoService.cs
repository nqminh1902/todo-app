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

public class TodoService(
    AppDbContext db,
    IReminderScheduleCalculator scheduleCalculator,
    TimeProvider timeProvider) : ITodoService
{
    public async Task<IReadOnlyList<TodoResponse>> ListAsync(Guid userId, TodoQueryParams query, CancellationToken ct = default)
    {
        var q = db.Todos
            .AsNoTracking()
            .Include(t => t.Reminders)
            .Where(t => t.UserId == userId);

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

        var entities = await q
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return entities.Select(ToResponse).ToList();
    }

    public async Task<TodoResponse?> GetByIdAsync(Guid userId, Guid todoId, CancellationToken ct = default)
    {
        var item = await db.Todos
            .AsNoTracking()
            .Include(t => t.Reminders)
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

        var dueDateUtc = request.DueDate?.ToUniversalTime();
        var (normalizedReminders, reminderError) = ValidateReminders(request.Reminders, dueDateUtc);
        if (reminderError is not null)
        {
            return (null, reminderError);
        }

        var now = timeProvider.GetUtcNow();
        var item = new TodoItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsCompleted = false,
            Priority = priority,
            DueDate = dueDateUtc,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var spec in normalizedReminders)
        {
            var reminder = BuildReminderEntity(item.Id, userId, spec, dueDateUtc, now);
            item.Reminders.Add(reminder);
        }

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
            .Include(t => t.Reminders)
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

        var dueDateUtc = request.DueDate?.ToUniversalTime();
        var dueDateChanged = item.DueDate != dueDateUtc;
        var wasCompleted = item.IsCompleted;
        var now = timeProvider.GetUtcNow();

        if (request.Reminders is not null)
        {
            var (normalizedReminders, reminderError) = ValidateReminders(request.Reminders, dueDateUtc);
            if (reminderError is not null)
            {
                return (null, reminderError, false);
            }

            if (item.Reminders.Count > 0)
            {
                db.TodoReminders.RemoveRange(item.Reminders);
                item.Reminders.Clear();
            }

            foreach (var spec in normalizedReminders)
            {
                var reminder = BuildReminderEntity(item.Id, userId, spec, dueDateUtc, now);
                if (request.IsCompleted)
                {
                    reminder.NextFireAt = null;
                }
                db.TodoReminders.Add(reminder);
                item.Reminders.Add(reminder);
            }
        }
        else if (dueDateChanged || (wasCompleted && !request.IsCompleted))
        {
            foreach (var reminder in item.Reminders)
            {
                if (dueDateChanged && reminder.Type == ReminderTypes.BeforeDue)
                {
                    reminder.LastFiredAt = null;
                }

                reminder.NextFireAt = request.IsCompleted
                    ? null
                    : scheduleCalculator.ComputeNextFireAtUtc(reminder, dueDateUtc, now);
                reminder.UpdatedAt = now;
            }
        }

        item.Title = title;
        item.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        item.IsCompleted = request.IsCompleted;
        item.Priority = priority;
        item.DueDate = dueDateUtc;
        item.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        return (ToResponse(item), null, false);
    }

    public async Task<TodoResponse?> ToggleAsync(Guid userId, Guid todoId, CancellationToken ct = default)
    {
        var item = await db.Todos
            .Include(t => t.Reminders)
            .FirstOrDefaultAsync(t => t.Id == todoId && t.UserId == userId, ct);

        if (item is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        item.IsCompleted = !item.IsCompleted;
        item.UpdatedAt = now;

        foreach (var reminder in item.Reminders)
        {
            reminder.NextFireAt = item.IsCompleted
                ? null
                : scheduleCalculator.ComputeNextFireAtUtc(reminder, item.DueDate, now);
            reminder.UpdatedAt = now;
        }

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

    private (List<NormalizedReminderSpec> Specs, string? Error) ValidateReminders(
        IReadOnlyList<TodoReminderInput>? inputs,
        DateTimeOffset? dueDateUtc)
    {
        var specs = new List<NormalizedReminderSpec>();
        if (inputs is null || inputs.Count == 0)
        {
            return (specs, null);
        }

        if (inputs.Count > ReminderScheduleCalculator.MaxRemindersPerTodo)
        {
            return ([], $"Mỗi công việc chỉ hỗ trợ tối đa {ReminderScheduleCalculator.MaxRemindersPerTodo} lịch nhắc.");
        }

        foreach (var input in inputs)
        {
            var (spec, error) = scheduleCalculator.ValidateAndNormalize(input, dueDateUtc);
            if (error is not null || spec is null)
            {
                return ([], error ?? "Cấu hình lịch nhắc không hợp lệ.");
            }

            specs.Add(spec);
        }

        return (specs, null);
    }

    private TodoReminder BuildReminderEntity(
        Guid todoId,
        Guid userId,
        NormalizedReminderSpec spec,
        DateTimeOffset? dueDateUtc,
        DateTimeOffset now)
    {
        var reminder = new TodoReminder
        {
            Id = Guid.NewGuid(),
            TodoId = todoId,
            UserId = userId,
            Type = spec.Type,
            OffsetMinutes = spec.OffsetMinutes,
            TimeOfDay = spec.TimeOfDay,
            DaysOfWeek = spec.DaysOfWeekCsv,
            CustomFireAt = spec.CustomFireAtUtc,
            TimeZone = spec.TimeZone,
            IsEnabled = spec.IsEnabled,
            CreatedAt = now,
            UpdatedAt = now
        };

        reminder.NextFireAt = scheduleCalculator.ComputeNextFireAtUtc(reminder, dueDateUtc, now);
        return reminder;
    }

    private TodoResponse ToResponse(TodoItem item) =>
        new(
            item.Id,
            item.Title,
            item.Description,
            item.IsCompleted,
            item.Priority,
            item.DueDate,
            item.CreatedAt,
            item.UpdatedAt,
            item.Reminders
                .OrderBy(r => r.CreatedAt)
                .Select(r => new TodoReminderResponse(
                    r.Id,
                    r.Type,
                    r.OffsetMinutes,
                    r.TimeOfDay,
                    scheduleCalculator.ParseDaysOfWeek(r.DaysOfWeek),
                    r.CustomFireAt,
                    r.TimeZone,
                    r.IsEnabled,
                    r.NextFireAt,
                    r.LastFiredAt))
                .ToList()
        );
}
