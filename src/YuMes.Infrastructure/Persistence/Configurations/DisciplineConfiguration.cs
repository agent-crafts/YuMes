using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class DisciplineConfiguration : BaseEntityConfiguration<Discipline>
{
    public override void Configure(EntityTypeBuilder<Discipline> builder)
    {
        base.Configure(builder);
        builder.ToTable("disciplines");
        builder.HasKey(a => a.Id).HasName("pk_disciplines");
        builder.Property(a => a.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(a => a.Description).HasColumnName("description").HasMaxLength(Discipline.DescriptionLimit);
        builder.HasQueryFilter(a => a.IsActive);
        builder.Property(a => a.Name).HasColumnName("name").HasMaxLength(Discipline.NameLimit).IsRequired();
    }
}
