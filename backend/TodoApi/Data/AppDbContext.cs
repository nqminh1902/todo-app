using Microsoft.EntityFrameworkCore;
using TodoApi.Models;

namespace TodoApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TodoItem> Todos => Set<TodoItem>();
    public DbSet<TodoReminder> TodoReminders => Set<TodoReminder>();
    public DbSet<UserPushSubscription> PushSubscriptions => Set<UserPushSubscription>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired();
            entity.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(u => u.CreatedAt).HasColumnName("created_at").IsRequired();

            entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ix_users_email");
        });

        modelBuilder.Entity<TodoItem>(entity =>
        {
            entity.ToTable("todos");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).HasColumnName("id");
            entity.Property(t => t.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(t => t.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(t => t.Description).HasColumnName("description").HasMaxLength(2000);
            entity.Property(t => t.IsCompleted).HasColumnName("is_completed").HasDefaultValue(false).IsRequired();
            entity.Property(t => t.Priority).HasColumnName("priority").HasMaxLength(16).HasDefaultValue(TodoPriorities.Medium).IsRequired();
            entity.Property(t => t.DueDate).HasColumnName("due_date");
            entity.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(t => t.UpdatedAt).HasColumnName("updated_at").IsRequired();

            entity.HasOne(t => t.User)
                  .WithMany(u => u.Todos)
                  .HasForeignKey(t => t.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => new { t.UserId, t.IsCompleted, t.CreatedAt })
                  .IsDescending(false, false, true)
                  .HasDatabaseName("ix_todos_user_completed_created");
        });

        modelBuilder.Entity<TodoReminder>(entity =>
        {
            entity.ToTable("todo_reminders");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.TodoId).HasColumnName("todo_id").IsRequired();
            entity.Property(r => r.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(r => r.Type).HasColumnName("type").HasMaxLength(24).IsRequired();
            entity.Property(r => r.OffsetMinutes).HasColumnName("offset_minutes");
            entity.Property(r => r.TimeOfDay).HasColumnName("time_of_day").HasMaxLength(5);
            entity.Property(r => r.DaysOfWeek).HasColumnName("days_of_week").HasMaxLength(20);
            entity.Property(r => r.CustomFireAt).HasColumnName("custom_fire_at");
            entity.Property(r => r.TimeZone).HasColumnName("time_zone").HasMaxLength(64).HasDefaultValue("Asia/Ho_Chi_Minh").IsRequired();
            entity.Property(r => r.IsEnabled).HasColumnName("is_enabled").HasDefaultValue(true).IsRequired();
            entity.Property(r => r.NextFireAt).HasColumnName("next_fire_at");
            entity.Property(r => r.LastFiredAt).HasColumnName("last_fired_at");
            entity.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(r => r.UpdatedAt).HasColumnName("updated_at").IsRequired();

            entity.HasOne(r => r.Todo)
                  .WithMany(t => t.Reminders)
                  .HasForeignKey(r => r.TodoId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.User)
                  .WithMany()
                  .HasForeignKey(r => r.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.IsEnabled, r.NextFireAt })
                  .HasDatabaseName("ix_todo_reminders_due");

            entity.HasIndex(r => r.TodoId)
                  .HasDatabaseName("ix_todo_reminders_todo_id");

            entity.HasIndex(r => r.UserId)
                  .HasDatabaseName("ix_todo_reminders_user_id");
        });

        modelBuilder.Entity<UserPushSubscription>(entity =>
        {
            entity.ToTable("push_subscriptions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(s => s.Endpoint).HasColumnName("endpoint").IsRequired();
            entity.Property(s => s.P256dh).HasColumnName("p256dh").HasMaxLength(256).IsRequired();
            entity.Property(s => s.Auth).HasColumnName("auth").HasMaxLength(128).IsRequired();
            entity.Property(s => s.UserAgent).HasColumnName("user_agent").HasMaxLength(256);
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(s => s.LastUsedAt).HasColumnName("last_used_at");

            entity.HasOne(s => s.User)
                  .WithMany(u => u.PushSubscriptions)
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => s.Endpoint)
                  .IsUnique()
                  .HasDatabaseName("ix_push_subscriptions_endpoint");

            entity.HasIndex(s => s.UserId)
                  .HasDatabaseName("ix_push_subscriptions_user_id");
        });

        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.ToTable("notification_logs");
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Id).HasColumnName("id");
            entity.Property(n => n.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(n => n.TodoId).HasColumnName("todo_id");
            entity.Property(n => n.ReminderId).HasColumnName("reminder_id");
            entity.Property(n => n.ScheduledFor).HasColumnName("scheduled_for").IsRequired();
            entity.Property(n => n.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(n => n.Body).HasColumnName("body").HasMaxLength(500).IsRequired();
            entity.Property(n => n.IsRead).HasColumnName("is_read").HasDefaultValue(false).IsRequired();
            entity.Property(n => n.PushStatus).HasColumnName("push_status").HasMaxLength(24).HasDefaultValue(NotificationPushStatuses.Pending).IsRequired();
            entity.Property(n => n.PushError).HasColumnName("push_error").HasMaxLength(500);
            entity.Property(n => n.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(n => n.ReadAt).HasColumnName("read_at");

            entity.HasOne(n => n.User)
                  .WithMany(u => u.Notifications)
                  .HasForeignKey(n => n.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(n => n.Todo)
                  .WithMany()
                  .HasForeignKey(n => n.TodoId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(n => n.Reminder)
                  .WithMany()
                  .HasForeignKey(n => n.ReminderId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt })
                  .IsDescending(false, false, true)
                  .HasDatabaseName("ix_notification_logs_user_created");

            entity.HasIndex(n => n.TodoId)
                  .HasDatabaseName("ix_notification_logs_todo_id");

            entity.HasIndex(n => n.ReminderId)
                  .HasDatabaseName("ix_notification_logs_reminder_id");

            entity.HasIndex(n => new { n.ReminderId, n.ScheduledFor })
                  .IsUnique()
                  .HasFilter("\"reminder_id\" IS NOT NULL")
                  .HasDatabaseName("ux_notification_logs_reminder_slot");
        });
    }
}
