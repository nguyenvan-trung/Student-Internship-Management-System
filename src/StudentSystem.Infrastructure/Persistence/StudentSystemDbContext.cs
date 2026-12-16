using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Domain.Attendance;
using StudentSystem.Domain.Audit;
using StudentSystem.Domain.Common.Exceptions;
using StudentSystem.Domain.Companies;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Programs;
using StudentSystem.Domain.Progress;
using StudentSystem.Domain.Users;

namespace StudentSystem.Infrastructure.Persistence;

public sealed class StudentSystemDbContext : DbContext, IUnitOfWork
{
    public StudentSystemDbContext(DbContextOptions<StudentSystemDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<TrainingProgram> TrainingPrograms => Set<TrainingProgram>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<InternshipPeriod> InternshipPeriods => Set<InternshipPeriod>();
    public DbSet<InternshipOpportunity> InternshipOpportunities => Set<InternshipOpportunity>();
    public DbSet<Domain.Applications.Application> Applications => Set<Domain.Applications.Application>();
    public DbSet<Placement> Placements => Set<Placement>();
    public DbSet<ProgressEntry> ProgressEntries => Set<ProgressEntry>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<FinalReport> FinalReports => Set<FinalReport>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StudentSystemDbContext).Assembly);

        // Ensure SQLite supports ORDER BY and comparisons on DateTimeOffset seamlessly
        if (Database.IsSqlite())
        {
            var dtoConverter = new ValueConverter<DateTimeOffset, string>(
                v => v.ToUniversalTime().ToString("O"),
                v => DateTimeOffset.Parse(v));

            var nullableDtoConverter = new ValueConverter<DateTimeOffset?, string?>(
                v => v.HasValue ? v.Value.ToUniversalTime().ToString("O") : null,
                v => string.IsNullOrEmpty(v) ? null : DateTimeOffset.Parse(v));

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset))
                        property.SetValueConverter(dtoConverter);
                    else if (property.ClrType == typeof(DateTimeOffset?))
                        property.SetValueConverter(nullableDtoConverter);
                }
            }
        }

        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "Xung đột dữ liệu đồng thời (ví dụ chỉ tiêu vị trí hoặc sức chứa doanh nghiệp vừa thay đổi). Vui lòng tải lại và thử lại.",
                "concurrency_conflict");
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        var strategy = Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var result = await action(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }
}
