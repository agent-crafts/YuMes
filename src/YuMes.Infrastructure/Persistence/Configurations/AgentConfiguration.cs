using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class AgentConfiguration : BaseEntityConfiguration<Agent>
{
    public override void Configure(EntityTypeBuilder<Agent> builder)
    {
        base.Configure(builder);
        builder.ToTable("agents", table =>
        {
            table.HasCheckConstraint("ck_agents_status", "status IN (0,1)");
        });
        builder.HasKey(a => a.Id).HasName("pk_agents");
        builder.Property(a => a.Name).HasColumnName("name").HasMaxLength(Agent.NameLimit).IsRequired();
        builder.Property(a => a.Role).HasColumnName("role").HasConversion<int>();
        builder.Property(a => a.Description).HasColumnName("description").HasMaxLength(Agent.DescriptionLimit);
        builder.Property(a => a.Status).HasColumnName("status").HasConversion<int>();
        builder.Property<string>("NormalizedName").HasColumnName("normalized_name").HasComputedColumnSql("lower(name)", stored: true);
        builder.HasIndex("NormalizedName").IsUnique().HasFilter("deleted_at_utc IS NULL").HasDatabaseName("ux_agents_live_name");
        builder.Property(a => a.DeletedAtUtc).HasColumnName("deleted_at_utc").HasColumnType("timestamp with time zone").IsConcurrencyToken();
        builder.HasQueryFilter(a => a.DeletedAtUtc == null);
        builder.HasMany(a => a.Versions).WithOne(v => v.Agent).HasForeignKey(v => v.AgentId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(a => a.Versions).HasField("versions").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}