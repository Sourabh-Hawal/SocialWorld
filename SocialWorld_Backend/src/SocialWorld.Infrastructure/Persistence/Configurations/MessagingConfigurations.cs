using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Messaging;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> conversation)
    {
        conversation.ToTable("Conversations", table =>
            table.HasCheckConstraint("CK_Conversations_Kind", "[Kind] = 0"));
        conversation.HasKey(x => x.Id);
        conversation.Property(x => x.Id).ValueGeneratedNever();
        conversation.Property(x => x.Kind).HasDefaultValue(ConversationKinds.Direct);
        conversation.Property(x => x.DirectPairKey).HasColumnType("binary(32)");
        conversation.Property(x => x.CreatedAtUtc).UtcColumn();
        conversation.Property(x => x.UpdatedAtUtc).UtcColumn();
        conversation.HasIndex(x => x.DirectPairKey)
            .IsUnique().HasFilter("[DirectPairKey] IS NOT NULL")
            .HasDatabaseName("UQ_Conversations_DirectPairKey");
    }
}

public sealed class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
{
    public void Configure(EntityTypeBuilder<ConversationMember> member)
    {
        member.ToTable("ConversationMembers");
        member.HasKey(x => new { x.ConversationId, x.UserId });
        member.Property(x => x.JoinedAtUtc).UtcColumn();
        member.Property(x => x.LeftAtUtc).UtcColumn();
        member.HasIndex(x => new { x.UserId, x.LeftAtUtc, x.ConversationId })
            .HasDatabaseName("IX_ConversationMembers_UserId_LeftAtUtc_ConversationId");
        member.HasOne(x => x.Conversation).WithMany(x => x.Members)
            .HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction);
        member.HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> message)
    {
        message.ToTable("Messages", table =>
            table.HasCheckConstraint("CK_Messages_Body", "LEN(LTRIM(RTRIM([Body]))) >= 1"));
        message.HasKey(x => x.Id);
        message.Property(x => x.Id).ValueGeneratedNever();
        message.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        message.Property(x => x.ClientMessageId).IsRequired();
        message.Property(x => x.CreatedAtUtc).UtcColumn();
        message.Property(x => x.DeletedAtUtc).UtcColumn();
        message.HasIndex(x => new { x.ConversationId, x.CreatedAtUtc, x.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_Messages_ConversationId_CreatedAtUtc_Id");
        message.HasIndex(x => new { x.ConversationId, x.SenderId, x.ClientMessageId })
            .IsUnique().HasDatabaseName("UQ_Messages_SenderId_ClientMessageId");
        message.HasOne(x => x.Conversation).WithMany(x => x.Messages)
            .HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction);
        message.HasOne(x => x.Sender).WithMany()
            .HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.NoAction);
        // A message can only be sent by a member of its conversation. The alternate key
        // below keeps this invariant in SQL, including direct writes and races.
        message.HasOne<ConversationMember>()
            .WithMany().HasForeignKey(x => new { x.ConversationId, x.SenderId })
            .HasPrincipalKey(x => new { x.ConversationId, x.UserId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class MessageReadReceiptConfiguration : IEntityTypeConfiguration<MessageReadReceipt>
{
    public void Configure(EntityTypeBuilder<MessageReadReceipt> receipt)
    {
        receipt.ToTable("MessageReadReceipts");
        receipt.HasKey(x => new { x.MessageId, x.UserId });
        receipt.Property(x => x.ReadAtUtc).UtcColumn();
        receipt.HasIndex(x => new { x.UserId, x.ReadAtUtc, x.MessageId })
            .HasDatabaseName("IX_MessageReadReceipts_UserId_ReadAtUtc_MessageId");
        receipt.HasOne(x => x.Message).WithMany(x => x.ReadReceipts)
            .HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.NoAction);
        receipt.HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
