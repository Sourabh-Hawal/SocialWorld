using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Moderation;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> report)
    {
        report.HasKey(item => item.Id);
        report.Property(item => item.Id).ValueGeneratedNever();
        report.Property(item => item.Reason).HasMaxLength(50).IsRequired();
        report.Property(item => item.Description).HasMaxLength(1000);
        report.Property(item => item.CreatedAtUtc).UtcColumn();
        report.Property(item => item.ResolvedAtUtc).UtcColumn();
        report.Property(item => item.RowVersion).IsRowVersion().IsConcurrencyToken();
        report.HasIndex(item => new { item.Status, item.CreatedAtUtc, item.Id })
            .IsDescending(false, true, true).HasDatabaseName("IX_Reports_Status_CreatedAtUtc_Id");
        report.HasIndex(item => new { item.ReporterId, item.CreatedAtUtc })
            .HasDatabaseName("IX_Reports_ReporterId_CreatedAtUtc");
        report.HasOne(item => item.Reporter).WithMany().HasForeignKey(item => item.ReporterId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Reports_AspNetUsers_ReporterId");
        report.HasOne(item => item.TargetUser).WithMany().HasForeignKey(item => item.TargetUserId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Reports_AspNetUsers_TargetUserId");
        report.HasOne(item => item.TargetPost).WithMany().HasForeignKey(item => item.TargetPostId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Reports_Posts_TargetPostId");
        report.HasOne(item => item.TargetComment).WithMany().HasForeignKey(item => item.TargetCommentId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Reports_Comments_TargetCommentId");
        report.ToTable("Reports", table =>
        {
            table.HasCheckConstraint("CK_Reports_TargetType", "[TargetType] IN (1,2,3)");
            table.HasCheckConstraint("CK_Reports_TargetMatch", "([TargetType] = 1 AND [TargetUserId] IS NOT NULL AND [TargetPostId] IS NULL AND [TargetCommentId] IS NULL) OR ([TargetType] = 2 AND [TargetUserId] IS NULL AND [TargetPostId] IS NOT NULL AND [TargetCommentId] IS NULL) OR ([TargetType] = 3 AND [TargetUserId] IS NULL AND [TargetPostId] IS NULL AND [TargetCommentId] IS NOT NULL)");
            table.HasCheckConstraint("CK_Reports_Status", "[Status] IN (0,1,2)");
            table.HasCheckConstraint("CK_Reports_ResolvedAt", "[Status] = 0 AND [ResolvedAtUtc] IS NULL OR [Status] IN (1,2) AND [ResolvedAtUtc] IS NOT NULL");
            table.HasCheckConstraint("CK_Reports_Reason", "LEN(LTRIM(RTRIM([Reason]))) > 0");
        });
    }
}

public sealed class ModerationActionConfiguration : IEntityTypeConfiguration<ModerationAction>
{
    public void Configure(EntityTypeBuilder<ModerationAction> action)
    {
        action.HasKey(item => item.Id);
        action.Property(item => item.Id).ValueGeneratedNever();
        action.Property(item => item.Note).HasMaxLength(1000);
        action.Property(item => item.CreatedAtUtc).UtcColumn();
        action.HasIndex(item => new { item.ReportId, item.CreatedAtUtc, item.Id })
            .IsDescending(false, true, true).HasDatabaseName("IX_ModerationActions_ReportId_CreatedAtUtc");
        action.HasOne(item => item.Report).WithMany(item => item.Actions).HasForeignKey(item => item.ReportId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ModerationActions_Reports_ReportId");
        action.HasOne(item => item.Moderator).WithMany().HasForeignKey(item => item.ModeratorId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ModerationActions_AspNetUsers_ModeratorId");
        action.ToTable("ModerationActions", table => table.HasCheckConstraint("CK_ModerationActions_ActionType", "[ActionType] IN (1,2)"));
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> log)
    {
        log.HasKey(item => item.Id);
        log.Property(item => item.Id).ValueGeneratedNever();
        log.Property(item => item.EventType).HasMaxLength(80).IsRequired();
        log.Property(item => item.TraceId).HasMaxLength(64);
        log.Property(item => item.CreatedAtUtc).UtcColumn();
        log.HasIndex(item => new { item.CreatedAtUtc, item.Id }).IsDescending(true, true).HasDatabaseName("IX_AuditLogs_CreatedAtUtc_Id");
        log.HasIndex(item => item.ActorId).HasDatabaseName("IX_AuditLogs_ActorId");
        log.HasOne(item => item.Actor).WithMany().HasForeignKey(item => item.ActorId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AuditLogs_AspNetUsers_ActorId");
        log.ToTable("AuditLogs");
    }
}
