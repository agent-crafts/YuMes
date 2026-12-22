# YuMes — Development Roadmap

## Purpose

This roadmap outlines the milestones for evolving YuMes into a human-led agentic solution that empowers individual Forward Deployed Engineers (FDEs), with room to grow into team collaboration. It builds on the [product vision](YuMes.md) and [product definition](README.md#product-definition).

Milestones describe intended outcomes and provide a basis for reviewing progress—not fixed release dates or automatic approval to build. Scope and significant product or architecture decisions are agreed before implementation, in accordance with [AGENTS.md](AGENTS.md).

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

**Outcome:** Establish a reliable foundation for defining, configuring, versioning, testing and executing specialized agents within authorized project boundaries.

This milestone covers the core agent components, runtime, lifecycle management and execution controls. Completion requires validating the component checklist below and addressing essential gaps in draft testing, configuration reproducibility, runtime reliability and dependency security.

#### Component review checklist

| # | Component | Responsibility | Status |
| --- | --- | --- | --- |
| 01 | Identity | Name, description and discipline | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 02 | Instructions | Purpose, behavior and constraints | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 03 | Model Configuration | Model selection and generation settings | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 04 | Tools | Native tools, MCP tools and capability assignments | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 05 | Versioning | Version creation, publication, activation and reproducibility | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 06 | Context | User, project and conversation context | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 07 | Runtime | Model interaction, tool calling and response handling | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 08 | Middleware | Execution interception and extensibility | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 09 | Guardrails | Execution limits, timeouts and cancellation | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 10 | Security & Authorization | Access control, isolation and authorized tool execution | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 11 | Lifecycle Management | Agent creation, configuration, availability and deletion | ![Implemented](https://img.shields.io/badge/Implemented-green) |
| 12 | Playground & Testing | Interactive execution, draft testing and behavior validation | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 13 | Execution Reliability | Error handling, failure propagation and predictable execution outcomes | ![Partial](https://img.shields.io/badge/Partial-orange) |

**Completion criteria:** Authorized users can define, configure, version, test and reliably execute agents within project and tool permission boundaries. Lifecycle rules and execution safeguards are enforced, essential gaps are resolved, and existing behavior is preserved. Any non-blocking improvements are tracked separately.

### M02 — Execution & Observability

**Outcome:** Establish reliable visibility into agent executions, their outcomes, resource consumption and operational behavior.

This milestone covers execution records, tracing, usage measurement, cost estimation and authorized operational views. Telemetry must support troubleshooting and accountability without exposing sensitive data or introducing unnecessary execution overhead.

#### Component review checklist

| # | Component | Responsibility | Status |
| --- | --- | --- | --- |
| 01 | Execution Identity | Unique execution identifier and agent, version, user and project attribution | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 02 | Execution Lifecycle | Track execution start, completion, failure and cancellation | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 03 | Execution History | Persist execution records and expose authorized history | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 04 | Execution Tracing | Correlate model calls, tool invocations and execution events | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 05 | Performance Metrics | Capture execution duration and available operation timings | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 06 | Model Usage | Capture available token usage and model attribution | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 07 | Cost Estimation | Estimate costs from available usage and pricing; distinguish unknown from zero | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 08 | Tool Invocation Tracking | Record tool identity, invocation outcome and timing | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 09 | Failure Diagnostics | Capture sanitized errors, failure categories and cancellation reasons where available | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 10 | Usage Analytics | Present real execution and usage summaries instead of demo data | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 11 | Telemetry Security & Governance | Enforce access boundaries, redaction, retention and sensitive-data protection | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |

**Completion criteria:** Authorized users can inspect successful, failed and cancelled executions with accurate agent, version, user and project attribution, correlated tool activity, timing and available model usage. Execution history and usage views use real data; cost estimates distinguish unavailable data from zero. Access boundaries, retention and redaction policies are enforced, and sensitive payloads are not recorded by default.

### M03 — Conversations & Sessions

**Outcome:** Enable continuous, resumable interactions with specialized agents through secure, persistent conversations and managed runtime sessions.

This milestone covers server-owned conversation history, session continuity, bounded conversational context and authorized history management. Conversations preserve the interaction record; sessions manage runtime continuity without requiring a permanently running agent. Persistent conversations do not imply long-term agent memory.

#### Component review checklist

| # | Component | Responsibility | Status |
| --- | --- | --- | --- |
| 01 | Conversation Management | Create, identify, list and resume persistent conversations | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 02 | Session Lifecycle | Manage runtime session creation, continuity and termination | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 03 | Message History | Persist ordered user and agent messages with server-owned history | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 04 | Multi-turn Interaction | Maintain conversational continuity across agent executions | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 05 | Conversation Context | Assemble bounded conversation history for each execution | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 06 | Agent & Version Continuity | Define agent association and explicit version continuity rules | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 07 | Execution Association | Associate conversation turns with execution records and outcomes | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 08 | Conversation Experience | Provide authorized conversation history, navigation and resume controls | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 09 | Concurrency & Recovery | Prevent conflicting turn updates and handle failed or interrupted turns consistently | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 10 | Ownership & Authorization | Enforce conversation ownership and user, project and agent access boundaries | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 11 | History Lifecycle & Privacy | Define retention, deletion and protection of stored conversation data | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |

**Completion criteria:** Authorized users can create, continue and resume conversations across requests and application restarts without reconstructing history manually. Messages and execution outcomes are consistently associated, agent/version continuity rules and context limits are enforced, and failed or interrupted turns are handled predictably. Conversation ownership, project isolation, retention and deletion policies protect stored information.

### M04 — Knowledge & Context Engineering

**Outcome:** Enable agents to produce grounded, context-aware responses using relevant and authorized customer, project and engineering information.

This milestone covers knowledge source access, retrieval, evidence selection and bounded context assembly. Knowledge provides accessible information; context engineering determines which information is supplied to the agent for a particular task. Select ingestion, indexing and retrieval technologies only after validating representative FDE use cases.

#### Component review checklist

| # | Component | Responsibility | Status |
| --- | --- | --- | --- |
| 01 | Knowledge Sources | Register approved documents, repositories and external information sources | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 02 | Knowledge Access & Ingestion | Access or ingest supported source content and track processing outcomes | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 03 | Knowledge Organization | Maintain source metadata, document identity and project associations | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 04 | Knowledge Indexing | Prepare searchable representations where required by validated use cases | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 05 | Knowledge Retrieval | Retrieve relevant authorized evidence using appropriate search methods | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 06 | Relevance & Ranking | Select and prioritize evidence for the current task | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 07 | Context Assembly | Combine instructions, conversation context, task inputs and retrieved evidence | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 08 | Context Budgeting | Prioritize and bound context within model and execution limits | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 09 | Grounding & Citations | Preserve provenance, cite evidence and expose unsupported claims or evidence gaps | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 10 | Knowledge Freshness & Lifecycle | Track source changes, refresh stale content and remove revoked or deleted material | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 11 | Knowledge Security & Authorization | Enforce source permissions and project isolation during access, retrieval and context assembly | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 12 | Retrieval & Context Validation | Measure relevance, grounding and context quality using representative FDE tasks | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |

**Completion criteria:** An FDE can investigate a representative customer or engineering question using authorized sources and receive relevant, source-backed findings with explicit evidence gaps. Context remains within defined limits, source provenance and freshness are visible, and unauthorized or revoked information is excluded. Retrieval and grounding quality are validated against agreed use-case-specific criteria.

### M05 — Skills & Memory

**Outcome:** Enable agents to apply reusable professional expertise and retain permitted, relevant context across FDE work.

This milestone covers skill definition, management, activation and governed memory. Skills describe reusable ways of accomplishing tasks; memory preserves useful information and experience across interactions. Neither grants additional tool permissions or bypasses project boundaries. Skill formats, assignment and versioning rules, memory scope and storage technology require agreement before implementation.

#### Component review checklist

| # | Component | Responsibility | Status |
| --- | --- | --- | --- |
| 01 | Skill Definition | Reusable instructions, procedures, references and expected outcomes | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 02 | Skill Catalog & Management | Discover, create, maintain and retire reusable skills | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 03 | Skill Versioning | Track skill revisions and reproducible published definitions | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 04 | Skill Assignment & Discovery | Associate authorized skills with agents and discover applicable skills | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 05 | Skill Activation | Select and load relevant skill instructions and resources within context limits | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 06 | Skill & Tool Integration | Guide authorized tool usage without granting additional permissions | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 07 | Memory Scope & Ownership | Define personal, agent and project memory boundaries | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 08 | Memory Capture | Capture eligible facts, preferences and experience under approved policies | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 09 | Memory Storage & Organization | Persist permitted memories with provenance and lifecycle metadata | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 10 | Memory Retrieval & Context Integration | Retrieve relevant authorized memories and incorporate them into execution context | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 11 | Memory Lifecycle & Privacy | Consent, correction, deletion, retention and access enforcement | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 12 | Skill & Memory Validation | Measure task improvement, memory relevance and unintended behavior | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |

**Completion criteria:** A representative repeatable FDE task benefits from an authorized reusable skill and relevant permitted memory, with measurable improvement against a simpler baseline. Skill selection and memory retrieval remain bounded and attributable; memory can be reviewed, corrected and deleted under agreed policies. Neither capability expands execution authority.

### M06 — Trust & Evaluation

**Outcome:** Establish measurable agent quality, enforceable action policies and explicit human control over sensitive delegated work.

This milestone extends the security and validation foundations from earlier milestones with governed approvals, attributable audit records and systematic evaluations. Evaluation evidence supports improvement and release decisions; acceptance thresholds and risk classifications require owner agreement.

#### Component review checklist

| # | Component | Responsibility | Status |
| --- | --- | --- | --- |
| 01 | Action Policies | Classify actions and enforce permission and risk-based execution rules | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 02 | Human Approval | Request explicit approval for sensitive or destructive actions | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 03 | Approval Lifecycle | Manage approval scope, expiry, rejection and cancellation | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 04 | Auditability | Record attributable policy decisions, approvals and protected action outcomes | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 05 | Security & Adversarial Validation | Test prompt injection, unauthorized actions and data leakage resistance | ![Partial](https://img.shields.io/badge/Partial-orange) |
| 06 | Evaluation Datasets | Maintain representative FDE tasks, expected outcomes and test cases | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 07 | Evaluation Execution | Run reproducible evaluations against identified agent and capability configurations | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 08 | Quality Metrics | Assess task success, grounding, tool correctness and response quality | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 09 | Operational Evaluation | Assess latency, cost, reliability and human review burden | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 10 | Regression & Comparative Evaluation | Compare versions and detect behavior regressions against baselines | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 11 | Human Review & Feedback | Capture structured human judgments and failure evidence | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |
| 12 | Acceptance Criteria & Release Gates | Apply owner-approved quality and safety thresholds to release decisions | ![Planned](https://img.shields.io/badge/Planned-lightgrey) |

**Completion criteria:** Sensitive actions cannot execute without required authorization and approvals; approval decisions and action outcomes are attributable and reviewable. Representative evaluations produce reproducible results against identified configurations, expose failure cases and regressions, and assess quality, safety, cost and human review burden against agreed criteria.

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
