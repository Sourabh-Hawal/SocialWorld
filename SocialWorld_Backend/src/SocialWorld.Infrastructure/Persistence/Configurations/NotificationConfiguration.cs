using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Notifications;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> notification)
    {
        notification.ToTable("Notifications", table =>
        {
            table.HasCheckConstraint("CK_Notifications_Kind", "[Kind] BETWEEN 1 AND 8");
        });
        notification.HasKey(x => x.Id);
        notification.Property(x => x.Id).ValueGeneratedNever();
        notification.Property(x => x.Kind).IsRequired();
        notification.Property(x => x.IsRead).HasDefaultValue(false);
        notification.Property(x => x.CreatedAtUtc).UtcColumn();
        notification.HasIndex(x => new { x.RecipientId, x.IsRead, x.CreatedAtUtc, x.Id })
            .IsDescending(false, false, true, true)
            .HasDatabaseName("IX_Notifications_RecipientId_IsRead_CreatedAtUtc_Id");
        notification.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientId).OnDelete(DeleteBehavior.NoAction);
        notification.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.NoAction);
        notification.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        notification.HasOne(x => x.Comment).WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.NoAction);
        notification.HasOne(x => x.Message).WithMany(x => x.Notifications).HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.NoAction);
        notification.HasIndex(x => x.MessageId).HasDatabaseName("IX_Notifications_MessageId");
    }
}
