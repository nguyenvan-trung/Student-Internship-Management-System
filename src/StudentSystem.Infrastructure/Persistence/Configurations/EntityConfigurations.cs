using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSystem.Domain.Applications;
using StudentSystem.Domain.Audit;
using StudentSystem.Domain.Evaluations;
using StudentSystem.Domain.InternshipPeriods;
using StudentSystem.Domain.Opportunities;
using StudentSystem.Domain.Placements;
using StudentSystem.Domain.Progress;
using StudentSystem.Domain.Users;

namespace StudentSystem.Infrastructure.Persistence.Configurations;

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
    }
}

public sealed class InternshipPeriodConfiguration : IEntityTypeConfiguration<InternshipPeriod>
{
    public void Configure(EntityTypeBuilder<InternshipPeriod> builder)
    {
        builder.ToTable("InternshipPeriods");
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
        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Organization).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200);
        builder.Property(x => x.Field).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.Requirements).HasMaxLength(4000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

public sealed class ApplicationConfiguration : IEntityTypeConfiguration<Domain.Applications.Application>
{
    public void Configure(EntityTypeBuilder<Domain.Applications.Application> builder)
    {
        builder.ToTable("Applications");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.StudentId, x.PeriodId });
        builder.HasIndex(x => x.OpportunityId);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.CoverLetter).HasMaxLength(4000);
        builder.Property(x => x.ReviewReason).HasMaxLength(1000);

        // Partial unique index preventing duplicate active applications for the same (StudentId, OpportunityId)
        builder.HasIndex(x => new { x.StudentId, x.OpportunityId })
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
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.SupervisorName).HasMaxLength(200);
        builder.Property(x => x.SupervisorContact).HasMaxLength(250);
        builder.Property(x => x.CancelReason).HasMaxLength(1000);

        // Partial unique index ensuring at most 1 active Placement per (StudentId, PeriodId)
        builder.HasIndex(x => new { x.StudentId, x.PeriodId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('InProgress', 'AwaitingEvaluation', 'Completed')");
    }
}

public sealed class ProgressEntryConfiguration : IEntityTypeConfiguration<ProgressEntry>
{
    public void Configure(EntityTypeBuilder<ProgressEntry> builder)
    {
        builder.ToTable("ProgressEntries");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.PlacementId);
        builder.Property(x => x.WorkSummary).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.HoursSpent).HasPrecision(5, 2);
        builder.Property(x => x.Feedback).HasMaxLength(2000);
    }
}

public sealed class EvaluationConfiguration : IEntityTypeConfiguration<Evaluation>
{
    public void Configure(EntityTypeBuilder<Evaluation> builder)
    {
        builder.ToTable("Evaluations");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.PlacementId).IsUnique();
        builder.Property(x => x.AttitudeScore).HasPrecision(4, 2);
        builder.Property(x => x.TechnicalScore).HasPrecision(4, 2);
        builder.Property(x => x.ReportingScore).HasPrecision(4, 2);
        builder.Property(x => x.TotalScore).HasPrecision(4, 2);
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Comments).HasMaxLength(4000).IsRequired();
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.EntityType);
        builder.HasIndex(x => x.EntityId);
        builder.HasIndex(x => x.ActorId);
        builder.HasIndex(x => x.CreatedAtUtc);
        builder.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000);
    }
}
