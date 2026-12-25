using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ProjectAgentToolConfiguration : BaseEntityConfiguration<ProjectAgentTool>
{
    public override void Configure(EntityTypeBuilder<ProjectAgentTool> builder)
    {
        base.Configure(builder);

        builder.ToTable("project_agent_tools", table =>
            table.HasCheckConstraint("ck_project_agent_tools_status", "status IN (0,1)"));

        builder.HasKey(x => x.Id).HasName("pk_project_agent_tools");
        builder.Property(x => x.ProjectAgentId).HasColumnName("project_agent_id");
        builder.Property(x => x.ToolId).HasColumnName("tool_id");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>();

        builder.HasIndex(x => new { x.ProjectAgentId, x.ToolId })
            .IsUnique()
            .HasDatabaseName("ux_project_agent_tools_agent_tool");

        builder.HasOne<ProjectAgent>().WithMany().HasForeignKey(x => x.ProjectAgentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Tool>().WithMany().HasForeignKey(x => x.ToolId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
