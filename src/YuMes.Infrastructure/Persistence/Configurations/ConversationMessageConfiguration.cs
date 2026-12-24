using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ConversationMessageConfiguration : BaseEntityConfiguration<ConversationMessage>
{
    public override void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        base.Configure(builder);
        builder.ToTable("conversation_messages", table =>
        {
            table.HasCheckConstraint("ck_conversation_messages_sequence", "sequence > 0");
            table.HasCheckConstraint("ck_conversation_messages_role", "role IN (0,1)");
            table.HasCheckConstraint(
                "ck_conversation_messages_content",
                $"btrim(content) <> '' AND ((role = {(int)ConversationMessageRole.User} "
                + $"AND char_length(content) <= {ConversationMessage.UserContentLimit}) "
                + $"OR (role = {(int)ConversationMessageRole.Assistant} "
                + $"AND char_length(content) <= {ConversationMessage.AssistantContentLimit}))");
        });
        builder.HasKey(m => m.Id).HasName("pk_conversation_messages");

        // Messages are immutable getter-only entries, so every column is mapped explicitly.
        builder.Property(m => m.ConversationId).HasColumnName("conversation_id").IsRequired();
        builder.Property(m => m.Sequence).HasColumnName("sequence").IsRequired();
        builder.Property(m => m.Role).HasColumnName("role").HasConversion<int>().IsRequired();
        builder.Property(m => m.Content)
            .HasColumnName("content")
            .HasMaxLength(ConversationMessage.AssistantContentLimit)
            .IsRequired();

        // Also serves ordered history retrieval for one conversation.
        builder.HasIndex(m => new { m.ConversationId, m.Sequence })
            .IsUnique()
            .HasDatabaseName("ux_conversation_messages_conversation_sequence");
    }
}
