using Mediator;
using System.Reflection;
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
        var agent = Agent.Create("Agent", AgentRole.SoftwareEngineer, null, Guid.NewGuid());
        var published = agent.AddDraft("Published instructions", "published-model", 0.35m);
        agent.Activate(published);
        var draft = agent.AddDraft("Draft instructions", "draft-model", 0.25m);
        var handler = new GetAgentDraftHandler(CreateSender(agent), new Config());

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
        var agent = Agent.Create("Agent", AgentRole.SoftwareEngineer, null, Guid.NewGuid());
        var published = agent.AddDraft("Published instructions", "published-model", 0.2m);
        agent.Activate(published);
        var draft = agent.AddDraft("Draft instructions", "draft-model", 0.2m);
        var handler = new GetAgentConfirmationHandler(CreateSender(agent));

        Assert.Equal(AgentSelectionStatus.Found, (await handler.Handle(new(agent.Id), default)).Status);
        var activation = await handler.Handle(new(agent.Id, draft.Id), default);
        Assert.Equal(AgentSelectionStatus.Found, activation.Status);
        Assert.Equal(draft.Id, activation.Version!.Id);
        Assert.Equal(AgentSelectionStatus.InvalidTransition,
            (await handler.Handle(new(agent.Id, published.Id), default)).Status);
        Assert.Equal(AgentSelectionStatus.NotFound,
            (await handler.Handle(new(agent.Id, Guid.NewGuid()), default)).Status);

        // No project assignment does not prevent publishing a catalog version.
        Assert.Equal(AgentSelectionStatus.Found,
            (await handler.Handle(new(agent.Id, draft.Id), default)).Status);
        agent.SoftDelete();
        Assert.Equal(AgentSelectionStatus.NotFound,
            (await handler.Handle(new(agent.Id, draft.Id), default)).Status);
    }

    [Fact]
    public async Task Agent_details_include_department_name()
    {
        var agent = Agent.Create("Agent", AgentRole.SoftwareEngineer, null, Guid.NewGuid());
        var handler = new GetAgentHandler(new Repository(agent), null!, null!, new Context(), new DepartmentRepository());
        var result = await handler.Handle(new(agent.Id), default);
        Assert.Equal(agent.DepartmentId, result!.DepartmentId);
        Assert.Equal("Engineering", result.DepartmentName);
    }

    private static ISender CreateSender(Agent agent)
    {
        var sender = DispatchProxy.Create<ISender, AgentQuerySender>();
        ((AgentQuerySender)(object)sender).Handler = new GetAgentHandler(new Repository(agent), null!, null!, new Context(), new DepartmentRepository());
        return sender;
    }

    public class AgentQuerySender : DispatchProxy
    {
        public GetAgentHandler Handler { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (args is [GetAgentQuery query, CancellationToken token])
                return Handler.Handle(query, token);
            throw new NotSupportedException(targetMethod?.Name);
        }
    }

    private sealed class Context : IApplicationContext { public Guid? UserId => null; }

    private sealed class Config : IConfigService
    {
        public string? DefaultModel => "default-model";
    }

    private sealed class DepartmentRepository : IDepartmentRepository
    {
        public Task<DepartmentProfile?> GetProfileAsync(Guid id, CancellationToken token) => throw new NotSupportedException();
        public Task<IReadOnlyList<DepartmentSummary>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<DepartmentSaveResult> CreateAsync(Department department, CancellationToken token) => throw new NotSupportedException();
        public Task<DepartmentSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token) => throw new NotSupportedException();
        public Task<DepartmentSaveResult> DeleteAsync(Guid id, CancellationToken token) => throw new NotSupportedException();
        public Task<Department?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Department?>(Department.Create("Engineering", null));
        public Task<Department?> SingleOrDefaultAsync(Expression<Func<Department, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Department>> ListAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Add(Department entity) => throw new NotSupportedException();
        public void Update(Department entity) => throw new NotSupportedException();
        public void Remove(Department entity) => throw new NotSupportedException();
    }

    private sealed class Repository(Agent agent) : IAgentRepository
    {
        public Task<Agent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Agent?>(agent.Id == id && agent.IsActive ? agent : null);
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
