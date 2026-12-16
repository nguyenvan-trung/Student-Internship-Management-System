using Microsoft.EntityFrameworkCore;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Attendance;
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
                    "InternshipPeriods", "RefreshTokens", "Users", "Companies", "TrainingPrograms",
                    "__EFMigrationsHistory" CASCADE;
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
            // Apply official EF Core PostgreSQL migrations (creates __EFMigrationsHistory in public, unaffected by neon_auth)
            await db.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        var now = clock.UtcNow;

        TrainingProgram? seProgram = await db.TrainingPrograms.FirstOrDefaultAsync(x => x.Code == "SE", cancellationToken);
        TrainingProgram? isProgram = await db.TrainingPrograms.FirstOrDefaultAsync(x => x.Code == "IS", cancellationToken);
        if (seProgram is null)
        {
            seProgram = TrainingProgram.Create("SE", "Kỹ thuật phần mềm", "Công nghệ thông tin", now);
            isProgram = TrainingProgram.Create("IS", "Hệ thống thông tin", "Công nghệ thông tin", now);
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
            var admin = CreateUser("admin@university.edu.vn", "Quản trị hệ thống (Demo)", "Admin@123", UserRole.SystemAdministrator, passwordHasher, now);
            var coord = CreateUser("coordinator@university.edu.vn", "Cán bộ điều phối (Demo)", "Coord@123", UserRole.InternshipCoordinator, passwordHasher, now);
            var sv1 = CreateUser("student1@university.edu.vn", "Nguyễn Văn An (Sinh viên 1)", "Student@123", UserRole.Student, passwordHasher, now, "SV2024001", seProgram.Id);
            var sv2 = CreateUser("student2@university.edu.vn", "Trần Thị Bình (Sinh viên 2)", "Student@123", UserRole.Student, passwordHasher, now, "SV2024002", seProgram.Id);
            var sv3 = CreateUser("student3@university.edu.vn", "Lê Quang Minh (Sinh viên 3)", "Student@123", UserRole.Student, passwordHasher, now, "SV2024003", seProgram.Id);
            var sv4 = CreateUser("student4@university.edu.vn", "Phạm Thu Hà (Sinh viên 4)", "Student@123", UserRole.Student, passwordHasher, now, "SV2024004", isProgram?.Id ?? seProgram.Id);
            var compSup = CreateUser("supervisor@fpt.com.vn", "Phạm Minh Tuấn (Mentor FPT)", "Super@123", UserRole.CompanySupervisor, passwordHasher, now, companyId: fptCompany.Id);
            var lectSup = CreateUser("lecturer@university.edu.vn", "TS. Lê Hoàng Nam (Giảng viên HD)", "Lecturer@123", UserRole.LecturerSupervisor, passwordHasher, now);

            await db.Users.AddRangeAsync(new[] { admin, coord, sv1, sv2, sv3, sv4, compSup, lectSup }, cancellationToken);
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
                quota: 3,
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
                quota: 2,
                createdAtUtc: now,
                companyId: vtdCompany?.Id);
            opp2.Publish(period, now);

            await db.InternshipPeriods.AddAsync(period, cancellationToken);
            await db.InternshipOpportunities.AddRangeAsync(new[] { opp1, opp2 }, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            // Seed rich report data using dedicated demo students (sv3, sv4) so /reports has immediate KPIs, charts & late logs
            // while keeping student1 & student2 completely clean for interactive testing & integration tests.
            var coord = await db.Users.FirstAsync(x => x.Email == "coordinator@university.edu.vn", cancellationToken);
            var sv3 = await db.Users.FirstOrDefaultAsync(x => x.Email == "student3@university.edu.vn", cancellationToken);
            var sv4 = await db.Users.FirstOrDefaultAsync(x => x.Email == "student4@university.edu.vn", cancellationToken);
            var compSup = await db.Users.FirstOrDefaultAsync(x => x.Email == "supervisor@fpt.com.vn", cancellationToken);
            var lectSup = await db.Users.FirstOrDefaultAsync(x => x.Email == "lecturer@university.edu.vn", cancellationToken);

            if (sv3 is not null && sv4 is not null && compSup is not null && lectSup is not null)
            {
                // Placement 1 (Completed at FPT Software with Evaluation, Approved FinalReport, Attendance, 1 Late Progress Entry)
                var app3 = Domain.Applications.Application.CreateDraft(period.Id, sv3.Id, opp1.Id, "Hồ sơ thực tập Backend .NET tại FPT Software.", now.AddDays(-4));
                app3.Submit(now.AddDays(-4));
                app3.Accept(coord.Id, now.AddDays(-3), "Đạt yêu cầu chuyên môn");
                opp1.ReserveSlot();

                var pl3 = Placement.CreatePendingConfirmation(app3.Id, period.Id, sv3.Id, opp1.Id, now.AddDays(-3), period.StartDateUtc, period.EndDateUtc);
                pl3.Confirm(now.AddDays(-3));
                pl3.AssignSupervisor(compSup.FullName, compSup.Email, compSup.Id, lectSup.Id, lectSup.FullName, lectSup.Email);

                var entry3OnTime = ProgressEntry.Create(pl3.Id, DateOnly.FromDateTime(now.AddDays(-2).UtcDateTime), "Dựng môi trường ASP.NET Core & thiết kế ERD", 8m, now.AddDays(-2), weekNumber: 1, dueDateUtc: now.AddDays(-1));
                entry3OnTime.AddFeedback("Hoàn thành đúng tiến độ tuần 1.", lectSup.Id, now.AddDays(-2));
                var entry3Late = ProgressEntry.Create(pl3.Id, DateOnly.FromDateTime(now.AddDays(-1).UtcDateTime), "Hoàn thiện API tích hợp XML/XSD và unit test", 7.5m, now, weekNumber: 2, dueDateUtc: now.AddDays(-1));

                var att3 = AttendanceRecord.Create(pl3.Id, sv3.Id, DateOnly.FromDateTime(now.AddDays(-2).UtcDateTime), AttendanceStatus.Present, "Đúng giờ", compSup.Id, now.AddDays(-2));

                var report3 = FinalReport.SubmitNew(
                    pl3.Id, sv3.Id,
                    "Báo cáo tổng kết thực tập Backend .NET tại FPT Software",
                    "Trình bày chi tiết quá trình xây dựng hệ thống quản lý thực tập theo Clean Architecture, tích hợp PostgreSQL Neon và kiểm thử tự động.",
                    "https://drive.google.com/file/d/1DemoInternshipReportFPT2027/view?usp=sharing",
                    period.EndDateUtc,
                    now.AddDays(-1));
                report3.Review(FinalReportStatus.Approved, "Báo cáo đầy đủ, trình bày rõ ràng.", lectSup.Id, now.AddDays(-1));

                pl3.StartEvaluation();
                var eval3 = Evaluation.Create(pl3.Id, lectSup.Id, new EvaluationScores(9.0m, 8.5m, 8.5m), "Sinh viên nắm vững kiến thức chuyên môn và phối hợp tốt.", now, UserRole.LecturerSupervisor);
                pl3.Complete(hasEvaluation: true, now);

                // Placement 2 (InProgress at Viettel Digital with CompanySupervisor evaluation pending)
                var app4 = Domain.Applications.Application.CreateDraft(period.Id, sv4.Id, opp2.Id, "Hồ sơ thực tập QA Automation tại Viettel Digital.", now.AddDays(-3));
                app4.Submit(now.AddDays(-3));
                app4.Accept(coord.Id, now.AddDays(-2), "Phù hợp vị trí kiểm thử");
                opp2.ReserveSlot();

                var pl4 = Placement.CreatePendingConfirmation(app4.Id, period.Id, sv4.Id, opp2.Id, now.AddDays(-2), period.StartDateUtc, period.EndDateUtc);
                pl4.Confirm(now.AddDays(-2));
                pl4.AssignSupervisor(compSup.FullName, compSup.Email, compSup.Id, lectSup.Id, lectSup.FullName, lectSup.Email);

                var entry4 = ProgressEntry.Create(pl4.Id, DateOnly.FromDateTime(now.AddDays(-1).UtcDateTime), "Viết bộ kịch bản kiểm thử tích hợp API bằng xUnit", 8m, now.AddDays(-1), weekNumber: 1, dueDateUtc: now.AddDays(1));
                var att4 = AttendanceRecord.Create(pl4.Id, sv4.Id, DateOnly.FromDateTime(now.AddDays(-1).UtcDateTime), AttendanceStatus.Present, "Tích cực", compSup.Id, now.AddDays(-1));

                await db.Applications.AddRangeAsync(new[] { app3, app4 }, cancellationToken);
                await db.Placements.AddRangeAsync(new[] { pl3, pl4 }, cancellationToken);
                await db.ProgressEntries.AddRangeAsync(new[] { entry3OnTime, entry3Late, entry4 }, cancellationToken);
                await db.AttendanceRecords.AddRangeAsync(new[] { att3, att4 }, cancellationToken);
                await db.FinalReports.AddAsync(report3, cancellationToken);
                await db.Evaluations.AddAsync(eval3, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }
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
