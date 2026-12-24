using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ConversationConfiguration : BaseEntityConfiguration<Conversation>
{
    public override void Configure(EntityTypeBuilder<Conversation> builder)
    {
        base.Configure(builder);
        builder.ToTable("conversations", table => table.HasCheckConstraint(
            "ck_conversations_last_message_sequence",
            "last_message_sequence >= 0"));
        builder.HasKey(c => c.Id).HasName("pk_conversations");

        // Ownership and version association are immutable getter-only properties, so they are mapped explicitly.
        builder.Property(c => c.OwnerUserId).HasColumnName("owner_user_id").IsRequired();
        builder.Property(c => c.ProjectAgentVersionId).HasColumnName("project_agent_version_id").IsRequired();

        builder.Property(c => c.LastMessageSequence).HasColumnName("last_message_sequence").IsRequired();

        // Turn claim used to stop two requests running the model for the same conversation at once.
        // It is persistence-only state, so it is mapped as shadow properties rather than domain members.
        builder.Property<Guid?>(ConversationRepositoryColumns.ActiveTurnId).HasColumnName("active_turn_id");
        builder.Property<DateTimeOffset?>(ConversationRepositoryColumns.ActiveTurnExpiresAtUtc)
            .HasColumnName("active_turn_expires_at_utc")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(c => new { c.OwnerUserId, c.CreatedAtUtc })
            .HasDatabaseName("ix_conversations_owner_created_at_utc");
        builder.HasIndex(c => c.ProjectAgentVersionId)
            .HasDatabaseName("ix_conversations_project_agent_version_id");

        // History is never removed by cascading from a user or a project agent version.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.OwnerUserId)
            .HasConstraintName("fk_conversations_owner_user_id")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectAgentVersion>()
            .WithMany()
            .HasForeignKey(c => c.ProjectAgentVersionId)
            .HasConstraintName("fk_conversations_project_agent_version_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.LoadedMessages)
            .WithOne()
            .HasForeignKey(m => m.ConversationId)
            .HasConstraintName("fk_conversation_messages_conversation_id")
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(c => c.LoadedMessages).HasField("messages").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
