using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StudentSystem.Infrastructure.Persistence;

public sealed class StudentSystemDbContextFactory : IDesignTimeDbContextFactory<StudentSystemDbContext>
{
    public StudentSystemDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__StudentSystem");
        var options = new DbContextOptionsBuilder<StudentSystemDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new StudentSystemDbContext(options);
    }
}
