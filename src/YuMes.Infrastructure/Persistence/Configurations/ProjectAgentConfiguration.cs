using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ProjectAgentConfiguration : BaseEntityConfiguration<ProjectAgent>
{
    public override void Configure(EntityTypeBuilder<ProjectAgent> builder)
    {
        base.Configure(builder);
        builder.ToTable("project_agents",
            table => table.HasCheckConstraint("ck_project_agents_status", "status IN (0,1)"));
        builder.HasKey(x => x.Id).HasName("pk_project_agents");
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.AgentId).HasColumnName("agent_id");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>();
        builder.HasIndex(x => new { x.ProjectId, x.AgentId })
            .IsUnique()
            .HasDatabaseName("ux_project_agents_project_agent");
        builder.HasMany(x => x.Tools)
            .WithOne()
            .HasForeignKey(x => x.ProjectAgentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Tools).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Versions)
            .WithOne()
            .HasForeignKey(x => x.ProjectAgentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Agent>()
            .WithMany()
            .HasForeignKey(x => x.AgentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
