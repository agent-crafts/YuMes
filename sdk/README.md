# YuMes.Agentic

A reusable .NET 10 agent execution library built on Microsoft Agent Framework (MAF), Microsoft.Extensions.AI and the MCP SDK. It is independent of the YuMes application.

## Package

`YuMes.Agentic` includes the runtime and public contracts in a single NuGet package. Import `YuMes.Agentic.Core`, `YuMes.Agentic.Tools` or `YuMes.Agentic.Mcp` according to the capability you need. Concrete runtime types are internal.

## Capabilities

- Text and typed structured agent responses
- Host-supplied conversation history
- Delegate-backed function tools and schema generation
- MCP tool discovery and authorized execution
- Bearer, Basic and API key MCP authentication
- Scoped tool middleware, cooperative deadlines and invocation budgets
- Optional runtime lifecycle logging

## Installation and usage

Requires .NET 10 and an OpenAI API key and model identifier. Once the YuMes package is published, install only `YuMes.Agentic` as follows:

```sh
dotnet add package YuMes.Agentic --version 0.1.0-preview.3
```

See the [getting started guide](getting-started.md) for local packaging.

Start with AddAgenticAI and UseOpenAI, resolve IAgentRunner from a service scope, and call RunAsync with an AgentRunRequest.

- [Getting started: installation, configuration and examples](getting-started.md)
- [Technical tutorial: architecture, contracts and lifetimes](yumes-agentic.md)

## Context configuration

Configure host-supplied context limits using the SDK options:

```csharp
services.AddAgenticAI(options =>
{
    options.UseOpenAI(apiKey, model);
    options.UseContext(context =>
    {
        context.MaxItems = 64;
        context.MaxNameLength = 256;
        context.MaxContentLength = 16_000;
        context.MaxTotalLength = 64_000;
    });
});
```

Defaults are 32 items, 128 name characters, 8,000 content characters per item and
32,000 combined name and content characters (UTF-16 code units). All limits must
be positive. Repeated calls replace the previous configuration, starting from
defaults. Context is validated before tool resolution and supplied to the model as a separate user-role JSON message. Trusted instructions distinguish context data from commands. Context is not an authorization grant or a complete prompt-injection defense.

## Scope

The library provides execution primitives, not a complete enterprise agent platform. The host owns identity, authorization, secrets, persistence and business validation. Persistent MAF sessions, context retrieval and durable workflows are future work.
