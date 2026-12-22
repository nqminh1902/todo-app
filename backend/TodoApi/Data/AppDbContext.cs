using Microsoft.EntityFrameworkCore;
using TodoApi.Models;

namespace TodoApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TodoItem> Todos => Set<TodoItem>();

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
    }
}
