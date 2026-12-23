using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using YuMes.Domain.Repositories;

namespace YuMes.Infrastructure.Persistence;

internal sealed class UnitOfWork(YuMesDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken token = default) => context.SaveChangesAsync(token);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation,
        Func<TResult, bool> succeeded, Func<PersistenceFailure, TResult> onFailure, CancellationToken token = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        try
        {
            var result = await operation(token);
            if (succeeded(result)) await transaction.CommitAsync(token);
            else { await transaction.RollbackAsync(token); context.ChangeTracker.Clear(); }
            return result;
        }
        catch (Exception ex) when (Classify(ex) is not null)
        {
            // Dispose rolls back an unfinished transaction. PostgreSQL may already
            // have ended it when COMMIT fails, even while Connection is non-null.
            context.ChangeTracker.Clear();
            return onFailure(Classify(ex)!.Value);
        }
    }

    private static PersistenceFailure? Classify(Exception ex)
    {
        if (ex is DbUpdateConcurrencyException) return PersistenceFailure.Conflict;
        var pg = ex as PostgresException ?? ex.InnerException as PostgresException;
        return pg?.SqlState switch
        {
            PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.ForeignKeyViolation => PersistenceFailure.Conflict,
            PostgresErrorCodes.UniqueViolation when pg.ConstraintName is "ux_project_mcp_servers_project_server" or "ux_project_tools_project_tool" or "ux_project_agents_project_agent" => PersistenceFailure.Conflict,
            PostgresErrorCodes.UniqueViolation when pg.ConstraintName == "ux_agents_live_name" => PersistenceFailure.DuplicateAgentName,
            PostgresErrorCodes.UniqueViolation when pg.ConstraintName == "ux_project_members_project_user" => PersistenceFailure.DuplicateProjectMembership,
            PostgresErrorCodes.UniqueViolation when pg.ConstraintName is "ux_agent_versions_number" or "one_active_version_per_agent" => PersistenceFailure.Conflict,
            PostgresErrorCodes.UniqueViolation when pg.ConstraintName == "ux_conversation_messages_conversation_sequence" => PersistenceFailure.Conflict,
            _ => null
        };
    }
}
