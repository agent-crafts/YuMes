using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ProjectAgentVersionConfiguration : BaseEntityConfiguration<ProjectAgentVersion>
{
    public override void Configure(EntityTypeBuilder<ProjectAgentVersion> builder)
    {
        base.Configure(builder);
        builder.ToTable("project_agent_versions", table =>
        {
            table.HasCheckConstraint("ck_project_agent_versions_number", "version_number > 0");
            table.HasCheckConstraint("ck_project_agent_versions_temperature", "temperature BETWEEN 0 AND 1");
            table.HasCheckConstraint("ck_project_agent_versions_status", "status IN (0,1,2)");
            table.HasCheckConstraint(
                "ck_project_agent_versions_activation",
                "(status = 0 AND activated_at_utc IS NULL) OR (status <> 0 AND activated_at_utc IS NOT NULL AND lower(btrim(model)) NOT IN ('', 'unconfigured'))");
        });
        builder.HasKey(v => v.Id).HasName("pk_project_agent_versions");
        builder.Property(v => v.ProjectAgentId).HasColumnName("project_agent_id");
        builder.Property(v => v.VersionNumber).HasColumnName("version_number");
        builder.Property(v => v.Status).HasColumnName("status").HasConversion<int>();
        builder.Property(v => v.Instructions)
            .HasColumnName("instructions")
            .HasMaxLength(AgentVersion.InstructionsLimit)
            .IsRequired();
        builder.Property(v => v.Model)
            .HasColumnName("model")
            .HasMaxLength(AgentVersion.ModelLimit)
            .IsRequired();
        builder.Property(v => v.Temperature).HasColumnName("temperature").HasPrecision(3, 2);
        builder.Property(v => v.ActivatedAtUtc).HasColumnName("activated_at_utc");
        builder.HasIndex(v => new { v.ProjectAgentId, v.VersionNumber })
            .IsUnique()
            .HasDatabaseName("ux_project_agent_versions_number");
        builder.HasIndex(v => v.ProjectAgentId)
            .IsUnique()
            .HasFilter("status = 1")
            .HasDatabaseName("one_active_version_per_project_agent");
        builder.Property(v => v.SourceCatalogVersionId).HasColumnName("source_catalog_version_id");
        builder.HasOne<AgentVersion>()
            .WithMany()
            .HasForeignKey(v => v.SourceCatalogVersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
