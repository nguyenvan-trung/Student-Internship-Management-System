using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StudentSystem.Application.Abstractions.Persistence;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Infrastructure.Persistence;
using StudentSystem.Infrastructure.Persistence.Repositories;
using StudentSystem.Infrastructure.Security;
using StudentSystem.Infrastructure.Time;

namespace StudentSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        var provider = configuration["Database:Provider"]?.Trim();
        var connectionString = configuration.GetConnectionString("DefaultConnection")?.Trim();

        var usePostgres =
            string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, "PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(connectionString) &&
             (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase) ||
              connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
              connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)));

        services.AddDbContext<StudentSystemDbContext>(options =>
        {
            if (usePostgres && !string.IsNullOrWhiteSpace(connectionString))
            {
                var normalizedNpgsql = NormalizePostgresConnectionString(connectionString);
                options.UseNpgsql(normalizedNpgsql);
            }
            else
            {
                var sqliteConn = string.IsNullOrWhiteSpace(connectionString)
                    ? "Data Source=studentsystem.dev.db"
                    : connectionString;
                options.UseSqlite(sqliteConn);
            }
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<StudentSystemDbContext>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ITrainingProgramRepository, TrainingProgramRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IInternshipPeriodRepository, InternshipPeriodRepository>();
        services.AddScoped<IOpportunityRepository, OpportunityRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IPlacementRepository, PlacementRepository>();
        services.AddScoped<IProgressEntryRepository, ProgressEntryRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<IFinalReportRepository, FinalReportRepository>();
        services.AddScoped<IEvaluationRepository, EvaluationRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }

    /// <summary>
    /// Converts a Neon / PostgreSQL URI (postgresql://user:pass@host/db?sslmode=require)
    /// into an Npgsql key=value connection string. Passes through standard Npgsql strings unchanged.
    /// </summary>
    internal static string NormalizePostgresConnectionString(string raw)
    {
        if (!raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return raw;
        }

        var uri = new Uri(raw);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = database,
            Username = username,
            Password = password,
            SslMode = SslMode.Require
        };

        // Parse optional query parameters like sslmode=require
        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            var pairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in pairs)
            {
                var kv = pair.Split('=', 2);
                if (kv.Length != 2) continue;
                var k = Uri.UnescapeDataString(kv[0]).ToLowerInvariant();
                var v = Uri.UnescapeDataString(kv[1]);

                if (k == "sslmode" && Enum.TryParse<SslMode>(v, ignoreCase: true, out var sslMode))
                {
                    builder.SslMode = sslMode;
                }
            }
        }

        return builder.ConnectionString;
    }
}
