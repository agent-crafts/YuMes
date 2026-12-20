using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YuMes.Domain.Catalogs;
using YuMes.Domain.Entities;

namespace YuMes.Infrastructure.Persistence.Configurations;

internal sealed class McpServerConfiguration : BaseEntityConfiguration<McpServer>
{
    public override void Configure(EntityTypeBuilder<McpServer> builder)
    {
        base.Configure(builder);
        builder.ToTable("mcp_servers");
        builder.HasKey(server => server.Id).HasName("pk_mcp_servers");
        builder.Property(server => server.Name).HasColumnName("name").HasMaxLength(McpServer.NameLimit).IsRequired();
        builder.Property(server => server.Endpoint).HasColumnName("endpoint").HasMaxLength(McpServer.EndpointLimit).IsRequired();
        builder.Property(server => server.Icon).HasColumnName("icon").HasMaxLength(McpServerIcons.MaxLength).HasDefaultValue(McpServerIcons.Default).IsRequired();
        builder.Property(server => server.AuthenticationType).HasColumnName("authentication_type").IsRequired();
        builder.Property(server => server.ProtectedCredential).HasColumnName("protected_credential");
        builder.Property(server => server.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(server => server.IsEnabled).HasColumnName("is_enabled").IsRequired();
    }
}
