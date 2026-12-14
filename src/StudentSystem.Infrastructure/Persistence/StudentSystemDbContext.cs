using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentSystem.Infrastructure.Persistence.Models;

namespace StudentSystem.Infrastructure.Persistence;

public sealed class StudentSystemDbContext(DbContextOptions<StudentSystemDbContext> options)
    : IdentityDbContext<StudentSystemUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<InternshipPeriod> InternshipPeriods => Set<InternshipPeriod>();
    public DbSet<HostOrganization> HostOrganizations => Set<HostOrganization>();
    public DbSet<InternshipOpportunity> InternshipOpportunities => Set<InternshipOpportunity>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<Placement> Placements => Set<Placement>();
    public DbSet<ProgressEntry> ProgressEntries => Set<ProgressEntry>();
    public DbSet<ProgressFeedback> ProgressFeedback => Set<ProgressFeedback>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Department>(entity =>
        {
            entity.Property(department => department.Code).HasMaxLength(32);
            entity.Property(department => department.Name).HasMaxLength(200);
            entity.HasIndex(department => department.Code).IsUnique();
        });

        builder.Entity<StudentSystemUser>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(user => user.FullName).HasMaxLength(200);
            entity.HasOne<Department>().WithMany()
                .HasForeignKey(user => user.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasOne<StudentSystemUser>().WithMany()
                .HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InternshipPeriod>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint("CK_InternshipPeriods_Dates",
                """
                "StartAtUtc" < "EndAtUtc"
                AND "ApplicationDeadlineUtc" BETWEEN "StartAtUtc" AND "EndAtUtc"
                """));
            entity.Property(period => period.Name).HasMaxLength(200);
            entity.Property(period => period.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasOne<Department>().WithMany()
                .HasForeignKey(period => period.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<HostOrganization>().Property(organization => organization.Name).HasMaxLength(200);

        builder.Entity<InternshipOpportunity>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint("CK_InternshipOpportunities_Quota",
                """ "Quota" > 0 AND "AcceptedCount" BETWEEN 0 AND "Quota" """));
            entity.Property(opportunity => opportunity.Title).HasMaxLength(200);
            entity.Property(opportunity => opportunity.Location).HasMaxLength(200);
            entity.Property(opportunity => opportunity.Field).HasMaxLength(100);
            entity.Property(opportunity => opportunity.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(opportunity => opportunity.RowVersion).IsRowVersion();
            entity.HasAlternateKey(opportunity => new { opportunity.Id, opportunity.PeriodId });
            entity.HasOne<InternshipPeriod>().WithMany()
                .HasForeignKey(opportunity => opportunity.PeriodId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<HostOrganization>().WithMany()
                .HasForeignKey(opportunity => opportunity.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.ApplyConfiguration(new ApplicationConfiguration());

        builder.Entity<Placement>(entity =>
        {
            entity.Property(placement => placement.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(placement => placement.SupervisorName).HasMaxLength(200);
            entity.Property(placement => placement.SupervisorEmail).HasMaxLength(256);
            entity.HasOne<Application>().WithOne()
                .HasForeignKey<Placement>(placement => placement.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProgressEntry>(entity =>
        {
            entity.HasIndex(entry => new { entry.PlacementId, entry.WorkDate });
            entity.HasOne<Placement>().WithMany()
                .HasForeignKey(entry => entry.PlacementId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProgressFeedback>(entity =>
        {
            entity.HasOne<ProgressEntry>().WithMany()
                .HasForeignKey(feedback => feedback.ProgressEntryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StudentSystemUser>().WithMany()
                .HasForeignKey(feedback => feedback.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Evaluation>(entity =>
        {
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Evaluations_Scores",
                    """
                    "WorkCompletionScore" BETWEEN 0 AND 3
                    AND "ResultQualityScore" BETWEEN 0 AND 3
                    AND "ProfessionalismScore" BETWEEN 0 AND 2
                    AND "CollaborationScore" BETWEEN 0 AND 2
                    """);
                table.HasCheckConstraint("CK_Evaluations_Finalization",
                    """ ("FinalizedById" IS NULL) = ("FinalizedAtUtc" IS NULL) """);
            });
            entity.Property(evaluation => evaluation.TotalScore).HasComputedColumnSql(
                """ "WorkCompletionScore" + "ResultQualityScore" + "ProfessionalismScore" + "CollaborationScore" """,
                stored: true);
            entity.HasOne<Placement>().WithOne()
                .HasForeignKey<Evaluation>(evaluation => evaluation.PlacementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StudentSystemUser>().WithMany()
                .HasForeignKey(evaluation => evaluation.EvaluatorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StudentSystemUser>().WithMany()
                .HasForeignKey(evaluation => evaluation.FinalizedById).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.Property(log => log.EntityType).HasMaxLength(64);
            entity.Property(log => log.Action).HasMaxLength(64);
            entity.Property(log => log.PreviousStatus).HasMaxLength(32);
            entity.Property(log => log.NewStatus).HasMaxLength(32);
            entity.HasIndex(log => new { log.EntityType, log.EntityId, log.CreatedAtUtc });
            entity.HasOne<StudentSystemUser>().WithMany()
                .HasForeignKey(log => log.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
