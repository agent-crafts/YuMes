using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class ToolConfiguration : BaseEntityConfiguration<Tool>
{
    public override void Configure(EntityTypeBuilder<Tool> builder)
    {
        base.Configure(builder);
        builder.ToTable("tools", table =>
        {
            table.HasCheckConstraint("ck_tools_type", "type IN (0,1)");
            table.HasCheckConstraint("ck_tools_mcp_schema", "type <> 1 OR input_schema IS NOT NULL");
        });
        builder.HasKey(tool => tool.Id).HasName("pk_tools");
        builder.Property(tool => tool.Name).HasColumnName("name").HasMaxLength(Tool.NameLimit).IsRequired();
        builder.Property(tool => tool.DisplayName).HasColumnName("display_name").HasMaxLength(Tool.DisplayNameLimit).IsRequired();
        builder.Property(tool => tool.Description).HasColumnName("description").HasMaxLength(Tool.DescriptionLimit).IsRequired();
        builder.Property(tool => tool.InputSchema).HasColumnName("input_schema").HasColumnType("jsonb");
        builder.Property(tool => tool.Type).HasColumnName("type").HasConversion<int>();
        builder.Property(tool => tool.DeletedAtUtc).HasColumnName("deleted_at_utc").HasColumnType("timestamp with time zone").IsConcurrencyToken();
        builder.HasIndex(t => t.Name).IsUnique().HasFilter("type = 0").HasDatabaseName("ux_tools_native_name");
        builder.HasMany(t => t.Permissions).WithOne().HasForeignKey(p => p.ToolId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Permissions).HasField("_permissions").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(t => t.UserPermissions).WithOne().HasForeignKey(p => p.ToolId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.UserPermissions).HasField("_userPermissions").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasQueryFilter(tool => tool.DeletedAtUtc == null);
    }
}
