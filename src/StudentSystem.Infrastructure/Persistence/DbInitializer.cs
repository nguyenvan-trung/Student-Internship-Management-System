using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Domain.Companies;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Programs;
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
                DROP TABLE IF EXISTS "AuditLogs", "Evaluations", "FinalReports", "AttendanceRecords",
                    "ProgressEntries", "Placements", "Applications", "InternshipOpportunities",
                    "InternshipPeriods", "RefreshTokens", "Users", "Companies", "TrainingPrograms" CASCADE;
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

        TrainingProgram? seProgram = await db.TrainingPrograms.FirstOrDefaultAsync(x => x.Code == "SE", cancellationToken);
        if (seProgram is null)
        {
            seProgram = TrainingProgram.Create("SE", "Kỹ thuật phần mềm", "Công nghệ thông tin", now);
            var isProgram = TrainingProgram.Create("IS", "Hệ thống thông tin", "Công nghệ thông tin", now);
            await db.TrainingPrograms.AddRangeAsync(new[] { seProgram, isProgram }, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        Company? fptCompany = await db.Companies.FirstOrDefaultAsync(x => x.Code == "FPT", cancellationToken);
        Company? vtdCompany = await db.Companies.FirstOrDefaultAsync(x => x.Code == "VTD", cancellationToken);
        if (fptCompany is null)
        {
            fptCompany = Company.Create("FPT", "FPT Software", "Khu CNC Hòa Lạc, Hà Nội", "hr@fptsoftware.com", 5, now);
            vtdCompany = Company.Create("VTD", "Viettel Digital", "Keangnam, Hà Nội", "hr@viettel.com.vn", 3, now);
            await db.Companies.AddRangeAsync(new[] { fptCompany, vtdCompany }, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Users.AnyAsync(cancellationToken))
        {
            var users = new[]
            {
                CreateUser("admin@university.edu.vn", "Quản trị hệ thống (Demo)", "Admin@123", UserRole.SystemAdministrator, passwordHasher, now),
                CreateUser("coordinator@university.edu.vn", "Cán bộ điều phối (Demo)", "Coord@123", UserRole.InternshipCoordinator, passwordHasher, now),
                CreateUser("student1@university.edu.vn", "Nguyễn Văn An (Sinh viên 1)", "Student@123", UserRole.Student, passwordHasher, now, "SV2024001", seProgram.Id),
                CreateUser("student2@university.edu.vn", "Trần Thị Bình (Sinh viên 2)", "Student@123", UserRole.Student, passwordHasher, now, "SV2024002", seProgram.Id),
                CreateUser("supervisor@fpt.com.vn", "Phạm Minh Tuấn (Mentor FPT)", "Super@123", UserRole.CompanySupervisor, passwordHasher, now, companyId: fptCompany.Id),
                CreateUser("lecturer@university.edu.vn", "TS. Lê Hoàng Nam (Giảng viên HD)", "Lecturer@123", UserRole.LecturerSupervisor, passwordHasher, now)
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
                fptCompany.Name,
                "Hà Nội",
                "Software Engineering",
                "Tham gia xây dựng RESTful API theo Clean Architecture với ASP.NET Core và PostgreSQL.",
                "Nắm vững C#, OOP, SQL cơ bản và Git.",
                quota: 2,
                createdAtUtc: now,
                companyId: fptCompany.Id);
            opp1.Publish(period, now);

            var opp2 = InternshipOpportunity.Create(
                period.Id,
                period.Status,
                "Thực tập sinh QA / Software Testing Automation",
                vtdCompany?.Name ?? "Viettel Digital",
                "Hà Nội",
                "Quality Assurance",
                "Viết kịch bản kiểm thử tích hợp API, kiểm thử tự động và kiểm soát chất lượng hệ thống.",
                "Hiểu về REST API, Postman/Swagger và tư duy kiểm thử.",
                quota: 1,
                createdAtUtc: now,
                companyId: vtdCompany?.Id);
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
        DateTimeOffset now,
        string? studentCode = null,
        Guid? trainingProgramId = null,
        Guid? companyId = null)
    {
        var temp = User.Create(email, fullName, "temp", role, now, studentCode: studentCode, trainingProgramId: trainingProgramId, companyId: companyId);
        var hash = hasher.Hash(temp, plainPassword);
        return User.Create(email, fullName, hash, role, now, temp.Id, studentCode, trainingProgramId, companyId);
    }
}
