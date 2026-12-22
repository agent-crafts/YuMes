using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class TeamMemberConfiguration : BaseEntityConfiguration<TeamMember>
{
    public override void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        base.Configure(builder);
        builder.ToTable("team_members", table =>
        {
            table.HasCheckConstraint("ck_team_members_status", "status IN (0,1,2,3,4,5)");
            table.HasCheckConstraint("ck_team_members_reporting", "reports_to_id <> id");
            table.HasCheckConstraint("ck_team_members_inactive", "is_active OR status = 0");
        });
        builder.HasKey(a => a.Id).HasName("pk_team_members");
        builder.Property(a => a.Name).HasColumnName("name").HasMaxLength(TeamMember.NameLimit).IsRequired();
        builder.Property(a => a.Icon).HasColumnName("icon").HasMaxLength(TeamMember.IconLimit).IsRequired();
        builder.Property(a => a.Description).HasColumnName("description").HasMaxLength(TeamMember.DescriptionLimit);
        builder.Property(a => a.AdditionalInstructions).HasColumnName("additional_instructions").HasMaxLength(TeamMember.AdditionalInstructionsLimit);
        builder.Property(a => a.ProjectId).HasColumnName("project_id");
        builder.HasOne<Project>().WithMany().HasForeignKey(a => a.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(a => a.AgentId).HasColumnName("agent_id");
        builder.Property(a => a.DisciplineId).HasColumnName("discipline_id");
        builder.Property(a => a.ReportsToId).HasColumnName("reports_to_id");
        builder.Property(a => a.Status).HasColumnName("status").HasConversion<int>();
        builder.Property(a => a.IsActive).HasColumnName("is_active");
        builder.HasQueryFilter(a => a.IsActive);
        builder.HasOne<Agent>().WithMany().HasForeignKey(a => a.AgentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Discipline>().WithMany().HasForeignKey(a => a.DisciplineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TeamMember>().WithMany().HasForeignKey(a => a.ReportsToId).OnDelete(DeleteBehavior.Restrict);
    }
}
