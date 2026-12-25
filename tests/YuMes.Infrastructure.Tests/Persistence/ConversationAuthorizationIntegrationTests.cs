using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Application.Conversations.Commands;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

/// <summary>Runs the conversation use cases against the real repositories and live project access state.</summary>
public class ConversationAuthorizationIntegrationTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [PostgresFact]
    public async Task Revoked_membership_or_a_disabled_agent_denies_access_to_stored_conversations()
    {
        var setup = await SeedAsync();
        var token = CancellationToken.None;

        await using var scope = database.Services.CreateAsyncScope();
        var context = new TestApplicationContext(setup.MemberId, setup.ProjectId);
        var created = await Create(scope, context, setup.AgentId, token);
        Assert.Equal(ConversationStatus.Succeeded, created.Status);
        var id = created.ConversationId!.Value;
        Assert.Equal(ConversationStatus.Succeeded, (await Get(scope, context, setup.AgentId, id, token)).Status);
        Assert.Single((await List(scope, context, setup.AgentId, token)).Items);

        await RevokeMembershipAsync(setup);

        await using var afterRevocation = database.Services.CreateAsyncScope();
        var revokedGet = await Get(afterRevocation, context, setup.AgentId, id, token);
        var revokedList = await List(afterRevocation, context, setup.AgentId, token);
        var revokedCreate = await Create(afterRevocation, context, setup.AgentId, token);
        Assert.Equal(ConversationStatus.NotFound, revokedGet.Status);
        Assert.Empty(revokedList.Items);
        Assert.Equal(ConversationStatus.ProjectChanged, revokedCreate.Status);

        await RestoreMembershipAndDisableAgentAsync(setup);

        await using var afterDisable = database.Services.CreateAsyncScope();
        var disabledGet = await Get(afterDisable, context, setup.AgentId, id, token);
        var disabledList = await List(afterDisable, context, setup.AgentId, token);
        Assert.Equal(ConversationStatus.NotFound, disabledGet.Status);
        Assert.Equal(ConversationStatus.NotFound, disabledList.Status);
    }

    [PostgresFact]
    public async Task User_authorization_reads_current_state_even_when_a_stale_entity_is_tracked()
    {
        var setup = await SeedAsync();
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var tracked = await context.Users.SingleAsync(user => user.Id == setup.MemberId);
        Assert.True(tracked.IsActive);

        await using (var updateScope = database.Services.CreateAsyncScope())
        {
            var update = updateScope.ServiceProvider.GetRequiredService<YuMesDbContext>();
            await update.Users.Where(user => user.Id == setup.MemberId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.IsActive, false));
        }

        var current = await users.GetByIdAsync(setup.MemberId);
        Assert.NotNull(current);
        Assert.False(current.IsActive);
        Assert.True(tracked.IsActive);
    }

    [PostgresFact]
    public async Task Another_member_cannot_read_or_list_the_owners_conversation()
    {
        var setup = await SeedAsync();
        var token = CancellationToken.None;
        var otherMember = await AddMemberAsync(setup.ProjectId);

        await using var scope = database.Services.CreateAsyncScope();
        var ownerContext = new TestApplicationContext(setup.MemberId, setup.ProjectId);
        var otherContext = new TestApplicationContext(otherMember, setup.ProjectId);
        var id = (await Create(scope, ownerContext, setup.AgentId, token)).ConversationId!.Value;

        Assert.Equal(ConversationStatus.NotFound, (await Get(scope, otherContext, setup.AgentId, id, token)).Status);
        Assert.Empty((await List(scope, otherContext, setup.AgentId, token)).Items);
        Assert.Single((await List(scope, ownerContext, setup.AgentId, token)).Items);
    }

    [PostgresFact]
    public async Task History_uses_the_most_recent_turns_and_keeps_all_stored_messages()
    {
        var setup = await SeedAsync();
        var token = CancellationToken.None;
        var context = new TestApplicationContext(setup.MemberId, setup.ProjectId);
        Guid conversationId;

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var id = (await Create(scope, context, setup.AgentId, token)).ConversationId!.Value;
            var seeding = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();

            for (var turn = 1; turn <= 25; turn++)
            {
                seeding.ConversationMessages.Add(ConversationMessage.Create(
                    id,
                    turn * 2 - 1,
                    ConversationMessageRole.User,
                    $"question {turn}"));
                seeding.ConversationMessages.Add(ConversationMessage.Create(
                    id,
                    turn * 2,
                    ConversationMessageRole.Assistant,
                    $"answer {turn}"));
            }

            await seeding.SaveChangesAsync(token);
            conversationId = id;
        }

        await using var readScope = database.Services.CreateAsyncScope();
        var history = await new GetConversationHistoryHandler(
            readScope.ServiceProvider.GetRequiredService<IConversationRepository>(),
            readScope.ServiceProvider.GetRequiredService<IProjectAgentRepository>(),
            context).Handle(new GetConversationHistoryQuery(setup.AgentId, conversationId), token);
        var stored = await Get(readScope, context, setup.AgentId, conversationId, token);

        Assert.Equal(ConversationStatus.Succeeded, history.Status);
        Assert.Equal(20, history.History.Count);
        Assert.Equal("question 6", history.History[0].User);
        Assert.Equal("answer 25", history.History[^1].Assistant);
        Assert.Equal(50, stored.Conversation!.Messages.Count);
    }

    private static ValueTask<CreateConversationResult> Create(
        AsyncServiceScope scope,
        IApplicationContext context,
        Guid agentId,
        CancellationToken token) =>
        new CreateConversationHandler(
            scope.ServiceProvider.GetRequiredService<IConversationRepository>(),
            scope.ServiceProvider.GetRequiredService<IProjectAgentRepository>(),
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
            context,
            new YuMes.Application.Projects.Helpers.ProjectManagementAccess(
                context,
                scope.ServiceProvider.GetRequiredService<IProjectRepository>(),
                scope.ServiceProvider.GetRequiredService<IUserRepository>()))
            .Handle(new CreateConversationCommand(agentId, context.ProjectId), token);

    private static ValueTask<GetConversationResult> Get(
        AsyncServiceScope scope,
        IApplicationContext context,
        Guid agentId,
        Guid conversationId,
        CancellationToken token) =>
        new GetConversationHandler(
            scope.ServiceProvider.GetRequiredService<IConversationRepository>(),
            scope.ServiceProvider.GetRequiredService<IProjectAgentRepository>(),
            context).Handle(new GetConversationQuery(agentId, conversationId), token);

    private static ValueTask<ListConversationsResult> List(
        AsyncServiceScope scope,
        IApplicationContext context,
        Guid agentId,
        CancellationToken token) =>
        new ListConversationsHandler(
            scope.ServiceProvider.GetRequiredService<IConversationRepository>(),
            scope.ServiceProvider.GetRequiredService<IProjectAgentRepository>(),
            context).Handle(new ListConversationsQuery(agentId), token);

    private Task<ConversationSeed> SeedAsync() => ConversationSeeding.SeedAsync(database);

    private Task<Guid> AddMemberAsync(Guid projectId) => ConversationSeeding.AddMemberAsync(database, projectId);

    private async Task RevokeMembershipAsync(ConversationSeed setup)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        await context.ProjectMembers
            .Where(m => m.ProjectId == setup.ProjectId && m.UserId == setup.MemberId)
            .ExecuteDeleteAsync();
    }

    private async Task RestoreMembershipAndDisableAgentAsync(ConversationSeed setup)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        context.ProjectMembers.Add(ProjectMember.Create(setup.ProjectId, setup.MemberId));
        var projectAgent = await context.ProjectAgents.SingleAsync(p => p.Id == setup.ProjectAgentId);
        projectAgent.Disable();
        await context.SaveChangesAsync();
    }
}
