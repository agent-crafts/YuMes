using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ProjectToolConfiguration : BaseEntityConfiguration<ProjectTool>
{
    public override void Configure(EntityTypeBuilder<ProjectTool> builder)
    {
        base.Configure(builder);
        builder.ToTable("project_tools", table => table.HasCheckConstraint("ck_project_tools_status", "status IN (0,1)"));
        builder.HasKey(x => x.Id).HasName("pk_project_tools");
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.ToolId).HasColumnName("tool_id");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>();
        builder.HasIndex(x => new { x.ProjectId, x.ToolId }).IsUnique().HasDatabaseName("ux_project_tools_project_tool");
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Tool>().WithMany().HasForeignKey(x => x.ToolId).OnDelete(DeleteBehavior.Cascade);
    }
}
