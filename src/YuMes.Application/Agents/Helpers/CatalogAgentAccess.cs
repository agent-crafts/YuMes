using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Helpers;

internal static class CatalogAgentAccess
{
    internal static async Task<bool> IsOwnerAsync(
        IApplicationContext context,
        IUserRepository users,
        CancellationToken token) =>
        context.UserId is Guid userId &&
        await users.GetByIdAsync(userId, token) is { IsActive: true, Role: UserRole.Owner };
}
