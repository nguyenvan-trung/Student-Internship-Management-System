using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentSystem.Infrastructure.Persistence.Models;

namespace StudentSystem.Infrastructure.Persistence;

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    private const string ActiveStatuses = "'Submitted', 'UnderReview', 'Accepted'";

    public void Configure(EntityTypeBuilder<Application> entity)
    {
        entity.Property(application => application.Status).HasConversion<string>().HasMaxLength(16);
        entity.Property(application => application.RowVersion).IsRowVersion();
        entity.HasOne<StudentSystemUser>().WithMany()
            .HasForeignKey(application => application.StudentId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<StudentSystemUser>().WithMany()
            .HasForeignKey(application => application.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<InternshipOpportunity>().WithMany()
            .HasForeignKey(application => new { application.OpportunityId, application.PeriodId })
            .HasPrincipalKey(opportunity => new { opportunity.Id, opportunity.PeriodId })
            .OnDelete(DeleteBehavior.Restrict);

        entity.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Applications_SubmissionSlot",
                $"""
                ("Status" IN ({ActiveStatuses}) AND "SubmissionSlot" IS NOT NULL
                    AND "SubmissionSlot" BETWEEN 1 AND 2)
                OR ("Status" IN ('Draft', 'Withdrawn', 'Rejected') AND "SubmissionSlot" IS NULL)
                """);
            table.HasCheckConstraint("CK_Applications_SubmittedContent",
                """
                ("Status" NOT IN ('Submitted', 'UnderReview', 'Accepted', 'Rejected') OR "SubmittedAtUtc" IS NOT NULL)
                AND ("SubmittedAtUtc" IS NULL OR ("CoverLetter" IS NOT NULL AND "CoverLetter" ~ '[^[:space:]]'))
                AND ("Status" <> 'Draft' OR "SubmittedAtUtc" IS NULL)
                """);
            table.HasCheckConstraint("CK_Applications_Review",
                """
                (("ReviewedById" IS NULL) = ("ReviewedAtUtc" IS NULL))
                AND ("Status" NOT IN ('Accepted', 'Rejected') OR "ReviewedById" IS NOT NULL)
                AND ("Status" <> 'Rejected' OR ("DecisionReason" IS NOT NULL AND "DecisionReason" ~ '[^[:space:]]'))
                """);
        });

        entity.HasIndex(application => new { application.StudentId, application.OpportunityId })
            .HasDatabaseName("UX_Applications_ActiveStudentOpportunity")
            .HasFilter($""" "Status" IN ({ActiveStatuses}) """)
            .IsUnique();
        entity.HasIndex(application => new { application.StudentId, application.PeriodId, application.SubmissionSlot })
            .HasDatabaseName("UX_Applications_StudentPeriodSlot")
            .HasFilter(""" "SubmissionSlot" IS NOT NULL """)
            .IsUnique();
        entity.HasIndex(application => new { application.StudentId, application.UpdatedAtUtc });
    }
}
