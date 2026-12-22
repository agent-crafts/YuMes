# Day 04 — Practice: Atlas repository intelligence

[Theory](README.md) · [Progress tracker](../../outline.md)

**Status:** Offline lab merged; Native/Public MCP implementation authored in draft PR #31; final verification pending

## Summary

Understand how tools connect an agent to external systems and how the runtime controls access.

## Business story

Illustrative business scenario: Atlas is asked to design a solution for GitHub issue #11. Today, an engineer must copy the issue and relevant code into the conversation. The target is for Atlas to retrieve that evidence itself, without permission to change the repository.

## Purpose of the day

Understand how tools connect an agent to external systems and how the runtime controls access. The business value is a more reliable, evidence-driven engineering workflow.

## Business problem

Analyze a real GitHub issue and repository context without manual copying.

## Implementation and investigation steps

1. Run native function lab.
2. Discover actual GitHub read tool contracts.
3. Decide REST/native or MCP integration.
4. Authorize repository reads.
5. Invoke from playground.
6. Verify evidence.

## Acceptance criteria

- Atlas reads issue #11 and relevant files.
- Denies writes and unauthorized repositories.
- Reports failures accurately.

## Verification and evidence



## Existing code and execution

[NativeFunctionLab.cs](../../../../samples/YuMes.Agentic.Console/NativeFunctionLab.cs) and [Program.cs](../../../../samples/YuMes.Agentic.Console/Program.cs) were merged in [PR #15](https://github.com/agent-crafts/YuMes/pull/15). [CI run #7](https://github.com/agent-crafts/YuMes/actions/runs/47656706983) passed build and automated tests before merge; direct lab execution remains unverified.

```bash
dotnet run --project samples/YuMes.Agentic.Console -- --lab-01
```

Expected: function metadata and JSON schema, zero calls after creation, result 42, one call after invocation. Capture actual output before marking verified.

## Target business case

[Issue #11](https://github.com/agent-crafts/YuMes/issues/11) is a closed historical CI issue suitable for read-only analysis. The target Atlas prompt is: Read issue #11, inspect relevant repository files and propose an implementation architecture grounded in evidence. No GitHub connection or tool permissions have been approved for this implementation yet. Test denied writes, missing issues, unavailable service and untrusted issue content. Do not invent tool execution results.


## Lab 02 — Agent Team Planning

**Status:** Team-list capability implemented in PR #31; live verification pending. The incremental notes below are historical design milestones, not current runtime policy.

An engineering manager asks Atlas to recommend a work plan using the actual agents configured in YuMes. Native functions expose existing application capabilities; GitHub MCP integration will follow separately.

### Incremental delivery

- [ ] Register native capabilities without exposing AI framework types to the Application layer.
- [ ] Resolve and bind only authorized tools for a run.
- [ ] Expose a minimal engineering team projection through the existing ListAgentsHandler.
- [ ] Expose an authorized agent profile projection.
- [ ] Produce an advisory team plan; do not persist assignments or infer duty availability from configuration status.
- [ ] Verify tool execution, authorization, cancellation and live model behavior.

Tool registration and authorization contracts must be agreed before runtime changes. No write tools, new persistence or GitHub integration are included in this increment.

### Step 01 — Native tool registration contract

The current common AgentToolDefinition carries a stable name and semantic description. ToolDefinition derives from it and adds a trusted .NET delegate. AgentRunRequest.Tools accepts common definitions; MCP-specific definitions are deferred until the integration is designed. Unsupported tool types must be rejected during future resolution. The application supplies definitions per run, without referencing MEAI. Existing callers may omit tools. Registration does not invoke the handler or grant authorization. The runtime does not yet consume these definitions; resolution, validation, binding and execution are subsequent steps. Delegates must remain within their owning service scope and must never be deserialized from user input.

Implementation: [FunctionDefinition](../../../../sdk/YuMes.Agentic.Abstractions/Tools/FunctionDefinition.cs), [ToolDefinition](../../../../sdk/YuMes.Agentic.Abstractions/Tools/ToolDefinition.cs) and [AgentRunRequest](../../../../sdk/YuMes.Agentic.Abstractions/Core/AgentRunRequest.cs). Contract tests cover optional tools and non-invocation; execution verification is pending CI.

### Step 02 — Tool resolution and validation

The internal ToolFactory converts per-run definitions to MEAI AITool instances using AIFunctionFactory. It rejects null definitions, blank metadata, invalid names, duplicate names (case-insensitive), null native handlers and unsupported types. The 64-character ASCII identifier policy is a conservative YuMes compatibility choice, not a universal tool standard. Resolution does not invoke business methods or establish authorization. Direct internal resolver tests are deferred in favor of public runtime behavior tests when binding is implemented. Production assemblies must not grant friend access to test assemblies. Runtime binding and CI verification remain pending.

Implementation: [ToolFactory](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs).

### Step 03 — Runtime binding

AgentRuntime resolves supplied definitions before creating the model client and binds the resulting tools through ChatOptions.Tools. No tools preserves the previous null option. Only trusted application code may supply delegates; binding does not authorize business operations. Public-contract tests exercise rejection before provider initialization, without friend assemblies or API credentials. Successful model-driven invocation, cancellation and business authorization still require verification. No business tools are exposed by the application in this increment.

### Step 04 — Engineering team projection

The existing agent summary and repository projection now include the nullable agent description. The native tool projects ID, name, role, description and configuration status, omitting instructions and model configuration. Description helps distinguish agents with the same role; it is descriptive data, not executable instructions or proof of availability. Repository regression assertions cover populated, updated and null descriptions. The projection is implemented; Playground exposure remains pending agreement on the permission policy. CI verification is pending.

### Step 05 — Native tool registration and discovery

AddApplication registers ListEngineeringAgentsTool as a scoped IFunctionProvider. Consumers can discover registered providers through IEnumerable<IFunctionProvider> and obtain definitions using GetDefinition(). No additional registry is required. The scoped lifetime preserves the lifetime of the application query handler and repository. Registration and discovery do not grant permission or invoke handlers. No Playground consumer is wired yet; authorization policy and live execution remain pending. CI verification is pending.

### Step 06 — Owner Playground role-based authorization

The existing OwnerPolicy protects the HTTP entry point. After existing agent eligibility and version checks, RunAgentPlaygroundHandler discovers native definitions and grants only the exact list_engineering_agents name to AgentRole.Architect. Other roles receive no tools. Future registered tools are denied by default, including for architects. The role comes from persisted agent details, not the prompt or browser. This policy is scoped to the Owner Playground use case; it is not a general permission system or continuous revocation mechanism. Public handler tests cover all eight roles, exclusion of an unrelated write tool and disabled architects. CI and live invocation verification remain pending.

The Playground role policy is expressed as a private role-to-tool-name allowlist. Roles absent from the map receive no tools; names are matched ordinally. This refactoring preserves the approved policy and existing regression tests.

ToolPermissions centralizes the current Owner Playground role allowlist in Tools/Native. The handler queries the policy rather than owning the map. Other execution contexts must explicitly establish their own authorization before exposing tools.


## Lab 03 — Unified Native and Public MCP integration

**Baseline:** [PR #31](https://github.com/agent-crafts/YuMes/pull/31), commit `31b28b0`. Use the feature branch for the following exercises. Do not treat these expected outcomes as observed results.

```mermaid
flowchart TD
 A[Build and migrate test database] --> B[Register native tool]
 B --> C[Discover public MCP server]
 C --> D[Import selected tools]
 D --> E[Enable and assign permissions]
 E --> F[Run Playground]
 F --> G[Capture evidence]
 G --> H[Revoke access and repeat]
```

| Exercise | Expected outcome | Evidence to capture |
|---|---|---|
| Native registration | Generated schema and disabled catalog entry | Catalog and schema screenshot |
| Native execution | Configured engineering team projection | Actual Playground result |
| Public MCP discovery | Remote names, descriptions and schemas | Discovery result |
| Import selected tools | Server and tool association persisted | Catalog and database evidence |
| Additional import / delete / reimport | No duplicate active mapping; new import disabled | Before/after records |
| Schema viewer | Dark default, Light switch, exact JSON copy | Browser evidence |
| Runtime execution | Authorized remote tool result | Actual Playground output |
| Mixed tool run | Both native and MCP functions available | Observed invocation evidence |
| Denied permissions | Disabled or unauthorized tool cannot execute | Negative test evidence |
| Invalid network destination | Private or loopback destination rejected | Security test result |
| Timeout and budget | Two-minute cooperative deadline and ten-call budget enforced | Test output |
| Schema drift | Compare stored schema with live definition | Document differences and impact |

### Authorization exercise

The historical architect-role allowlist in Lab 02 is superseded by explicit tool assignments and user-role permissions in PR #31. Verify an active user, permitted role, assigned agent, enabled nondeleted tool and enabled MCP server. Revoke each independently and confirm that invocation is denied.

### Evidence and mastery

Record commit SHA, environment, prompt, expected result, actual result and pass/fail for each exercise. Run build/tests and migrations on a disposable database before live tests. Explain why discovery is not authorization, why the MCP client is scoped to a run, and why a stored schema can differ from the runtime schema. Do not mark mastery until the assessment is performed.

GitHub issue #11 remains a future authenticated integration exercise. OAuth, PATs, private networks, STDIO, standalone Try Now and execution history are not part of this public MCP lab.


## Technical reference — Day 4 source and protocol examples

The following examples are retained from the previous handbook for optional implementation study. Source links point to the current branch; snippets are illustrative or abbreviated and are not independently executed. Lab 02 records incremental historical delivery, not the current feature status. GitHub authenticated access remains a future scenario.

**Agent tools and their anatomy**

[Open source](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs)

```csharp
        var agents = await listAgents.HandleAsync(token);

        return agents.Select(agent => new EngineeringTeamMember(
            agent.Id,
            agent.Name,
            agent.Role.ToString(),
            agent.Description,
            agent.Status.ToString())).ToArray();
```

**Tool calling lifecycle**

```json
{
  "id": "call_001",
  "name": "get_github_issue",
  "arguments": {
    "owner": "agent-crafts",
    "repository": "YuMes",
    "issueNumber": 11
  }
}
```

**Tool calling lifecycle**

```json
{
  "number": 11,
  "title": "Establish continuous integration for YuMes",
  "state": "closed",
  "state_reason": "completed"
}
```

**Tool selection**

[Open source](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs)

```csharp
            var definition = ResolveDefinition(entry, native);
```

**Introductory C# example**

```csharp
public ToolDefinition GetDefinition() => new(
    Name: ToolName,
    Description: "Lists configured YuMes agents with their IDs, names, roles, descriptions and configuration status. Does not indicate duty or workload availability.",
    Handler: (Func<CancellationToken, Task<IReadOnlyList<EngineeringTeamMember>>>)ListEngineeringAgentsAsync);
```

**Introductory C# example**

```csharp
using System.ComponentModel;
using Microsoft.Extensions.AI;

internal sealed class EngineeringTools
{
    [Description("Gets the technology stack used by YuMes.")]
    public string GetTechnologyStack()
    {
        return ".NET 10, ASP.NET Core, PostgreSQL";
    }
}
```

**Introductory C# example**

```csharp
var engineeringTools = new EngineeringTools();

var tool = AIFunctionFactory.Create(
    engineeringTools.GetTechnologyStack);

var agent = chatClient.AsAIAgent(
    new ChatClientAgentOptions
    {
        Name = "Atlas",

        ChatOptions = new ChatOptions
        {
            Instructions = "You are a software architect.",

            Tools = [tool]
        }
    });
```

**JSON Schema**

```json
{
  "name": "get_github_issue",
  "description": "Retrieve an existing GitHub issue.",
  "parameters": {
    "type": "object",
    "properties": {
      "owner": {"type": "string", "minLength": 1},
      "repository": {"type": "string", "minLength": 1},
      "issueNumber": {"type": "integer", "minimum": 1}
    },
    "required": ["owner", "repository", "issueNumber"],
    "additionalProperties": false
  }
}
```

**Native C# functions and generated metadata**

```csharp
using System.ComponentModel;
using Microsoft.Extensions.AI;

internal sealed record GitHubIssue(
    int Number,
    string Title,
    string State,
    string Url);

internal sealed class GitHubTools
{
    [Description("Retrieves an existing GitHub issue.")]
    public Task<GitHubIssue> GetIssueAsync(
        [Description("Repository owner.")] string owner,
        [Description("Repository name.")] string repository,
        [Description("Positive issue number.")] int issueNumber,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(repository);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(issueNumber);

        cancellationToken.ThrowIfCancellationRequested();

        // Delegate to an authorized integration.
        throw new NotImplementedException();
    }
}
```

**Native C# functions and generated metadata**

```csharp
var githubTools = new GitHubTools();

var tool = AIFunctionFactory.Create(
    githubTools.GetIssueAsync,
    name: "get_github_issue");
```

**Cross-cutting concerns and middleware**

```csharp
public async Task<TResult> InvokeAsync<TResult>(
    Func<CancellationToken, Task<TResult>> next,
    CancellationToken cancellationToken)
{
    logger.LogInformation("Tool invocation started");

    var stopwatch = Stopwatch.StartNew();

    try
    {
        return await next(cancellationToken);
    }
    finally
    {
        logger.LogInformation(
            "Tool invocation finished in {Elapsed} ms",
            stopwatch.ElapsedMilliseconds);
    }
}
```

**Invocation pipeline — authorization decorator**

[Open source](../../../../sdk/YuMes.Agentic/Tools/FunctionAccessGuard.cs)

```csharp
using Microsoft.Extensions.AI;

namespace YuMes.Agentic.Tools.Execution;

internal sealed class FunctionAccessGuard(
    AIFunction inner,
    Func<CancellationToken, Task<bool>> authorize)
    : DelegatingAIFunction(inner)
{
    protected override async ValueTask<object?> InvokeCoreAsync(
        AIFunctionArguments arguments,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await authorize(cancellationToken))
            throw new UnauthorizedAccessException("Tool access denied.");

        cancellationToken.ThrowIfCancellationRequested();

        return await inner.InvokeAsync(arguments, cancellationToken);
    }
}
```

**Short-circuiting — optional built-in budget**

[Open source](../../../../sdk/YuMes.Agentic/Middleware/ToolInvocationBudget/ToolInvocationBudgetMiddleware.cs)

```csharp
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Middleware.ToolInvocationBudget;

internal sealed class ToolInvocationBudgetMiddleware(int maxToolInvocations) : IToolMiddleware
{
    private int _invocationCount;

    public async ValueTask<object?> InvokeAsync(
        ToolInvocationContext context,
        Func<CancellationToken, ValueTask<object?>> next,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var attempt = Interlocked.Increment(ref _invocationCount);
        if (attempt <= 0 || attempt > maxToolInvocations)
        {
            var reason = $"Agent tool invocation budget exceeded ({maxToolInvocations} calls maximum).";
            context.AbortRun(reason);
            throw new InvalidOperationException(reason);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await next(cancellationToken);
    }
}
```

Consumer configuration (YuMes Web):

```csharp
options.UseRunTimeout(TimeSpan.FromMinutes(2));
options.UseExecutionBudget(budget => budget.MaxToolInvocations = 10);
```

**Tool execution context**

[Open source](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs)

```csharp
                Authorize = ct => AuthorizeAsync(entry, agentId, userId, gate, ct)
```

**Automatic versus manual function invocation**

[Open source](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs)

```csharp
            var agent = client.AsAIAgent(new ChatClientAgentOptions
            {
                Name = request.Agent.Name,
                ChatOptions = new ChatOptions
                {
                    Instructions = request.Agent.Instructions,
                    Temperature = request.Agent.Temperature,
                    Tools = tools.Count == 0 ? null : tools.ToList()
                }
            });
```

**Native function anatomy — framework deep dive**

```csharp
using System.ComponentModel;
using Microsoft.Extensions.AI;

[Description("Adds two integer numbers.")]
static int Add(
    [Description("The first integer.")] int first,
    [Description("The second integer.")] int second)
{
    return checked(first + second);
}

var function = AIFunctionFactory.Create(Add, name: "add");

Console.WriteLine(function.Name);
Console.WriteLine(function.Description);
Console.WriteLine(function.JsonSchema.GetRawText());
```

**Native function anatomy — framework deep dive**

```csharp
var arguments = new AIFunctionArguments
{
    ["first"] = System.Text.Json.JsonSerializer.SerializeToElement(17),
    ["second"] = System.Text.Json.JsonSerializer.SerializeToElement(25)
};

var result = await function.InvokeAsync(arguments);
```

**Data layer and transport layer**

```json
{
  "jsonrpc": "2.0",
  "id": 101,
  "method": "tools/call",
  "params": {
    "name": "get_issue",
    "arguments": {
      "owner": "agent-crafts",
      "repo": "YuMes",
      "issue_number": 11
    }
  }
}
```

**MCP primitives**

```json
{
  "name": "get_issue",
  "description": "Reads a GitHub issue.",
  "inputSchema": {
    "type": "object",
    "properties": {
      "owner": { "type": "string" },
      "repo": { "type": "string" },
      "issue_number": { "type": "integer" }
    },
    "required": ["owner", "repo", "issue_number"]
  }
}
```

**Discovery and exposure policy**

[Open source](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs)

```csharp
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));

        await using var client = await clientFactory.CreateAsync(endpoint, timeout.Token);
        var tools = await client.ListToolsAsync(cancellationToken: timeout.Token);

        return tools.Select(tool => new McpToolDescriptor(
            tool.Name,
            tool.Description,
            tool.JsonSchema.GetRawText())).ToArray();
```

**Native functions, MCP tools and REST APIs**

```csharp
var tool = AIFunctionFactory.Create(githubTools.GetIssueAsync);
```

**Native functions, MCP tools and REST APIs**

```csharp
var issue = await githubClient.GetIssueAsync(
    owner,
    repository,
    issueNumber,
    cancellationToken);
```

## Lab 04 — Authenticated enterprise integration (planned)

Single M3 feature branch and draft PR. Incremental scope: authenticated MCP connectivity and credential isolation; repository-level authorization; GitHub issue and file reads; operation-aware reliability and structured errors; end-to-end Atlas verification. Preserve anonymous MCP compatibility and existing network protections. Verify actual GitHub contracts before implementing. Test denied repositories and writes, credential isolation, cancellation, transient failures and bounded retries. Record actual evidence before marking any exercise complete. No production implementation or live execution has been verified in this increment.
