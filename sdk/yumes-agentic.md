# YuMes.Agentic — Technical tutorial

YuMes.Agentic is a .NET 10 agent runtime built on Microsoft Agent Framework (MAF) and Microsoft.Extensions.AI. The contracts are independent of the YuMes application and framework implementation packages.

## Architecture

```mermaid
flowchart TD
    Host[Consumer application] --> Contracts[YuMes.Agentic.Abstractions]
    Host --> Runtime[YuMes.Agentic]
    Runtime --> Contracts
    Runtime --> MAF[Microsoft Agent Framework]
    Runtime --> MEAI[Microsoft.Extensions.AI]
    Runtime --> MCP[MCP SDK]
```

## Core contracts

| Contract | Responsibility |
| --- | --- |
| AgentDefinition | Name, instructions, optional model and temperature |
| IAgentRunner | Asynchronous agent execution |
| AgentRunRequest | Agent definition, input, optional history and tools |
| AgentRunResponse | Text output |
| AgentConversationTurn | Completed user and assistant message pair |

All five contracts use the namespace `YuMes.Agentic.Core`.

```mermaid
sequenceDiagram
    participant Host
    participant Runtime as IAgentRunner
    participant MAF as MAF agent
    Host->>Runtime: RunAsync(AgentRunRequest)
    Note over Runtime: Resolve authorized tools and configure model
    Runtime->>MAF: RunAsync(messages)
    MAF-->>Runtime: Response
    Runtime-->>Host: AgentRunResponse
```

The runtime creates a fresh agent per run. The host supplies conversation history; the non-generic response exposes text, while the generic response exposes typed output. The response name distinguishes YuMes contracts from MAF's AgentResponse.

Tools, middleware and MCP contracts are organized in dedicated folders. The runtime uses MAF for agent execution and adapts YuMes tool definitions and middleware to framework types.

See [getting started](getting-started.md) for usage.

## Structured output

`RunAsync<T>` uses MAF's native generic execution and maps its Result to `AgentRunResponse<T>.Output`. Both overloads share validation, history, tool resolution, middleware, cancellation and cleanup. A compatible model is required; there is no manual text fallback. Consumers remain responsible for business validation.

The runtime sends a schema generated from `T` and deserializes with System.Text.Json; it does not re-validate the response against the schema. Only the C# `required` modifier is enforced locally. Nullable annotations, default values, unknown properties and semantic rules are not validated (see the table in [getting started](getting-started.md#structured-output)).

Failure classification is scoped to one boundary. MAF's `RunAsync<T>` performs the model call, tools and middleware; reading the finished response's `Result` is the only step wrapped as `StructuredOutputException` (`MissingOutput` or `InvalidOutput`). Classification does not depend on exception messages, so provider, tool, middleware, timeout and cancellation failures keep their own types. The exception carries no model output and no inner exception.

## Abstractions folder layout

The framework-independent contracts remain in the `YuMes.Agentic.Abstractions` assembly, included in the single `YuMes.Agentic` NuGet package. Consumers import namespaces by capability: `YuMes.Agentic.Core`, `YuMes.Agentic.Tools`, `YuMes.Agentic.Mcp`, `YuMes.Agentic.Mcp.Authentication` and `YuMes.Agentic.Middleware`. Public configuration extensions remain in `YuMes.Agentic`; the assembly boundary is unchanged.

## Tool contracts

`ToolDefinition` is the common base; `FunctionDefinition` describes a delegate-backed function. `IFunctionProvider` supplies its definition and `IToolSchemaProvider<FunctionDefinition>` exposes its input schema.

Schema generation uses `IToolSchemaProvider<TDefinition>` constrained to `ToolDefinition`. The registered implementation handles `FunctionDefinition` only; MCP schemas remain part of discovery.

Middleware contracts reside in `YuMes.Agentic.Middleware`. The invocation context contains the run request, tool name, arguments and run-abort callback; it does not carry the agent name.

## Dependency injection and resource ownership

| Service | Lifetime | Responsibility |
| --- | --- | --- |
| AgentOptions | Singleton | Startup configuration |
| IChatClientFactory | Singleton | OpenAI client creation |
| IAgentRunner | Scoped | Run entry point; creates an independent async scope per execution |
| ToolFactory and IToolFactory implementations | Scoped | Tool validation and resolution |
| IToolSchemaProvider | Scoped | Function schema generation |
| IToolMiddleware implementations | Scoped | Per-run invocation policies |
| ToolInvocationBudgetOptions | Singleton, when configured | Default attempt limit |
| McpClientFactory | Singleton | Shared anonymous HTTP client; authenticated client creation |
| McpAuthenticationStrategyFactory and keyed strategies | Singleton | Stateless credential-type dispatch |
| McpClientScope | Scoped | Sequential remote client reuse and async disposal |
| IMcpToolDiscovery | Scoped | Independent discovery client disposed after discovery |

The runner resolves tools and middleware inside its own async scope. Host-scoped services are not automatically shared with that scope. Credential providers must therefore resolve authorization and identity explicitly and must not depend on implicit sharing of caller scope state. The singleton client factory does not capture the scoped credential provider. Authenticated requests receive credentials through a request handler; anonymous HTTP transport is shared. MCP client caching is sequential, not thread-safe.

Static review identifies no direct singleton-to-scoped dependency in these registrations. This is not a concurrency or resource-leak certification. Configure options at startup only; repeated provider registration preserves the first factory, while repeated budget configuration updates its default.

## MCP security boundaries

MCP endpoints are restricted to public HTTPS on port 443, with address validation and redirects, proxies and cookies disabled. These controls do not establish trust in a remote server. The host must authorize tools, protect credentials, restrict arguments and decide which servers are trusted. Authentication strategy selection uses keyed DI based on credential type. Discovery uses a separate client; run-scoped clients are reused by endpoint and credential reference and disposed at run completion.
