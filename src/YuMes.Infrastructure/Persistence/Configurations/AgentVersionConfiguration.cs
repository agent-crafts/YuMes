using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class AgentVersionConfiguration : BaseEntityConfiguration<AgentVersion>
{
    public override void Configure(EntityTypeBuilder<AgentVersion> builder)
    {
        base.Configure(builder);
        builder.ToTable("agent_versions", table =>
        {
            table.HasCheckConstraint("ck_agent_versions_number", "version_number > 0");
            table.HasCheckConstraint("ck_agent_versions_temperature", "temperature BETWEEN 0 AND 1");
            table.HasCheckConstraint("ck_agent_versions_status", "status IN (0,1,2)");
            table.HasCheckConstraint("ck_agent_versions_activation", "(status = 0 AND activated_at_utc IS NULL) OR (status <> 0 AND activated_at_utc IS NOT NULL AND lower(btrim(model)) NOT IN ('', 'unconfigured'))");
        });
        builder.HasKey(v => v.Id).HasName("pk_agent_versions");
        builder.Property(v => v.AgentId).HasColumnName("agent_id");
        builder.Property(v => v.VersionNumber).HasColumnName("version_number");
        builder.Property(v => v.Status).HasColumnName("status").HasConversion<int>();
        builder.Property(v => v.Instructions).HasColumnName("instructions").HasMaxLength(AgentVersion.InstructionsLimit).IsRequired();
        builder.Property(v => v.Model).HasColumnName("model").HasMaxLength(AgentVersion.ModelLimit).IsRequired();
        builder.Property(v => v.Temperature).HasColumnName("temperature").HasPrecision(3, 2);
        builder.Property(v => v.ActivatedAtUtc).HasColumnName("activated_at_utc");
        builder.HasIndex(v => new { v.AgentId, v.VersionNumber }).IsUnique().HasDatabaseName("ux_agent_versions_number");
        builder.HasIndex(v => v.AgentId).IsUnique().HasFilter("status = 1").HasDatabaseName("one_active_version_per_agent");
        builder.HasQueryFilter(v => v.Agent.IsActive);
    }
}