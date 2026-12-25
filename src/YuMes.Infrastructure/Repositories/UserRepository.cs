using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Z.EntityFramework.Plus;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Queries;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class UserRepository : GenericRepository<User>, IUserRepository
{
    private readonly YuMesDbContext context;

    public UserRepository(YuMesDbContext context) : base(context) => this.context = context;

    public override Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task<bool> SetAccessAsync(Guid ownerId, Guid userId, UserRole role, bool active, CancellationToken cancellationToken = default)
    {
        if (ownerId == userId || !Enum.IsDefined(role) || (role == UserRole.Owner && !active)) return false;

        var current = context.Database.CurrentTransaction;
        if (current is not null && current.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
            throw new InvalidOperationException("Updating user access requires a serializable transaction.");

        if (current is null) throw new InvalidOperationException("A command transaction is required.");
        var now = DateTimeOffset.UtcNow;
            var updated = await context.Users
                .Where(user => user.Id == userId && context.Users.Any(owner =>
                    owner.Id == ownerId && owner.Role == UserRole.Owner && owner.IsActive))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(user => user.Role, role)
                    .SetProperty(user => user.IsActive, active)
                    .SetProperty(user => user.UpdatedAtUtc, now)
                    .SetProperty(user => user.UpdatedBy, (Guid?)ownerId), cancellationToken);
        return updated == 1;
    }

    public async Task<PagedResult<User>> SearchAsync(UserDirectoryQuery request, CancellationToken cancellationToken = default)
    {
        var query = context.Users.AsNoTracking();
        if (request.UnassignedToProjectId is Guid projectId)
            query = query.Where(u => !context.ProjectMembers.Any(m => m.ProjectId == projectId && m.UserId == u.Id));
        if (request.Search.Length > 0)
        {
            var term = request.Search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var pattern = $"%{term}%";
            var owner = nameof(UserRole.Owner).Contains(request.Search, StringComparison.OrdinalIgnoreCase);
            var manager = nameof(UserRole.ProjectManager).Contains(request.Search, StringComparison.OrdinalIgnoreCase) || "Project Manager".Contains(request.Search, StringComparison.OrdinalIgnoreCase);
            var member = nameof(UserRole.User).Contains(request.Search, StringComparison.OrdinalIgnoreCase);
            // A complete status label wins over a substring match ("Active" is part of "Inactive").
            var active = "Active".Contains(request.Search, StringComparison.OrdinalIgnoreCase);
            var inactive = !request.Search.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
                "Inactive".Contains(request.Search, StringComparison.OrdinalIgnoreCase);
            if (request.UnassignedToProjectId.HasValue)
                query = query.Where(u => EF.Functions.ILike(u.DisplayName, pattern, "\\") || EF.Functions.ILike(u.Email, pattern, "\\"));
            else
                query = query.Where(u => EF.Functions.ILike(u.DisplayName, pattern, "\\") || EF.Functions.ILike(u.Email, pattern, "\\") ||
                (owner && u.Role == UserRole.Owner) || (member && u.Role == UserRole.User) || (manager && u.Role == UserRole.ProjectManager) ||
                (active && u.IsActive) || (inactive && !u.IsActive));
        }

        var sorted = (request.Sort, request.Descending) switch
        {
            (UserSort.Email, false) => query.OrderBy(u => u.Email.ToLower()),
            (UserSort.Email, true) => query.OrderByDescending(u => u.Email.ToLower()),
            (UserSort.Role, false) => query.OrderBy(u => u.Role),
            (UserSort.Role, true) => query.OrderByDescending(u => u.Role),
            (UserSort.Status, false) => query.OrderByDescending(u => u.IsActive),
            (UserSort.Status, true) => query.OrderBy(u => u.IsActive),
            (_, true) => query.OrderByDescending(u => u.DisplayName.ToLower()),
            _ => query.OrderBy(u => u.DisplayName.ToLower())
        };
        var ordered = sorted.ThenBy(u => u.Id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Page);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.PageSize);
        var requestedOffset = (long)(request.Page - 1) * request.PageSize;
        var futureTotal = query.DeferredCount().FutureValue();
        var futureRows = ordered.Skip((int)Math.Min(requestedOffset, int.MaxValue)).Take(request.PageSize).Future();
        var rows = await futureRows.ToListAsync(cancellationToken);
        var page = new PageInfo(request.Page, request.PageSize, futureTotal.Value);
        // Preserve last-page clamping when the requested page no longer exists.
        if (page.Page != request.Page && page.Total > 0)
            rows = await ordered.Skip(page.Offset).Take(page.PageSize).ToListAsync(cancellationToken);
        return new(rows, page);
    }

    public Task<User?> GetByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(googleSubject);
        return SingleOrDefaultAsync(user => user.GoogleSubject == googleSubject, cancellationToken);
    }
}