using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSystem.Domain.Attendance;
using StudentSystem.Domain.Audit;
using StudentSystem.Domain.Companies;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.FinalReports;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Programs;
using StudentSystem.Domain.Progress;
using StudentSystem.Domain.Users;

namespace StudentSystem.Infrastructure.Persistence.Configurations;

public sealed class TrainingProgramConfiguration : IEntityTypeConfiguration<TrainingProgram>
{
    public void Configure(EntityTypeBuilder<TrainingProgram> builder)
    {
        builder.ToTable("TrainingPrograms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Faculty).HasMaxLength(200);
    }
}

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies", t =>
        {
            t.HasCheckConstraint("CK_Company_Capacity_Positive", "\"Capacity\" > 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.ContactEmail).HasMaxLength(255);
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(255).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(x => x.StudentCode).HasMaxLength(32);

        builder.HasIndex(x => x.StudentCode)
            .IsUnique()
            .HasFilter("\"StudentCode\" IS NOT NULL");

        builder.HasOne<TrainingProgram>().WithMany()
            .HasForeignKey(x => x.TrainingProgramId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(256).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(256);

        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InternshipPeriodConfiguration : IEntityTypeConfiguration<InternshipPeriod>
{
    public void Configure(EntityTypeBuilder<InternshipPeriod> builder)
    {
        builder.ToTable("InternshipPeriods", t =>
        {
            t.HasCheckConstraint(
                "CK_InternshipPeriods_Dates",
                """ "StartDateUtc" < "EndDateUtc" AND "ApplicationDeadlineUtc" <= "EndDateUtc" AND "MaxApplicationsPerStudent" >= 1 """);
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
    }
}

public sealed class InternshipOpportunityConfiguration : IEntityTypeConfiguration<InternshipOpportunity>
{
    public void Configure(EntityTypeBuilder<InternshipOpportunity> builder)
    {
        builder.ToTable("InternshipOpportunities", t =>
        {
            t.HasCheckConstraint("CK_Opportunity_Quota_Positive", "\"Quota\" > 0");
            t.HasCheckConstraint("CK_Opportunity_AcceptedCount_Range", "\"AcceptedCount\" >= 0 AND \"AcceptedCount\" <= \"Quota\"");
        });

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.PeriodId);
        builder.HasIndex(x => x.CompanyId);
        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Organization).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200);
        builder.Property(x => x.Field).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.Requirements).HasMaxLength(4000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasOne<InternshipPeriod>().WithMany()
            .HasForeignKey(x => x.PeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ApplicationConfiguration : IEntityTypeConfiguration<Domain.Applications.Application>
{
    public void Configure(EntityTypeBuilder<Domain.Applications.Application> builder)
    {
        builder.ToTable("Applications", t =>
        {
            t.HasCheckConstraint(
                "CK_Applications_Submitted",
                """ "Status" <> 'Draft' OR "SubmittedAtUtc" IS NULL """);
            t.HasCheckConstraint(
                "CK_Applications_Review",
                """
                (("ReviewedById" IS NULL AND "ReviewedAtUtc" IS NULL) OR ("ReviewedById" IS NOT NULL AND "ReviewedAtUtc" IS NOT NULL))
                AND ("Status" NOT IN ('Accepted', 'Rejected') OR "ReviewedById" IS NOT NULL)
                """);
        });

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.StudentId, x.PeriodId });
        builder.HasIndex(x => x.OpportunityId);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.CoverLetter).HasMaxLength(4000);
        builder.Property(x => x.ReviewReason).HasMaxLength(1000);
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasOne<InternshipPeriod>().WithMany()
            .HasForeignKey(x => x.PeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InternshipOpportunity>().WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.StudentId, x.OpportunityId })
            .HasDatabaseName("UX_Applications_ActiveStudentOpportunity")
            .IsUnique()
            .HasFilter("\"Status\" IN ('Draft', 'Submitted', 'UnderReview', 'Accepted')");
    }
}

public sealed class PlacementConfiguration : IEntityTypeConfiguration<Placement>
{
    public void Configure(EntityTypeBuilder<Placement> builder)
    {
        builder.ToTable("Placements");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.ApplicationId).IsUnique();
        builder.HasIndex(x => x.SupervisorId);
        builder.HasIndex(x => x.LecturerSupervisorId);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.SupervisorName).HasMaxLength(200);
        builder.Property(x => x.SupervisorContact).HasMaxLength(250);
        builder.Property(x => x.LecturerSupervisorName).HasMaxLength(200);
        builder.Property(x => x.LecturerSupervisorContact).HasMaxLength(250);
        builder.Property(x => x.CancelReason).HasMaxLength(1000);

        builder.HasOne<Domain.Applications.Application>().WithOne()
            .HasForeignKey<Placement>(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InternshipPeriod>().WithMany()
            .HasForeignKey(x => x.PeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InternshipOpportunity>().WithMany()
            .HasForeignKey(x => x.OpportunityId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.SupervisorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.LecturerSupervisorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.StudentId, x.PeriodId })
            .HasDatabaseName("UX_Placements_ActiveStudentPeriod")
            .IsUnique()
            .HasFilter("\"Status\" IN ('InProgress', 'AwaitingEvaluation', 'Completed')");
    }
}

public sealed class ProgressEntryConfiguration : IEntityTypeConfiguration<ProgressEntry>
{
    public void Configure(EntityTypeBuilder<ProgressEntry> builder)
    {
        builder.ToTable("ProgressEntries", t =>
        {
            t.HasCheckConstraint(
                "CK_ProgressEntries_Hours",
                """ CAST("HoursSpent" AS REAL) > 0 AND CAST("HoursSpent" AS REAL) <= 24 """);
        });

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.PlacementId, x.EntryDate });
        builder.HasIndex(x => x.IsLate);
        builder.Property(x => x.WorkSummary).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.HoursSpent).HasPrecision(5, 2);
        builder.Property(x => x.Feedback).HasMaxLength(2000);

        builder.HasOne<Placement>().WithMany()
            .HasForeignKey(x => x.PlacementId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.FeedbackById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.PlacementId, x.Date }).IsUnique();
        builder.HasIndex(x => x.StudentId);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(500);

        builder.HasOne<Placement>().WithMany()
            .HasForeignKey(x => x.PlacementId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.RecordedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class FinalReportConfiguration : IEntityTypeConfiguration<FinalReport>
{
    public void Configure(EntityTypeBuilder<FinalReport> builder)
    {
        builder.ToTable("FinalReports");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.PlacementId).IsUnique();
        builder.HasIndex(x => x.StudentId);
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Content).HasMaxLength(8000).IsRequired();
        builder.Property(x => x.AttachmentUrl).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.ReviewFeedback).HasMaxLength(2000);

        builder.HasOne<Placement>().WithOne()
            .HasForeignKey<FinalReport>(x => x.PlacementId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EvaluationConfiguration : IEntityTypeConfiguration<Evaluation>
{
    public void Configure(EntityTypeBuilder<Evaluation> builder)
    {
        builder.ToTable("Evaluations", t =>
        {
            t.HasCheckConstraint(
                "CK_Evaluations_ScoreRange",
                """
                CAST("AttitudeScore" AS REAL) >= 0 AND CAST("AttitudeScore" AS REAL) <= 10
                AND CAST("TechnicalScore" AS REAL) >= 0 AND CAST("TechnicalScore" AS REAL) <= 10
                AND CAST("ReportingScore" AS REAL) >= 0 AND CAST("ReportingScore" AS REAL) <= 10
                AND CAST("TotalScore" AS REAL) >= 0 AND CAST("TotalScore" AS REAL) <= 10
                """);
        });

        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.PlacementId).IsUnique();
        builder.Property(x => x.EvaluatorRole).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(x => x.AttitudeScore).HasPrecision(4, 2);
        builder.Property(x => x.TechnicalScore).HasPrecision(4, 2);
        builder.Property(x => x.ReportingScore).HasPrecision(4, 2);
        builder.Property(x => x.TotalScore).HasPrecision(4, 2);
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Comments).HasMaxLength(4000).IsRequired();

        builder.HasOne<Placement>().WithOne()
            .HasForeignKey<Evaluation>(x => x.PlacementId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.EvaluatorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAtUtc });
        builder.HasIndex(x => x.ActorId);
        builder.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000);

        builder.HasOne<User>().WithMany()
            .HasForeignKey(x => x.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
