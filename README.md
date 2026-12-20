# YuMes

**A human-supervised agentic engineering platform built with C# and .NET.**

YuMes aims to turn engineering goals into verifiable outcomes through a team of specialized AI agents. Rather than relying on an external assistant to manually coordinate engineering tasks, YuMes is designed to enable its own agents to reason, collaborate, interact with engineering tools, and execute bounded workflows under human supervision.

## Vision

- Accept engineering goals and requirements.
- Coordinate specialized agents with distinct responsibilities.
- Interact with repositories, issues, files, APIs, and CI systems through authorized tools.
- Verify outcomes using deterministic checks and independent review.
- Preserve human control over sensitive actions, permissions, and final approvals.

Agent Studio configures agents and their versions. Office and Team Directory represent the operational engineering team. Configuration and operational execution remain distinct.

## Target Architecture

YuMes uses .NET 10, ASP.NET Core MVC, PostgreSQL, Microsoft Agent Framework, and Microsoft.Extensions.AI. Its reusable agent runtime separates application-facing contracts from framework and provider implementation details.

The following diagram describes the **target architecture**, not a claim that all capabilities already exist.

![YuMes target architecture showing human oversight, orchestration, specialized agents, runtime, and tool integration](docs/images/agentic/yumes-target-architecture.svg)


### Component interaction chart

```mermaid
flowchart TD
    H[Human: goals and approvals] --> O[YuMes Orchestrator]
    O --> A[Atlas: Architect]
    O --> F[Forge: Developer]
    O --> S[Sentinel: Reviewer]
    A --> R[YuMes.Agentic Runtime]
    F --> R
    S --> R
    R --> T[Tool Integration / MCP]
    R --- M[Sessions and memory]
    R --- V[Evaluation and telemetry]
    R --- P[Guardrails and permissions]
    T --> G[GitHub]
    T --> L[Files]
    T --> C[CI/CD]
    T --> X[APIs]
```

The orchestrator, tool integration, persistent memory, and governance capabilities in this diagram are planned. Human approvals and least-privilege access must be enforced before sensitive operations are enabled.

## Engineering roadmap


| Milestone | Capability | Status |
| --- | --- | --- |
| M1 | Agentic foundation: abstractions, dependency injection, architecture boundaries | Implemented |
| M2 | Agent execution: Microsoft Agent Framework, OpenAI, contextual Playground | Implemented |
| M3 | Tool calling and Model Context Protocol (MCP) | Next |
| M4 | Structured output and deterministic validation | Planned |
| M5 | Agent sessions and execution state | Planned |
| M6 | Agent memory, persistence, and retrieval | Planned |
| M7 | Evaluation, observability, and error analysis | Planned |
| M8 | Multi-agent orchestration, delegation, and handoff | Planned |
| M9 | Governance, permissions, approvals, and guardrails | Planned |
| M10 | Integrated engineering workflow | Planned |

The current Playground supports real model execution and temporary conversation history replay. Native persistent sessions, autonomous repository interaction, and automated multi-agent orchestration are not yet implemented. Governance is a cross-cutting requirement from the first tool integration, not something deferred until M9.

## First tool-enabled engineering use case

[Issue #11 — Establish continuous integration for YuMes](https://github.com/agent-crafts/YuMes/issues/11) is a real engineering requirement used to guide incremental capability development.

The first target is to enable Atlas to retrieve the issue through an authorized read-only GitHub tool, analyze its actual requirements, and produce a grounded architecture proposal. The agent runtime should expose the appropriate tool, accept model-generated arguments, validate and execute the call, and return the result to the model for further reasoning.

Later milestones will enable approved implementation, independent review, deterministic CI verification, and human-authorized integration. The issue and its CI pipeline are not yet completed.

## Learning and engineering

YuMes also serves as a practical project for GH-600 (Developing in Agentic AI Systems). Concepts are translated into reusable engineering capabilities rather than relying on repeated manual agent handoffs.

See the [Agentic AI Engineering Handbook](learning-hub/handbook/README.md) for detailed study material, the [21-day progress tracker](learning-hub/handbook/outline.md), and [repository engineering instructions](AGENTS.md) for contribution and validation requirements.

## Development

Use the .NET 10 SDK from the repository root:

```sh
dotnet restore YuMes.slnx
dotnet build YuMes.slnx --no-restore
dotnet test YuMes.slnx --no-build
```

See [Project integrations](docs/project-integrations.md) for project-scoped configuration and [PostgreSQL configuration](docs/postgresql.md) for database setup and migrations. Keep credentials outside source control.
