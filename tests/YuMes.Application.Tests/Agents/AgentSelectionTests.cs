using System.Linq.Expressions;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Agents.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Agents;

public sealed class AgentSelectionTests
{
    [Fact]
    public async Task Draft_query_resolves_defaults_and_copy_source_without_editing_published_versions()
    {
        var agent = Agent.Create("Agent", AgentRole.SoftwareEngineer, null);
        var published = agent.AddDraft("Published instructions", "published-model", 0.35m);
        agent.Activate(published);
        var draft = agent.AddDraft("Draft instructions", "draft-model", 0.25m);
        var handler = new GetAgentDraftHandler(new Repository(agent), new Config());

        var empty = await handler.Handle(new(agent.Id, null, null), default);
        Assert.Equal(AgentSelectionStatus.Found, empty.Status);
        Assert.Equal("default-model", empty.Model);
        Assert.Equal(AgentVersion.DefaultTemperature, empty.Temperature);

        var copy = await handler.Handle(new(agent.Id, null, published.Id), default);
        Assert.Equal(AgentSelectionStatus.Found, copy.Status);
        Assert.Equal(published.Id, copy.Source!.Id);
        Assert.Equal(published.Instructions, copy.Instructions);
        Assert.Equal(published.Model, copy.Model);
        Assert.Equal(published.Temperature, copy.Temperature);

        var edit = await handler.Handle(new(agent.Id, draft.Id, null), default);
        Assert.Equal(AgentSelectionStatus.Found, edit.Status);
        Assert.Equal(draft.Instructions, edit.Instructions);
        Assert.Null(edit.Source);
        Assert.Equal(AgentSelectionStatus.InvalidTransition,
            (await handler.Handle(new(agent.Id, published.Id, null), default)).Status);
        Assert.Equal(AgentSelectionStatus.InvalidSelection,
            (await handler.Handle(new(agent.Id, draft.Id, published.Id), default)).Status);
        Assert.Equal(AgentSelectionStatus.NotFound,
            (await handler.Handle(new(agent.Id, null, Guid.NewGuid()), default)).Status);
        Assert.Equal(AgentSelectionStatus.Found,
            (await handler.Handle(new(agent.Id, null, Guid.NewGuid(), Redisplay: true), default)).Status);
        Assert.Equal(AgentSelectionStatus.NotFound,
            (await handler.Handle(new(Guid.NewGuid(), null, null), default)).Status);
    }

    [Fact]
    public async Task Confirmation_query_checks_version_membership_and_activation_rules()
    {
        var agent = Agent.Create("Agent", AgentRole.SoftwareEngineer, null);
        var published = agent.AddDraft("Published instructions", "published-model", 0.2m);
        agent.Activate(published);
        var draft = agent.AddDraft("Draft instructions", "draft-model", 0.2m);
        var handler = new GetAgentConfirmationHandler(new Repository(agent));

        Assert.Equal(AgentSelectionStatus.Found, (await handler.Handle(new(agent.Id), default)).Status);
        var activation = await handler.Handle(new(agent.Id, draft.Id), default);
        Assert.Equal(AgentSelectionStatus.Found, activation.Status);
        Assert.Equal(draft.Id, activation.Version!.Id);
        Assert.Equal(AgentSelectionStatus.InvalidTransition,
            (await handler.Handle(new(agent.Id, published.Id), default)).Status);
        Assert.Equal(AgentSelectionStatus.NotFound,
            (await handler.Handle(new(agent.Id, Guid.NewGuid()), default)).Status);

        agent.Update(agent.Name, agent.Role, null, AgentStatus.Disabled);
        Assert.Equal(AgentSelectionStatus.InvalidTransition,
            (await handler.Handle(new(agent.Id, draft.Id), default)).Status);
    }

    private sealed class Config : IConfigService
    {
        public string? DefaultModel => "default-model";
    }

    private sealed class Repository(Agent agent) : IAgentRepository
    {
        public Task<Agent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Agent?>(agent.Id == id ? agent : null);
        public Task<bool> ExistAllAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<bool> ArchiveActiveVersionAsync(AgentVersion? previous, CancellationToken token) => throw new NotSupportedException();
        public Task<Agent?> SingleOrDefaultAsync(Expression<Func<Agent, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Agent>> ListAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Agent entity) => throw new NotSupportedException();
        public void Update(Agent entity) => throw new NotSupportedException();
        public void Remove(Agent entity) => throw new NotSupportedException();
    }
}
