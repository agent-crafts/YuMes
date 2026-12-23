# Changelog

All notable changes to the YuMes.Agentic SDK are documented here. 

## [0.1.0-preview.3] — Unreleased

- Add `StructuredOutputException` and `StructuredOutputFailure` to `YuMes.Agentic.Core`. `RunAsync<T>` now reports an unusable model response (empty, `null`, malformed, wrongly typed or missing a `required` member) with this type instead of a raw `JsonException` or `InvalidOperationException`. Provider, tool, middleware, timeout and cancellation failures are unchanged. The exception exposes the requested type and a failure category only, never the model output.
- Document the actual structured output validation behavior: only `required` members are enforced locally; nullable annotations, defaults, unknown properties and semantic rules are not.

- Distribute both SDK assemblies in one YuMes.Agentic package; no separate abstractions package dependency.
- Validate runtime exported types and clean consumer DI registration in packaging CI.
- **Breaking:** Move public contracts from the `YuMes.Agentic.Abstractions.*` namespaces into `YuMes.Agentic.Core`, `YuMes.Agentic.Tools`, `YuMes.Agentic.Mcp`, `YuMes.Agentic.Mcp.Authentication` and `YuMes.Agentic.Middleware`. Update imports and rebuild existing consumers. Assembly names, the single-package layout and internal runtime implementation remain unchanged.

## [0.1.0-preview.1]

### Added

- Framework-independent agent, tool, middleware and MCP contracts in `YuMes.Agentic.Abstractions`.
- Agent execution with Microsoft Agent Framework and Microsoft.Extensions.AI, including text and typed structured responses and host-supplied conversation history.
- OpenAI configuration and dependency injection integration.
- Delegate-backed function tools and schema generation.
- MCP tool discovery and authorized execution with Bearer, Basic and API key authentication.
- Scoped tool middleware, cooperative deadlines, invocation budgets and optional runtime lifecycle logging.
- NuGet packaging metadata, MIT license, SDK icon, README and symbol packages for both SDK packages.

### Compatibility and limitations

- Requires .NET 10.
- Preview APIs may change before 1.0.
- Hosts own identity, authorization, secrets, persistence and business validation.
- Persistent MAF sessions, context retrieval and durable workflows are not included.
