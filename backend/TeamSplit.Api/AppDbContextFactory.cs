using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TeamSplit.Api;

/// <summary>
/// Lets the EF Core CLI build the context without starting the API
/// (the API needs configuration that is not available at design time).
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? "Host=localhost;Port=5432;Database=teamsplit;Username=teamsplit;Password=teamsplit";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(DatabaseConnection.FromUrl(databaseUrl))
            .Options;

        return new AppDbContext(options);
    }
}
