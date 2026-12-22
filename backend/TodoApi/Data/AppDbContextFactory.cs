using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TodoApi.Data;

/// <summary>
/// Allows `dotnet ef migrations add` to run cleanly without requiring runtime secrets like Jwt:Key.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var rawConn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                      ?? "Host=localhost;Port=5432;Database=todoapp;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(ConnectionStringHelper.NormalizeForNpgsql(rawConn));
        return new AppDbContext(optionsBuilder.Options);
    }
}
