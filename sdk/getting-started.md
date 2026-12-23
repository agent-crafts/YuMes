# Getting started with YuMes.Agentic

## Prerequisites

- .NET 10 SDK
- An OpenAI API key and model identifier

## Installation

Install the single SDK package after preview.3 is published:

```sh
dotnet add package YuMes.Agentic --version 0.1.0-preview.3
dotnet add package Microsoft.Extensions.DependencyInjection --version 10.0.15
```

For local development, from a repository checkout:

```sh
dotnet pack sdk/YuMes.Agentic -c Release -p:PackageVersion=0.1.0-local -o ./artifacts/nuget
```

Add the output directory as a NuGet source in the consumer and install YuMes.Agentic 0.1.0-local. Both assemblies are included in the single package.

Set OPENAI_API_KEY and OPENAI_MODEL environment variables using your local secret configuration. Never commit credentials.

## Run an agent

```csharp
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic;
using YuMes.Agentic.Core;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY is required.");
var model = Environment.GetEnvironmentVariable("OPENAI_MODEL")
    ?? throw new InvalidOperationException("OPENAI_MODEL is required.");

var services = new ServiceCollection();
services.AddAgenticAI(options => options.UseOpenAI(apiKey, model));

await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var runner = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

var request = new AgentRunRequest { Agent = new AgentDefinition("Assistant", "Explain software architecture concisely."), Input = "What is CQRS?" };

AgentRunResponse response = await runner.RunAsync(request);
Console.WriteLine(response.Output);
```

The runtime is scoped. Keep the scope alive until execution completes. The host can supply prior user/assistant turns through the request's History property.

See the [console sample](../samples/YuMes.Agentic.Console/) for additional examples and the [technical tutorial](yumes-agentic.md) for architecture. The examples below cover function tools, MCP and middleware.

## Structured output

Define a DTO and request it at execution time using a model that supports structured output:

```csharp
var decision = await runner.RunAsync<ArchitectureDecision>(request);
Console.WriteLine(decision.Output.Recommendation);

public sealed record ArchitectureDecision(string Recommendation);
```

No consumer JSON parsing is required. The runtime sends a JSON schema generated from the type to the model and deserializes the finished response with System.Text.Json (web defaults: camelCase, case-insensitive).

### What is and is not validated

| Case | Result |
| --- | --- |
| Empty response or JSON `null` | `StructuredOutputException` (`MissingOutput`) |
| Malformed, truncated or whitespace-only JSON, a wrongly typed value, a root of the wrong shape, JSON inside a markdown fence | `StructuredOutputException` (`InvalidOutput`) |
| A missing member that is declared with the C# `required` modifier | `StructuredOutputException` (`InvalidOutput`) |
| A `required` member explicitly set to `null` | Accepted; `null` is not rejected |
| A missing member that is not `required` | Accepted with its default value (`null`, `0`, `false`) |
| Unknown properties | Ignored |
| Nullable annotations (`string` versus `string?`) | Not enforced at runtime; a non-nullable reference member can still be `null` |
| Business and semantic rules | Not validated by the SDK |

The generated JSON schema guides and, depending on the provider and model, constrains the model. The runtime does not re-validate the response against that schema, so use `required` members for strict contracts and validate semantic constraints in the host.

### Failures

`StructuredOutputException` is raised only when the model finished normally but its response could not be converted. It exposes `OutputType` and `Failure`. Its message, `Data` and inner exception never contain the model output or the parser's message, because both can quote parts of the response; there is no inner exception. `Data["YuMes.ExecutionStage"]` is `AgentExecution`.

Provider errors (including a model that does not support structured output), tool and middleware failures, `TimeoutException` and cancellation keep their original exception types and are never reported as `StructuredOutputException`. A framework-reported tool failure is returned to the model rather than failing the run; the run then succeeds or fails on its own merits.

## Agent runner logging

Lifecycle logging is disabled by default. Call `.UseLogging()` or set `options.EnableLogging = true` in the registration callback to enable it. Configure a logging provider in the host; host log-level filters still apply. This option does not control logging emitted independently by model providers or other host components.

## Fluent configuration

```csharp
services.AddAgenticAI()
    .UseOpenAI(apiKey, defaultModel)
    .UseLogging()
    .UseExecutionBudget();
```

### Per-run tool invocation budget

Set `MaxToolInvocations` on the request to override the configured budget for that execution. A positive override also enables the budget when no global budget is registered. Omit it to retain the default behavior.

## Function tools

Add these imports to the quick-start example:

```csharp
using YuMes.Agentic.Tools;
```

```csharp
var tool = new FunctionDefinition(
    "add", "Add two integers", (int left, int right) => left + right);
var result = await runner.RunAsync(request with
{
    Input = "Use the add tool to calculate 12 plus 30.",
    Tools = new ToolDefinition[] { tool },
    MaxToolInvocations = 5
});
Console.WriteLine(result.Output);
```

The delegate signature supplies the input schema. Tool invocation is model-directed; the model may choose not to invoke a tool. Set the optional Authorize callback for protected functions. Do not expose unrestricted privileged operations.

## MCP discovery and execution

```csharp
using YuMes.Agentic.Mcp;
```

Resolve IMcpToolDiscovery from the consumer scope. The following is an illustrative method for a trusted, configured public HTTPS MCP endpoint, not a live server example.

```csharp
var discovery = scope.ServiceProvider.GetRequiredService<IMcpToolDiscovery>();
var connection = new McpConnectionOptions(trustedEndpoint);
var metadata = await discovery.DiscoverAsync(connection);
```

Choose a permitted remote tool from the returned metadata. Construct a McpToolDefinition with a model-facing name, exact remote name, description and connection. Set its required Authorize callback to the host's real access policy; optionally set AuthorizeArguments to enforce argument-level rules. Include that definition in AgentRunRequest.Tools. Discovery does not grant permission to execute tools.

For authenticated servers, import `YuMes.Agentic.Mcp.Authentication`, provide a credential reference in McpConnectionOptions and register a host implementation of IMcpCredentialProvider before building the service provider. It returns BearerCredential, BasicCredential or ApiKeyCredential. Resolve credentials from secure storage at execution time; never place them in instructions or tool descriptions. Discovery can accept an explicit temporary credential provider. Execution uses the registered provider.

## Custom middleware and execution policy

Import `YuMes.Agentic.Middleware` and register a class implementing IToolMiddleware with options.UseMiddleware<TMiddleware>(). Middleware is scoped per run and receives ToolInvocationContext, a next delegate and cancellation token. Invoke next at most once, propagate cancellation and avoid logging sensitive arguments. AbortRun requests cancellation of the entire execution.

```csharp
services.AddAgenticAI(options => options
    .UseOpenAI(apiKey, model)
    .UseRunTimeout(TimeSpan.FromMinutes(2))
    .UseExecutionBudget(budget => budget.MaxToolInvocations = 10));
```

Use this registration instead of the earlier quick-start registration. The default run timeout is two minutes. The tool budget counts invocation attempts, not tokens, and a request override replaces rather than caps the configured limit. Cancellation is cooperative.

## Conversation state and limitations

Supply completed user/assistant turns through History. The runtime creates a fresh MAF agent for each run; persistent sessions, retrieval, context compaction and durable execution are not provided by this API. OpenAI is the configured provider supported by the public registration API. Keep configuration fixed after building the service provider.
