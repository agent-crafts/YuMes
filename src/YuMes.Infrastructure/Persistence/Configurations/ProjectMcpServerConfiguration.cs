using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ProjectMcpServerConfiguration : BaseEntityConfiguration<ProjectMcpServer>
{
    public override void Configure(EntityTypeBuilder<ProjectMcpServer> builder)
    {
        base.Configure(builder);
        builder.ToTable("project_mcp_servers");
        builder.HasKey(x => x.Id).HasName("pk_project_mcp_servers");
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.McpServerId).HasColumnName("mcp_server_id");
        builder.Property(x => x.IsEnabled).HasColumnName("is_enabled");
        builder.Property(x => x.Settings).HasColumnName("settings").HasMaxLength(ProjectMcpServer.SettingsLimit).IsRequired();
        builder.Property(x => x.ProtectedCredential).HasColumnName("protected_credential");
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.HasIndex(x => new { x.ProjectId, x.McpServerId }).IsUnique().HasDatabaseName("ux_project_mcp_servers_project_server");
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<McpServer>().WithMany().HasForeignKey(x => x.McpServerId).OnDelete(DeleteBehavior.Restrict);
    }
}
