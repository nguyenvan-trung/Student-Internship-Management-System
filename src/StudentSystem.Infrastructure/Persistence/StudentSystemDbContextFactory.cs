using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StudentSystem.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core CLI commands (`dotnet ef migrations add`, `dotnet ef database update`).
/// Reads `ConnectionStrings__DefaultConnection` or falls back to a local PostgreSQL connection string.
/// </summary>
public sealed class StudentSystemDbContextFactory : IDesignTimeDbContextFactory<StudentSystemDbContext>
{
    public StudentSystemDbContext CreateDbContext(string[] args)
    {
        var rawConn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                      ?? "Host=localhost;Port=5432;Database=student_internship;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<StudentSystemDbContext>();
        optionsBuilder.UseNpgsql(DependencyInjection.NormalizePostgresConnectionString(rawConn));

        return new StudentSystemDbContext(optionsBuilder.Options);
    }
}
