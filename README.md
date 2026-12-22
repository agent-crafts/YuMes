# YuMes . FDE

**The agentic solution for Forward Deployed Engineers (FDEs).**

YuMes helps FDEs turn customer problems into measurable business outcomes through collaborative intelligence, a coordinated workforce of specialized AI agents, and an integrated work environment.

## Product definition

The first version is designed for an individual FDE working with customers. The long-term product scope spans the full customer engagement lifecycle. Support for FDE teams and organizations may evolve later; it is not a V1 commitment.

YuMes combines three complementary capabilities:

- **Intelligence:** research, analyze, challenge assumptions, compare alternatives and support decisions.
- **Digital workforce:** coordinate specialized agents to plan and perform delegated work using authorized tools.
- **Operating environment:** organize customer context, engagements, projects, knowledge, decisions, workflows and deliverables.

The FDE sets objectives, collaborates on plans, delegates bounded work, reviews evidence and retains accountability for decisions and commitments. Agents can propose alternatives and execute approved work within explicit permissions, budgets and stopping conditions. Sensitive actions, external commitments and production changes require appropriate human approval.

> Think with me. Challenge me. Work for me. Never replace my judgment.

## End-to-end professional scope

The following are target product capabilities, not a list of implemented features or V1 commitments.

| Lifecycle | Intended support |
| --- | --- |
| Customer intelligence | Company, industry, domain, stakeholder and technology research |
| Discovery and consulting | Meeting preparation, problem framing, requirements, constraints and open questions |
| Business and strategy | Opportunity analysis, feasibility, cost-benefit assumptions, baseline, success metrics and business case |
| Product and solution design | Prioritization, scope, alternatives, acceptance criteria and solution proposals |
| Architecture | System and AI design, integration, security, trade-offs and decision records |
| Engineering | Prototypes, implementation, integration, tests and independent review |
| Deployment and operations | Production readiness, approved rollout, reliability and operational feedback |
| Production Engineering | Post-deployment monitoring, incident triage, troubleshooting, root cause analysis, performance optimization, reliability improvements and continuous production support |
| Adoption and value realization | Adoption, feedback, measured outcomes and next opportunities |

Knowledge, communication, delivery coordination, security, governance, quality and evidence management apply across the lifecycle.

```mermaid
flowchart TD
    H["Human FDE: objectives, judgment, approvals"] <--> Y["YuMes: collaborative intelligence and digital workforce"]
    Y --> D["Discover and understand"]
    D --> S["Design and validate"]
    S --> B["Build and deploy"]
    B --> P["Operate and improve production"]
    P --> V["Adopt and measure"]
    V --> D
    Y <--> C["Customer context, knowledge, decisions and evidence"]
    Y <--> I["Authorized integrations and external tools"]
    V --> O["Customer business outcomes"]
```

## System boundary

YuMes is a hybrid solution: it owns the FDE work experience, context and agent coordination while integrating with specialized systems for execution.

| YuMes-owned target capabilities | External systems of record and execution |
| --- | --- |
| Customer and engagement context, knowledge and memory | CRM, approved documents and customer data sources |
| Agent configuration, delegated missions and workflow state | External services exposed through authorized APIs and MCP |
| Decision, approval, evidence and artifact tracking | Repositories, issue trackers and document systems |
| FDE work overview and value assessment | CI/CD, cloud environments, operational telemetry and business metrics |

Specific integrations and the exact ownership of synchronized records remain design decisions. YuMes should not recreate GitHub, Jira, a full CRM, an IDE or a cloud management platform.

## Product principles

- Human-led, collaborative intelligence rather than unsupervised autonomy.
- Customer outcomes before agent activity or generated output volume.
- Evidence-backed findings: distinguish verified facts, assumptions and missing information.
- Explicit authorization, customer/project data isolation, least privilege and auditability; permissions are enforced by the application, not merely by prompts.
- Reuse existing tools and engineering foundations; prefer bounded, verifiable workflows over unnecessary multi-agent complexity.
- Evaluate usefulness against simpler alternatives through outcome quality, time-to-deliverable, rework, cost and human review burden.

## Product decision register

| ID | Decision | Status |
| --- | --- | --- |
| PD-001 | Specialized FDE product | Agreed |
| PD-002 | FDE solution, combining assistance, workforce and work management | Agreed |
| PD-003 | Individual FDE as the primary persona for V1 | Agreed |
| PD-004 | Collaborative intelligence as the human-agent operating model | Agreed |
| PD-005 | End-to-end FDE lifecycle as the target product scope | Agreed |
| PD-006 | Hybrid solution with native FDE capabilities and external integrations | Agreed |

## Open product decisions

The recommended customer-and-engagement-centric work model (PD-007) remains unapproved. Detailed V1 workflows, acceptance criteria, domain entities, agent taxonomy, integration choices, ownership rules, security policies, implementation architecture and delivery schedule require subsequent decisions. The lifecycle above describes the product direction, not a commitment to ship every capability in V1.

The earlier [personal-agent team collaboration concept](YuMes.md) is retained for historical reference, not as the current product direction.

## Existing engineering foundation

YuMes uses .NET 10, ASP.NET Core MVC, PostgreSQL, Microsoft Agent Framework, and Microsoft.Extensions.AI. Its reusable agent runtime separates application-facing contracts from framework and provider implementation details.

The following diagram represents the earlier engineering-runtime target. It remains a foundation for the FDE product, not the complete FDE solution or a claim of implemented capabilities.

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

The diagram includes both existing execution primitives and planned capabilities. See the [SDK documentation](sdk/README.md) and [project integrations](docs/project-integrations.md) for current tool and structured-output foundations; persistent memory and durable orchestration remain future work. Human approvals and least-privilege access must be enforced before sensitive operations are enabled.

## Engineering progress

The existing engineering and learning roadmap remains in place. See [Agentic Mastery Progress](docs/Agentic_Mastery_Progress.md) for the current capability gaps, evidence and milestones. The reusable [YuMes.Agentic SDK](sdk/README.md) remains independent of the FDE product. The new product definition does not authorize changes to the runtime, persistence model or existing engineering milestones.

The original engineering reference use case, [Issue #11 — Establish continuous integration for YuMes](https://github.com/agent-crafts/YuMes/issues/11), remains an engineering example rather than a definition of the FDE product.

Agent Studio continues to configure agents and their versions; Office and Team Directory represent operational team concepts. Their evolution into the FDE work environment requires separate product and engineering decisions.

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
