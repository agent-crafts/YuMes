using Microsoft.Extensions.Logging.Abstractions;
using YuMes.Agentic.Core;
using YuMes.Application.Conversations.Commands;
using YuMes.Application.Tests.Agents;
using YuMes.Application.Tools;
using YuMes.Application.Conversations.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.Conversations;

/// <summary>
/// In-memory project, membership, agent and conversation state. Authorization is evaluated from this live state on
/// every call, like the real repositories, so tests can revoke access after a conversation exists.
/// </summary>
internal sealed class ConversationWorld
{
    private readonly Dictionary<Guid, User> users = [];
    private readonly HashSet<(Guid ProjectId, Guid UserId)> members = [];
    private readonly List<ProjectAgent> assignments = [];

    private readonly Project project = Project.Create($"Project {Guid.NewGuid():N}");
    private readonly Dictionary<Guid, Agent> catalog = [];

    public ConversationWorld()
    {
        ProjectId = project.Id;
        Context = new WorldContext { ProjectId = ProjectId };
    }

    public Guid ProjectId { get; }
    public ScriptedRuntime Runtime { get; } = new();
    public Dictionary<Guid, Guid> ActiveTurns { get; } = [];
    public bool FailNextSave { get; set; }
    public bool LoseClaimBeforePersist { get; set; }
    public bool CanManageProject { get; set; } = true;
    public WorldContext Context { get; }
    public List<Conversation> Stored { get; } = [];
    private readonly Dictionary<Guid, List<ConversationMessage>> committedMessages = [];
    private readonly List<ConversationMessage> stagedMessages = [];
    public int Commits { get; private set; }
    public List<CancellationToken> ObservedTokens { get; } = [];
    public List<int> RecentReads { get; } = [];
    public IReadOnlyList<ConversationSummary>? SummaryOverride { get; set; }

    /// <summary>Committed messages of one conversation, oldest first.</summary>
    public IReadOnlyList<ConversationMessage> HistoryOf(Guid conversationId) =>
        committedMessages.TryGetValue(conversationId, out var messages) ? messages.AsReadOnly() : [];

    /// <summary>Stores a message directly, as if an earlier turn had committed it.</summary>
    public void Seed(Guid conversationId, ConversationMessageRole role, string content)
    {
        var history = committedMessages.TryGetValue(conversationId, out var existing)
            ? existing
            : committedMessages[conversationId] = [];
        history.Add(ConversationMessage.Create(conversationId, history.Count + 1, role, content));
    }

    /// <summary>Seeds a complete turn: one user message followed by its assistant reply.</summary>
    public void SeedTurn(Guid conversationId, string user, string assistant)
    {
        Seed(conversationId, ConversationMessageRole.User, user);
        Seed(conversationId, ConversationMessageRole.Assistant, assistant);
    }

    public User AddUser() => Register(User.CreateMember(NewSubject(), NewEmail()));

    public User AddOwner() => Register(User.CreateOwner(NewSubject(), NewEmail()));

    public User AddMember()
    {
        var user = AddUser();
        members.Add((ProjectId, user.Id));
        return user;
    }

    public void RemoveMember(User user) => members.Remove((ProjectId, user.Id));

    public Guid AddProject(User member)
    {
        var projectId = Guid.NewGuid();
        members.Add((projectId, member.Id));
        return projectId;
    }

    public User? Caller { get; private set; }

    public void SignIn(User user)
    {
        Caller = user;
        Context.UserId = user.Id;
    }

    public Agent AddAgent(bool initializeVersion = true) => AddAgent(ProjectId, null, initializeVersion);

    public Agent AddAgent(Guid projectId, Agent existing) => AddAgent(projectId, existing, true);

    public ProjectAgent Assignment(Agent agent) =>
        assignments.Single(a => a.ProjectId == ProjectId && a.AgentId == agent.Id);

    public ProjectAgentVersion ActiveVersion(Agent agent) =>
        Assignment(agent).Versions.Single(v => v.Status == AgentVersionStatus.Active);

    public Task<CreateConversationResult> Create(Guid agentId, CancellationToken token = default) =>
        Create(agentId, ProjectId, token);

    public async Task<CreateConversationResult> Create(
        Guid agentId,
        Guid? expectedProjectId,
        CancellationToken token = default) =>
        await new CreateConversationHandler(
                new WorldConversations(this),
                new WorldProjectAgents(this),
                new WorldUnitOfWork(this),
                Context,
                CreateProjectManagementAccess())
            .Handle(new CreateConversationCommand(agentId, expectedProjectId), token);

    public Task<UpgradeConversationResult> Upgrade(
        Guid agentId,
        Guid sourceConversationId,
        CancellationToken token = default) =>
        Upgrade(agentId, sourceConversationId, ProjectId, token);

    public async Task<UpgradeConversationResult> Upgrade(
        Guid agentId,
        Guid sourceConversationId,
        Guid? expectedProjectId,
        CancellationToken token = default) =>
        await new UpgradeConversationHandler(
                new WorldConversations(this),
                new WorldProjectAgents(this),
                new WorldUnitOfWork(this),
                Context,
                CreateProjectManagementAccess())
            .Handle(
                new UpgradeConversationCommand(agentId, sourceConversationId, expectedProjectId),
                token);

    public Task<RunConversationTurnResult> RunTurn(
        Guid agentId,
        Guid conversationId,
        string? prompt,
        CancellationToken token = default) =>
        RunTurn(agentId, conversationId, prompt, ProjectId, token);

    public async Task<RunConversationTurnResult> RunTurn(
        Guid agentId,
        Guid conversationId,
        string? prompt,
        Guid? expectedProjectId,
        CancellationToken token = default) =>
        await CreateRunConversationTurnHandler().Handle(
            new RunConversationTurnCommand(agentId, conversationId, prompt, expectedProjectId),
            token);

    private RunConversationTurnHandler CreateRunConversationTurnHandler()
    {
        var users = CreateUserRepository();
        var projects = CreateProjectRepository();

        return new RunConversationTurnHandler(
            new WorldConversations(this),
            new WorldProjectAgents(this),
            TestProxy<YuMes.Domain.Repositories.IAgentRepository>.Create((method, args) =>
                method.Name == "GetByIdAsync"
                    ? Task.FromResult<Agent?>(catalog.GetValueOrDefault((Guid)args![0]!))
                    : throw new NotSupportedException(method.Name)),
            users,
            projects,
            new AuthorizedToolProvider(
                TestProxy<IToolRepository>.Create((method, args) =>
                    method.Name == "ListAuthorizedAsync"
                        ? Task.FromResult<IReadOnlyList<AuthorizedTool>>([])
                        : throw new NotSupportedException(method.Name)),
                [],
                NullLogger<AuthorizedToolProvider>.Instance),
            Runtime,
            new WorldUnitOfWork(this),
            Context,
            new ProjectManagementAccess(Context, projects, users));
    }

    private ProjectManagementAccess CreateProjectManagementAccess()
    {
        var users = CreateUserRepository();
        var projects = CreateProjectRepository();
        return new ProjectManagementAccess(Context, projects, users);
    }

    private IUserRepository CreateUserRepository() =>
        TestProxy<IUserRepository>.Create((method, args) =>
            method.Name == "GetByIdAsync"
                ? Task.FromResult<User?>(users.GetValueOrDefault((Guid)args![0]!))
                : throw new NotSupportedException(method.Name));

    private IProjectRepository CreateProjectRepository() =>
        TestProxy<IProjectRepository>.Create((method, args) => method.Name switch
        {
            "GetByIdAsync" => Task.FromResult<Project?>((Guid)args![0]! == ProjectId ? project : null),
            "IsAssignedAsync" => Task.FromResult(members.Contains(((Guid)args![0]!, (Guid)args![1]!))),
            "IsManagerAsync" => Task.FromResult(CanManageProject),
            _ => throw new NotSupportedException(method.Name)
        });

    public async Task<GetConversationResult> Get(
        Guid agentId,
        Guid conversationId,
        CancellationToken token = default,
        int? beforeSequence = null) =>
        await new GetConversationHandler(new WorldConversations(this), new WorldProjectAgents(this), Context)
            .Handle(new GetConversationQuery(agentId, conversationId, beforeSequence), token);

    public async Task<GetConversationHistoryResult> History(
        Guid agentId,
        Guid conversationId,
        CancellationToken token = default) =>
        await new GetConversationHistoryHandler(new WorldConversations(this), new WorldProjectAgents(this), Context)
            .Handle(new GetConversationHistoryQuery(agentId, conversationId), token);

    public async Task<ListConversationsResult> List(
        Guid agentId,
        int skip = 0,
        int take = 20,
        CancellationToken token = default) =>
        await new ListConversationsHandler(new WorldConversations(this), new WorldProjectAgents(this), Context)
            .Handle(new ListConversationsQuery(agentId, skip, take), token);

    private static string NewSubject() => $"subject-{Guid.NewGuid():N}";

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.test";

    private User Register(User user)
    {
        users[user.Id] = user;
        return user;
    }

    private Agent AddAgent(Guid projectId, Agent? existing, bool initializeVersion)
    {
        var agent = existing ?? Agent.Create($"Agent {Guid.NewGuid():N}", null, Guid.NewGuid());
        var source = agent.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);

        if (source is null)
        {
            source = agent.AddDraft("Base instructions", "model", 0.2m);
            agent.Activate(source);
        }

        var assignment = ProjectAgent.Create(projectId, agent.Id);

        if (initializeVersion)
        {
            assignment.InitializeVersion(source);
        }

        assignment.Enable();
        assignments.Add(assignment);
        catalog[agent.Id] = agent;
        return agent;
    }

    internal sealed class WorldContext : IApplicationContext
    {
        public Guid? UserId { get; set; }
        public Guid? ProjectId { get; set; }
    }

    private sealed class WorldProjectAgents(ConversationWorld world) : IProjectAgentRepository
    {
        public Task<bool> IsEnabledForUserAsync(Guid projectId, Guid agentId, Guid userId, CancellationToken token)
        {
            world.ObservedTokens.Add(token);
            var assignment = world.assignments.SingleOrDefault(a => a.ProjectId == projectId && a.AgentId == agentId);
            var allowed = assignment is { Status: AgentStatus.Active }
                && world.users.TryGetValue(userId, out var user)
                && user.IsActive
                && (user.Role == UserRole.Owner || world.members.Contains((projectId, userId)));
            return Task.FromResult(allowed);
        }

        public Task<ProjectAgent?> GetTrackedAsync(Guid projectId, Guid agentId, CancellationToken token)
        {
            world.ObservedTokens.Add(token);
            return Task.FromResult(
                world.assignments.SingleOrDefault(a => a.ProjectId == projectId && a.AgentId == agentId));
        }

        public Task<IReadOnlyDictionary<Guid, AgentStatus>> ListStatusesAsync(
            Guid projectId,
            CancellationToken token) =>
            throw new NotSupportedException();

        public Task<AgentStatus> GetStatusAsync(Guid projectId, Guid agentId, CancellationToken token) =>
            throw new NotSupportedException();

        public void Add(ProjectAgent agent) => throw new NotSupportedException();
    }

    private sealed class WorldConversations(ConversationWorld world) : IConversationRepository
    {
        public void Add(Conversation conversation) => world.Stored.Add(conversation);

        public Task<ConversationTurnClaim> TryBeginTurnAsync(
            Guid ownerUserId,
            Guid conversationId,
            TimeSpan lease,
            CancellationToken token)
        {
            world.ObservedTokens.Add(token);

            if (!world.Stored.Any(c => c.Id == conversationId && c.OwnerUserId == ownerUserId))
            {
                return Task.FromResult(new ConversationTurnClaim(ConversationTurnClaimStatus.NotFound));
            }

            if (world.ActiveTurns.ContainsKey(conversationId))
            {
                return Task.FromResult(new ConversationTurnClaim(ConversationTurnClaimStatus.Busy));
            }

            var turnId = Guid.NewGuid();
            world.ActiveTurns[conversationId] = turnId;
            return Task.FromResult(new ConversationTurnClaim(ConversationTurnClaimStatus.Claimed, turnId));
        }

        public Task EndTurnAsync(Guid conversationId, Guid turnId, CancellationToken token)
        {
            if (world.ActiveTurns.TryGetValue(conversationId, out var held) && held == turnId)
            {
                world.ActiveTurns.Remove(conversationId);
            }

            return Task.CompletedTask;
        }

        public Task<Conversation?> GetByIdAsync(Guid ownerUserId, Guid conversationId, CancellationToken token)
        {
            world.ObservedTokens.Add(token);
            return Task.FromResult(
                world.Stored.SingleOrDefault(c => c.Id == conversationId && c.OwnerUserId == ownerUserId));
        }

        public Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(
            Guid ownerUserId,
            Guid conversationId,
            int? beforeSequence,
            int take,
            CancellationToken token)
        {
            world.ObservedTokens.Add(token);
            world.RecentReads.Add(take);
            var owned = world.Stored.Any(c => c.Id == conversationId && c.OwnerUserId == ownerUserId);
            IReadOnlyList<ConversationMessage> page = owned
                ? world.HistoryOf(conversationId)
                    .Where(m => beforeSequence is not { } cursor || m.Sequence < cursor)
                    .OrderByDescending(m => m.Sequence)
                    .Take(take)
                    .Reverse()
                    .ToList()
                : [];
            return Task.FromResult(page);
        }

        public Task<ConversationAppendStatus> AppendTurnAsync(
            Guid ownerUserId,
            Guid conversationId,
            Guid turnId,
            DateTimeOffset? expectedUpdatedAtUtc,
            string userContent,
            string assistantContent,
            CancellationToken token)
        {
            world.ObservedTokens.Add(token);

            if (!world.Stored.Any(c => c.Id == conversationId && c.OwnerUserId == ownerUserId))
            {
                return Task.FromResult(ConversationAppendStatus.NotFound);
            }

            var claimHeld = !world.LoseClaimBeforePersist
                && world.ActiveTurns.TryGetValue(conversationId, out var held)
                && held == turnId;

            if (!claimHeld)
            {
                return Task.FromResult(ConversationAppendStatus.Conflict);
            }

            // Sequences continue from what is committed or already staged in this unit of work.
            var last = world.HistoryOf(conversationId).Count
                + world.stagedMessages.Count(m => m.ConversationId == conversationId);
            world.stagedMessages.Add(
                ConversationMessage.Create(conversationId, last + 1, ConversationMessageRole.User, userContent));
            world.stagedMessages.Add(
                ConversationMessage.Create(conversationId, last + 2, ConversationMessageRole.Assistant, assistantContent));
            return Task.FromResult(ConversationAppendStatus.Appended);
        }

        public Task<IReadOnlyList<ConversationSummary>> ListByOwnerAsync(
            Guid ownerUserId,
            int skip,
            int take,
            CancellationToken token) =>
            Task.FromResult<IReadOnlyList<ConversationSummary>>(
                Summaries(world.Stored.Where(c => c.OwnerUserId == ownerUserId), skip, take));

        public Task<IReadOnlyList<ConversationSummary>> ListByProjectAgentAsync(
            Guid ownerUserId,
            Guid projectAgentId,
            int skip,
            int take,
            CancellationToken token)
        {
            world.ObservedTokens.Add(token);
            if (world.SummaryOverride is not null)
            {
                return Task.FromResult(world.SummaryOverride);
            }

            var versionIds = world.assignments
                .Where(a => a.Id == projectAgentId)
                .SelectMany(a => a.Versions)
                .Select(v => v.Id)
                .ToHashSet();
            var matching = world.Stored
                .Where(c => c.OwnerUserId == ownerUserId && versionIds.Contains(c.ProjectAgentVersionId));

            return Task.FromResult<IReadOnlyList<ConversationSummary>>(Summaries(matching, skip, take));
        }

        private List<ConversationSummary> Summaries(
            IEnumerable<Conversation> conversations,
            int skip,
            int take) =>
            conversations
                .OrderByDescending(c => c.CreatedAtUtc)
                .Skip(skip)
                .Take(take)
                .Select(c => new ConversationSummary(
                    c.Id,
                    c.ProjectAgentVersionId,
                    world.HistoryOf(c.Id).Count,
                    c.CreatedAtUtc,
                    c.UpdatedAtUtc))
                .ToList();
    }

    private sealed class WorldUnitOfWork(ConversationWorld world) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken token = default)
        {
            if (world.FailNextSave)
            {
                world.FailNextSave = false;
                throw new SaveConflictException();
            }

            foreach (var message in world.stagedMessages)
            {
                world.Seed(message.ConversationId, message.Role, message.Content);
            }

            world.stagedMessages.Clear();
            world.Commits++;
            return Task.FromResult(1);
        }

        public async Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            Func<TResult, bool> succeeded,
            Func<PersistenceFailure, TResult> onFailure,
            CancellationToken token = default)
        {
            var staged = world.Stored.Count;
            TResult result;

            try
            {
                result = await operation(token);
            }
            catch (SaveConflictException)
            {
                world.Stored.RemoveRange(staged, world.Stored.Count - staged);
                world.stagedMessages.Clear();
                return onFailure(PersistenceFailure.Conflict);
            }

            if (!succeeded(result))
            {
                world.Stored.RemoveRange(staged, world.Stored.Count - staged);
                world.stagedMessages.Clear();
            }

            return result;
        }
    }

    internal sealed class SaveConflictException : Exception;
}

/// <summary>Runtime double whose behavior each test scripts.</summary>
internal sealed class ScriptedRuntime : IAgentRunner
{
    public List<AgentRunRequest> Requests { get; } = [];
    public Func<AgentRunRequest, CancellationToken, Task<string>> OnRun { get; set; } =
        (_, _) => Task.FromResult("assistant reply");

    public async Task<AgentRunResponse> RunAsync(AgentRunRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return new AgentRunResponse(await OnRun(request, cancellationToken));
    }

    public Task<AgentRunResponse<T>> RunAsync<T>(
        AgentRunRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
