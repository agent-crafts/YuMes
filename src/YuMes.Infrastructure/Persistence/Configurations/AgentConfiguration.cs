using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class AgentConfiguration : BaseEntityConfiguration<Agent>
{
    public override void Configure(EntityTypeBuilder<Agent> builder)
    {
        base.Configure(builder);
        builder.ToTable("agents");
        builder.HasKey(a => a.Id).HasName("pk_agents");
        builder.Property(a => a.DepartmentId).HasColumnName("department_id").IsRequired();
        builder.HasOne<Department>().WithMany().HasForeignKey(a => a.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => a.DepartmentId).HasDatabaseName("ix_agents_department_id");
        builder.Property(a => a.Name).HasColumnName("name").HasMaxLength(Agent.NameLimit).IsRequired();
        builder.Property(a => a.Role).HasColumnName("role").HasConversion<int>();
        builder.Property(a => a.Description).HasColumnName("description").HasMaxLength(Agent.DescriptionLimit);
        builder.Property<string>("NormalizedName").HasColumnName("normalized_name").HasComputedColumnSql("lower(name)", stored: true);
        builder.HasIndex("NormalizedName").IsUnique().HasFilter("is_active").HasDatabaseName("ux_agents_live_name");
        builder.Property(a => a.IsActive).HasColumnName("is_active").IsConcurrencyToken();
        builder.HasQueryFilter(a => a.IsActive);
        builder.HasMany(a => a.Versions).WithOne(v => v.Agent).HasForeignKey(v => v.AgentId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(a => a.Versions).HasField("versions").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}