using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Users;

namespace StudentSystem.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task ResetSchemaAsync(
        StudentSystemDbContext db,
        CancellationToken cancellationToken = default)
    {
        if (db.Database.IsNpgsql())
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                DROP TABLE IF EXISTS "AuditLogs", "Evaluations", "ProgressEntries", "Placements",
                    "Applications", "InternshipOpportunities", "InternshipPeriods", "RefreshTokens", "Users" CASCADE;
                """,
                cancellationToken);
        }
        else
        {
            await db.Database.EnsureDeletedAsync(cancellationToken);
        }
    }

    public static async Task InitializeAndSeedAsync(
        StudentSystemDbContext db,
        IPasswordHasher passwordHasher,
        IClock clock,
        CancellationToken cancellationToken = default)
    {
        if (db.Database.IsNpgsql())
        {
            // Neon PostgreSQL includes a built-in `neon_auth` schema with tables,
            // which causes EnsureCreatedAsync() to skip creating tables in `public`.
            // Check specifically whether `public."Users"` exists, and create tables if not.
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                await conn.OpenAsync(cancellationToken);

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT to_regclass('public.\"Users\"') IS NOT NULL;";
            var exists = Convert.ToBoolean(await cmd.ExecuteScalarAsync(cancellationToken));

            if (!exists)
            {
                var creator = db.GetService<IRelationalDatabaseCreator>();
                await creator.CreateTablesAsync(cancellationToken);
            }
        }
        else
        {
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        var now = clock.UtcNow;

        if (!await db.Users.AnyAsync(cancellationToken))
        {
            var users = new[]
            {
                CreateUser("admin@university.edu.vn", "Quản trị hệ thống (Demo)", "Admin@123", UserRole.SystemAdministrator, passwordHasher, now),
                CreateUser("coordinator@university.edu.vn", "Cán bộ điều phối (Demo)", "Coord@123", UserRole.InternshipCoordinator, passwordHasher, now),
                CreateUser("student1@university.edu.vn", "Nguyễn Văn An (Sinh viên 1)", "Student@123", UserRole.Student, passwordHasher, now),
                CreateUser("student2@university.edu.vn", "Trần Thị Bình (Sinh viên 2)", "Student@123", UserRole.Student, passwordHasher, now)
            };

            await db.Users.AddRangeAsync(users, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.InternshipPeriods.AnyAsync(cancellationToken))
        {
            var period = InternshipPeriod.Create(
                "Học kỳ Thực tập Xuân 2027 (Demo)",
                new PeriodDateRange(
                    now.AddDays(-5),
                    now.AddDays(90),
                    now.AddDays(30)),
                maxApplicationsPerStudent: 3,
                createdAtUtc: now);

            period.Open();

            var opp1 = InternshipOpportunity.Create(
                period.Id,
                period.Status,
                "Thực tập sinh Backend .NET / ASP.NET Core",
                "FPT Software",
                "Hà Nội",
                "Software Engineering",
                "Tham gia xây dựng RESTful API theo Clean Architecture với ASP.NET Core và PostgreSQL.",
                "Nắm vững C#, OOP, SQL cơ bản và Git.",
                quota: 2,
                createdAtUtc: now);
            opp1.Publish(period, now);

            var opp2 = InternshipOpportunity.Create(
                period.Id,
                period.Status,
                "Thực tập sinh QA / Software Testing Automation",
                "Viettel Digital",
                "Hà Nội",
                "Quality Assurance",
                "Viết kịch bản kiểm thử tích hợp API, kiểm thử tự động và kiểm soát chất lượng hệ thống.",
                "Hiểu về REST API, Postman/Swagger và tư duy kiểm thử.",
                quota: 1,
                createdAtUtc: now);
            opp2.Publish(period, now);

            await db.InternshipPeriods.AddAsync(period, cancellationToken);
            await db.InternshipOpportunities.AddRangeAsync(new[] { opp1, opp2 }, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static User CreateUser(
        string email,
        string fullName,
        string plainPassword,
        UserRole role,
        IPasswordHasher hasher,
        DateTimeOffset now)
    {
        var temp = User.Create(email, fullName, "temp", role, now);
        var hash = hasher.Hash(temp, plainPassword);
        return User.Create(email, fullName, hash, role, now, temp.Id);
    }
}
