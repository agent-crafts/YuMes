using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ProjectIntegrationConfiguration : BaseEntityConfiguration<ProjectIntegration>
{
    public override void Configure(EntityTypeBuilder<ProjectIntegration> builder)
    {
        base.Configure(builder);
        builder.ToTable("project_integrations");
        builder.HasKey(x => x.Id).HasName("pk_project_integrations");
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.McpServerId).HasColumnName("mcp_server_id");
        builder.Property(x => x.IsEnabled).HasColumnName("is_enabled");
        builder.Property(x => x.Settings).HasColumnName("settings").HasMaxLength(ProjectIntegration.SettingsLimit).IsRequired();
        builder.HasIndex(x => new { x.ProjectId, x.McpServerId }).IsUnique().HasDatabaseName("ux_project_integrations_project_server");
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<McpServer>().WithMany().HasForeignKey(x => x.McpServerId).OnDelete(DeleteBehavior.Restrict);
    }
}
