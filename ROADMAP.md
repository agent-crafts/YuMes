# YuMes — Development Roadmap

## Purpose

Translate the [product vision](YuMes.md) and [product definition](README.md#product-definition) into incremental, verifiable development milestones. YuMes is one human-led agentic solution, initially focused on the individual Forward Deployed Engineer (FDE).

This is a living planning document, not a release schedule or blanket approval of implementation scope. Material business rules, architecture decisions and milestone scope require owner agreement before implementation, following [AGENTS.md](AGENTS.md).

## Current baseline

The existing foundation includes Agent Studio, agent identities and disciplines, versioned instructions and model configuration, project assignments, native and MCP tools, authorization, Playground execution, and the reusable [YuMes.Agentic SDK](sdk/README.md). Runtime middleware, invocation budgets and cancellation provide initial execution controls.

Playground conversation continuity is not equivalent to durable server-owned sessions. Usage and execution history demo views are not production telemetry. Existing foundations are not claims of production readiness.

## Capability map

| Capability | Current maturity | Target milestone |
| --- | --- | --- |
| Agent identity, configuration and versions | Existing foundation | M01 |
| Model integration, tool calling and middleware | Existing foundation | M01 |
| Native and MCP tools | Existing foundation | M01 |
| Execution records, traces and usage | Incomplete | M02 |
| Persistent conversations and sessions | Proposed | M03 |
| Knowledge retrieval and context engineering | Proposed | M04 |
| Reusable skills and governed memory | Proposed | M05 |
| Authorization and execution guardrails | Existing foundation; hardening ongoing | All |
| Human approvals and systematic evaluations | Proposed | M06 |
| Bounded agent delegation | Proposed | M07 |
| Durable missions and workflows | Proposed | M08 |
| Integrated FDE workspace and shared intelligence | Future evolution | M09 |

## Milestones

| ID | Milestone | Planning status |
| --- | --- | --- |
| M01 | Agent Foundation | Existing foundation |
| M02 | Execution & Observability | Recommended next; scope pending approval |
| M03 | Conversations & Sessions | Proposed |
| M04 | Knowledge & Context Engineering | Proposed |
| M05 | Skills & Memory | Proposed |
| M06 | Trust & Evaluation | Proposed |
| M07 | Multi-Agent Collaboration | Proposed |
| M08 | Missions & Workflows | Proposed |
| M09 | FDE Workspace & Team Intelligence | Future evolution |

### M01 — Agent Foundation

**Outcome:** Configure and run specialized agents using authorized capabilities.

- Existing: agent catalog, disciplines, versions, model configuration, project availability, native and MCP tools, Playground and SDK runtime.
- Remaining hardening: assess controlled draft testing, dependency security, configuration reproducibility and runtime limitations.

#### Component review checklist

| # | Component | Responsibility | Current status |
| --- | --- | --- | --- |
| 01 | Identity | Name, description and discipline | Implemented |
| 02 | Instructions | Behavior, responsibilities and constraints | Implemented |
| 03 | Model Configuration | LLM selection, temperature and generation settings | Implemented |
| 04 | Versioning | Draft, publication, activation and archival | Implemented |
| 05 | Tools | Native tools, MCP tools and capability assignments | Implemented |
| 06 | Context | User, project and execution context | Partial |
| 07 | Runtime | Model interaction, reasoning and tool execution | Implemented |
| 08 | Middleware | Execution interception and cross-cutting behavior | Implemented |
| 09 | Guardrails | Execution budgets, timeouts and safety constraints | Partial |
| 10 | Authorization | Agent access, tool permissions and project boundaries | Implemented |
| 11 | Lifecycle Management | Agent creation, configuration, availability and deletion | Implemented |
| 12 | Testing | Playground, draft testing and behavior validation | Partial |

**Baseline assessment:** 9 implemented, 3 partial. These statuses reflect existing component coverage, not production readiness or percentage of development effort. Review and validate each component individually before closing M01.

#### Components outside M01

| Component | Target milestone |
| --- | --- |
| Observability & Telemetry | M02 |
| Conversations & Sessions | M03 |
| Knowledge & Retrieval | M04 |
| Context Engineering | M04 |
| Skills | M05 |
| Long-term Memory | M05 |
| Human Approvals | M06 |
| Evaluations | M06 |
| Agent Delegation | M07 |
| Orchestration | M08 |
| Missions & Workflows | M08 |
| FDE Workspace & Team Intelligence | M09 |

These are planning boundaries; essential security, authorization and validation remain cross-cutting requirements.

**Exit evidence:** An authorized user can configure and execute an active agent with permitted tools; unauthorized access and invalid lifecycle transitions are rejected. Existing behavior must be preserved. Remaining hardening is tracked separately.

### M02 — Execution & Observability

**Outcome:** Understand what an agent did, under whose authority, and at what cost.

- Record execution identity, lifecycle, agent/version, user and project attribution.
- Capture duration, outcome, cancellation, failures, model usage and tool invocation metadata.
- Report cost estimates only where pricing and usage are available; distinguish missing data from zero.
- Replace demo execution and usage views with authorized real data.
- Define retention, redaction and access policies; avoid logging secrets or raw sensitive payloads by default.

**Exit evidence:** Successful, failed and cancelled runs can be inspected with accurate attribution and available usage data. Cross-project access is denied and sensitive data is protected.

### M03 — Conversations & Sessions

**Outcome:** Resume individual FDE work without reconstructing conversation history.

- Introduce server-owned conversation history and session lifecycle.
- Define ownership, project association, agent/version continuity and context limits.
- Provide authorized resume and history management.

**Exit evidence:** A user can resume a conversation across requests while isolation and lifecycle rules are enforced.

### M04 — Knowledge & Context Engineering

**Outcome:** Produce grounded answers using relevant, authorized work information.

- Connect approved knowledge sources and retrieve relevant evidence.
- Assemble bounded context with provenance, freshness and source attribution.
- Evaluate retrieval quality and enforce source permissions.
- Select indexing and retrieval technology only after validating use cases.

**Exit evidence:** An FDE can investigate a customer or engineering question with source-backed findings and explicit evidence gaps, without retrieving unauthorized information.

### M05 — Skills & Memory

**Outcome:** Reuse professional expertise and retain useful context across work.

- Define reusable skills and their relationship to instructions and tools.
- Establish memory scope, consent, retention, correction and deletion policies.
- Retrieve relevant memories without crossing personal or project boundaries.

**Exit evidence:** A repeatable FDE task benefits from reusable expertise and permitted retained context, with demonstrable improvement against a simpler baseline.

### M06 — Trust & Evaluation

**Outcome:** Establish measurable quality and human control over delegated work.

- Extend action policies, explicit approvals and auditability.
- Establish representative evaluation datasets and regression checks.
- Assess grounding, task success, tool correctness, prompt injection resistance, cost and review burden.
- Define acceptance thresholds with the owner before relying on evaluations as release gates.

**Exit evidence:** Sensitive actions cannot execute without required authorization; representative evaluation results and failure cases are reproducible and reviewable.

### M07 — Multi-Agent Collaboration

**Outcome:** Delegate bounded specialist work when it improves FDE outcomes.

- Define delegation contracts, authority propagation, budgets and stopping conditions.
- Preserve execution lineage and evidence across agent calls.
- Compare delegation with single-agent and deterministic alternatives.

**Exit evidence:** A representative task can be delegated and reviewed without privilege escalation, uncontrolled recursion or loss of accountability.

### M08 — Missions & Workflows

**Outcome:** Complete longer-running, bounded work with visible progress and human checkpoints.

- Define objectives, tasks, execution state, deliverables and completion criteria.
- Support durable execution, cancellation, recovery and explicit approvals where needed.
- Evaluate deterministic orchestration before introducing autonomous coordination.

**Exit evidence:** A representative FDE mission can be interrupted, resumed and reviewed with reliable state, evidence and authorized actions.

### M09 — FDE Workspace & Team Intelligence

**Outcome:** Connect intelligence, delegated execution and work context into a useful daily FDE experience.

- Integrate customer context, decisions, evidence, commitments and deliverables around individual work.
- Validate representative discovery, architecture, engineering and operational use cases.
- Extend to authorized shared context and team coordination only after individual value and privacy boundaries are validated.

**Exit evidence:** Individual FDE workflows demonstrate practical value against an agreed baseline. Any team expansion requires separately approved sharing rules and isolation tests.

## Cross-cutting requirements

- Human accountability, least privilege, project and customer isolation, and explicit authorization for sensitive actions apply from the first milestone. M06 is a maturity milestone, not permission to defer security or evaluation.
- Keep the reusable SDK independent of product-specific concerns; follow existing architecture and repository conventions.
- Deliver thin, useful vertical slices. Individual FDE experiences should emerge throughout the roadmap rather than waiting for M09.
- Prefer authorized integrations with existing systems over recreating external systems of record.
- Evaluate outcome quality, time to deliverable, rework, cost and human review burden. Do not claim improvements without evidence.
- Avoid speculative frameworks, mandatory multi-agent patterns or premature infrastructure choices.

## Roadmap governance

Before starting a milestone, agree on its use case, scope, exclusions, dependencies, security requirements and measurable acceptance criteria. Track implementation tasks through issues and pull requests. Update this document when priorities, evidence or approved scope change.

Milestones describe capability progression, not a strict waterfall. Security fixes and validated user needs may change sequencing. Dates, V1 scope, detailed agent taxonomy, memory architecture, orchestration design and evaluation thresholds remain open decisions.

**Recommended next decision:** agree on the minimum M02 vertical slice for real Playground execution records and observable outcomes, including telemetry privacy and retention, before implementation.
