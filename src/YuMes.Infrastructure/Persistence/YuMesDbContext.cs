using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Services;
using YuMes.Infrastructure.Persistence.Configurations;

namespace YuMes.Infrastructure.Persistence;

public sealed class YuMesDbContext(
    DbContextOptions<YuMesDbContext> options,
    IApplicationContext? applicationContext = null) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Tool> Tools => Set<Tool>();
    public DbSet<ProjectTool> ProjectTools => Set<ProjectTool>();
    public DbSet<ProjectAgentTool> ProjectAgentTools => Set<ProjectAgentTool>();
    public DbSet<ProjectAgent> ProjectAgents => Set<ProjectAgent>();
    public DbSet<ProjectAgentVersion> ProjectAgentVersions => Set<ProjectAgentVersion>();
    public DbSet<McpServer> McpServers => Set<McpServer>();
    public DbSet<McpTool> McpTools => Set<McpTool>();
    public DbSet<Agent> Agents => Set<Agent>();
    public DbSet<AgentVersion> AgentVersions => Set<AgentVersion>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();

    public DbSet<Discipline> Disciplines => Set<Discipline>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMcpServer> ProjectMcpServers => Set<ProjectMcpServer>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    internal Guid? CurrentProjectId => applicationContext?.ProjectId;

    internal Guid? CurrentUserId => applicationContext?.UserId;

    private void ApplyAudit()
    {
        foreach (var entry in ChangeTracker.Entries<Base>())
        {
            var actor = CurrentUserId;


            if (entry.State == EntityState.Added)
            {
                entry.Property(e => e.CreatedBy).CurrentValue = actor;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.CreatedBy).IsModified = false;

                if (entry.Metadata.FindProperty(nameof(Base.UpdatedBy)) is not null)
                {
                    entry.Property(e => e.UpdatedBy).CurrentValue = actor;
                }
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAudit();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAudit();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new AgentConfiguration());
        modelBuilder.ApplyConfiguration(new ToolConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectToolConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectAgentConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectAgentToolConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectAgentVersionConfiguration());
        modelBuilder.ApplyConfiguration(new McpServerConfiguration());
        modelBuilder.ApplyConfiguration(new McpToolConfiguration());
        modelBuilder.ApplyConfiguration(new AgentToolConfiguration());
        modelBuilder.ApplyConfiguration(new ToolPermissionConfiguration());
        modelBuilder.ApplyConfiguration(new AgentVersionConfiguration());
        modelBuilder.ApplyConfiguration(new DisciplineConfiguration());
        modelBuilder.ApplyConfiguration(new TeamMemberConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectMemberConfiguration());
        modelBuilder.ApplyConfiguration(new ProjectMcpServerConfiguration());
        modelBuilder.ApplyConfiguration(new ConversationConfiguration());
        modelBuilder.ApplyConfiguration(new ConversationMessageConfiguration());
    }
}
