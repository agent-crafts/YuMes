# YuMes — Product vision and evolution

YuMes is an agentic operating system designed to help Forward Deployed Engineers (FDEs) become more effective across their work lifecycle. It starts with the individual FDE and evolves into a collaborative environment for teams.

**Empower the individual. Connect the team.**

The two visions are complementary: personal effectiveness is the foundation, and team collaboration extends that value to multiple people. The [product definition](README.md#product-definition) remains the reference for current product direction. The experiences below describe intended outcomes, not a claim of implemented capabilities or an approved MVP scope.

## Phase 1 — Individual FDE operating system

### Personal vision

YuMes starts as a personal work companion for an FDE. It helps the engineer understand customers, discover business problems, evaluate solutions, design and deliver software, operate systems, and realize customer value. The goal is not simply to automate tasks, but to help the FDE become better at the work: think critically, learn continuously, make informed decisions, and execute effectively.

The FDE remains accountable for decisions and outcomes. YuMes should think with the engineer, challenge assumptions, and perform delegated work without replacing human judgment.

### Core capabilities

| Capability | Intended value |
| --- | --- |
| Collaborative intelligence | Research, analyze, challenge assumptions, explore alternatives, and support learning and decisions. |
| Digital workforce | Delegate bounded work to specialized agents with explicit permissions, budgets, and stopping conditions. |
| Personal operating environment | Bring customer context, knowledge, decisions, work, commitments, and evidence together across the FDE lifecycle. |

### FDE work lifecycle

![YuMes FDE lifecycle](docs/images/agentic/yumes-fde-lifecycle.svg)

The long-term experience spans customer intelligence, discovery and consulting, business strategy, product and solution design, architecture, engineering, deployment and operations, production engineering, and adoption and value realization. This is a target lifecycle, not a commitment to implement every capability in V1.

### Daily use cases

- **Understand the customer:** prepare for discovery sessions, synthesize available context, identify unknowns, and formulate useful questions.
- **Develop a solution:** explore options, challenge assumptions, evaluate trade-offs, and document decisions with evidence.
- **Deliver work:** plan implementation, delegate bounded engineering tasks, review outputs, and track dependencies and commitments.
- **Operate and improve:** investigate issues, assess risks, prepare operational actions, and connect delivery outcomes to customer value.
- **Learn and grow:** identify knowledge gaps, reflect on decisions, and build reusable professional knowledge through real work.

### Trust and human control

The FDE controls sensitive actions and remains responsible for decisions. Customer and project context must respect access boundaries. Agent outputs should distinguish evidence, assumptions, and uncertainty; delegated execution requires appropriate permissions, approvals, and traceability.

### What we want to validate first

- Does YuMes help an individual FDE understand problems and make better-informed decisions?
- Does it reduce time spent reconstructing context, preparing work, and performing repetitive tasks?
- Does delegated work produce useful, verifiable outcomes within acceptable cost and risk?
- Does the FDE return to YuMes in daily work and develop stronger professional capabilities?

The immediate priority is to validate individual FDE value through real work. The primary work model, detailed MVP scope, agent taxonomy, architecture, and implementation schedule remain separate decisions.

---

## Phase 2 — FDE team collaboration

### Team vision

YuMes connects a real team through personal AI agents. Each person works with an agent that helps them remember decisions, retrieve work context, and keep track of commitments and progress.

With permission, these agents share relevant team knowledge and coordinate across members. This helps a teammate get context before asking a colleague, and helps a manager see progress, blockers, and dependencies in one place.

The idea can be summarized as: **each person has an agent; the agents connect the team's work.**

```mermaid
flowchart LR
    subgraph TEAM["The team"]
        direction TB
        M1["Member 1"] <--> A1(("Personal agent"))
        M2["Member 2"] <--> A2(("Personal agent"))
        M3["Member 3"] <--> A3(("Personal agent"))
    end

    subgraph CONTEXT["Shared team context"]
        direction TB
        C["Team knowledge"]
        D["Decisions"]
        W["Work updates"]
        T["Commitments"]
        C --- D
        C --- W
        C --- T
    end

    A1 <--> C
    A2 <--> C
    A3 <--> C

    C --> R["Find answers"]
    C --> P["Track progress"]
    C --> O["Coordinate work"]

    classDef person fill:#EEF4FF,stroke:#5478B8,color:#16345C,stroke-width:2px
    classDef agent fill:#E4FAF6,stroke:#16A394,color:#07584F,stroke-width:2px
    classDef knowledge fill:#183B56,stroke:#183B56,color:#FFFFFF,stroke-width:2px
    classDef detail fill:#FFF7E8,stroke:#E5A93D,color:#593B0A
    classDef outcome fill:#F1F5F9,stroke:#718096,color:#243447

    class M1,M2,M3 person
    class A1,A2,A3 agent
    class C knowledge
    class D,W,T detail
    class R,P,O outcome

    style TEAM fill:#F8FAFC,stroke:#CBD5E1,stroke-width:1px
    style CONTEXT fill:#F0FDFA,stroke:#7DD3C7,stroke-width:2px
```

### Problem

Teams repeatedly spend time reconstructing context:

- People forget why decisions were made, what they committed to, or where they left off.
- Colleagues interrupt one another to locate information that may already exist.
- Managers manually collect status updates, dependencies and blockers across the team.
- Useful knowledge remains in individual conversations and is hard to recover when someone is unavailable.
- Dependencies and conflicting assumptions are often discovered late.

Most individual AI assistants can help with a task, but an isolated assistant does not automatically provide trustworthy, shared team context.

### The experience

Each team member primarily interacts with their own named agent. For example, a developer has a Developer's Agent, a QA engineer has a QA Agent, and the team lead has a Lead's Agent. In practice, each is associated with a particular person, not merely a generic job title.

The agents know which other agents belong to the team and what responsibilities they represent. When additional context is needed, an agent can request permitted information from a colleague's agent, combine the responses with its owner's context, and explain what still needs human confirmation.

```mermaid
flowchart LR
    subgraph PEOPLE["Your team"]
        direction TB
        DEV["Developer"]:::person
        QA["QA engineer"]:::person
        LEAD["Team lead"]:::person
    end

    subgraph PERSONAL["Personal agents"]
        direction TB
        DEV_AGENT(("Developer's agent")):::agent
        QA_AGENT(("QA agent")):::agent
        LEAD_AGENT(("Lead's agent")):::agent
    end

    DEV <--> DEV_AGENT
    QA <--> QA_AGENT
    LEAD <--> LEAD_AGENT

    DEV_AGENT <--> SHARED["Shared, permitted team context"]:::shared
    QA_AGENT <--> SHARED
    LEAD_AGENT <--> SHARED

    SHARED --> ANSWERS["Answers · progress · dependencies"]:::outcome

    classDef person fill:#EEF4FF,stroke:#5478B8,color:#16345C,stroke-width:2px
    classDef agent fill:#E4FAF6,stroke:#16A394,color:#07584F,stroke-width:2px
    classDef shared fill:#183B56,stroke:#183B56,color:#FFFFFF,stroke-width:2px
    classDef outcome fill:#FFF7E8,stroke:#E5A93D,color:#593B0A,stroke-width:2px
    style PEOPLE fill:#F8FAFC,stroke:#CBD5E1
    style PERSONAL fill:#F0FDFA,stroke:#7DD3C7
```

Each person works with their own agent. With permission, the agents share relevant work context so teammates can get answers and managers can follow progress and dependencies.

#### How a team request flows

```mermaid
flowchart LR
    subgraph PEOPLE["People"]
        direction TB
        DEV["Developer"]:::person
        QA["QA engineer"]:::person
        LEAD["Team lead"]:::person
    end

    subgraph AGENTS["Personal agents"]
        direction TB
        DA(("Developer agent")):::agent
        QAa(("QA agent")):::agent
        LA(("Lead agent")):::agent
    end

    subgraph WORK["Shared work context"]
        direction TB
        SRC["Approved work sources"]:::source
        KNOW["Decisions · updates · commitments"]:::knowledge
        PERM["Access checks + source attribution"]:::guard
        SRC --> KNOW
        KNOW --> PERM
    end

    ASK["Question or task"]:::request --> DA
    DEV <--> DA
    QA <--> QAa
    LEAD <--> LA

    DA <-->|Permitted context request| QAa
    DA <-->|Permitted context request| LA
    DA -->|Retrieve and summarize| PERM
    QAa --> PERM
    LA --> PERM
    PERM --> ANSWER["Grounded answer with sources and gaps"]:::result
    ANSWER --> NEXT["Person confirms, acts, or follows up"]:::person

    classDef person fill:#EEF4FF,stroke:#5478B8,color:#16345C,stroke-width:2px
    classDef agent fill:#E4FAF6,stroke:#16A394,color:#07584F,stroke-width:2px
    classDef source fill:#F8FAFC,stroke:#94A3B8,color:#243447
    classDef knowledge fill:#183B56,stroke:#183B56,color:#FFFFFF,stroke-width:2px
    classDef guard fill:#FFF7E8,stroke:#E5A93D,color:#593B0A
    classDef request fill:#F5F3FF,stroke:#8B78C6,color:#34265C
    classDef result fill:#EAF7EE,stroke:#5AA36B,color:#173C22,stroke-width:2px

    style PEOPLE fill:#F8FAFC,stroke:#CBD5E1
    style AGENTS fill:#F0FDFA,stroke:#7DD3C7
    style WORK fill:#F8FAFC,stroke:#CBD5E1
```

The flow shows the intended product experience: a person asks their agent, it gathers context the requester is allowed to see, and returns a grounded answer for the person to verify or act on. The diagram is conceptual; it does not prescribe an implementation or protocol.

#### Core responsibilities

| Responsibility | Intended value |
| --- | --- |
| Remember | Retain and retrieve relevant work context, decisions and commitments over time. |
| Assist | Help the owner understand, plan and complete work using appropriate tools. |
| Track | Surface progress, open items, dependencies and blockers from available evidence. |
| Represent | Provide colleagues with the owner's authorized professional context without claiming to speak for the person. |
| Collaborate | Request information from other agents and help coordinate work across the team. |

### Daily use cases

#### 1. Personal memory and execution

A developer returns to work and asks their own agent:

> Where did I stop yesterday? Why did we choose this approach? What do I still owe the team?

The agent recalls relevant available context, identifies outstanding commitments and helps the developer resume the task. It can also help draft, analyze or execute work within its granted capabilities.

#### 2. Ask about a colleague's work before interrupting them

A QA engineer asks their own agent:

> What has changed in the authentication module, and what should I test?

The QA agent obtains permitted context from the developer's agent and available work records. It explains the changes, identifies uncertainties, and points to the supporting evidence. The QA engineer can then confirm outstanding details directly with the developer instead of both people searching from scratch.

#### 3. Manager's team visibility

A team lead asks their own agent:

> Are we ready for Thursday's release? What is completed, what is blocked, and who needs help?

The lead's agent gathers authorized updates across the relevant agents and work records. It returns a unified view of progress, blockers, dependencies, risks and missing information. It distinguishes confirmed facts, reported updates and inferred risks; it does not pretend to know the exact live state when evidence is missing or stale.

#### 4. Knowledge continuity

A colleague is on leave. Another member asks their own agent about a decision the absent colleague previously documented or shared. The agent retrieves the permitted context and its sources, without requiring the colleague to be interrupted. Private conversations remain private.

#### 5. Proactive collaboration (future possibility)

An agent discovers that its owner's work depends on a change being made by another team member. It can surface the dependency or potential conflict for human coordination. Proactive and background behavior would require separately agreed policies and validation.

### Trust is part of the product

The employee should experience the agent as a helpful work companion, not a surveillance mechanism.

- Personal/private context, explicitly shared team knowledge, and authorized managerial information must remain distinct. A manager's role does not automatically grant access to an employee's private conversations.
- Agents must respect project, identity, resource and tool permissions when requesting or sharing information. An agent-to-agent request must not bypass the requesting person's access rights.
- People should understand and control what personal context is retained and what is shared, subject to agreed organizational data policies.
- Answers should identify their source, freshness and uncertainty where possible. Missing, contradictory or outdated information must be visible, not silently invented.
- Agents must not fabricate completion, commitments, approvals or statements on behalf of their owners. Humans retain responsibility for decisions and sensitive actions.

### Why YuMes?

YuMes provides an existing foundation for configuring agents and operating an engineering workspace. Agent Studio, Team Directory, project membership, the agent runtime and tool management are relevant foundations. The team vision proposes a future use of those capabilities: personal agents attached to real team members and connected through authorized collaboration.

A future implementation could become a practical enterprise use case for context and memory engineering, agent communication, project isolation, tool integration, governance and evaluation. It should build on the existing [YuMes vision](README.md) and the [Agentic Mastery Progress](docs/Agentic_Mastery_Progress.md) roadmap using MAF/MAFI-aligned capabilities.

Personal agent ownership, persistent memory, inter-agent communication and the experiences described here are proposed. Existing foundation capabilities do not establish that the complete concept is implemented or ready.

### Public demo opportunity

A future team-oriented public demo could share YuMes with a broader audience. The initial product should first demonstrate value for an individual FDE.

A candidate experience is a fictional software delivery team working on a small release. Visitors could join the demo, interact with a personal agent, ask about the work of other demo teammates, and request a consolidated team update. A predefined set of synthetic tasks, decisions and blockers would make the experience understandable immediately.

The proposal is to share demo configuration and fictional team context, not visitors' private conversations or personal data. Individual conversations and usage should be isolated, and each visitor should have a daily prompt allowance. Exact membership, personal-agent provisioning, data boundaries, allowed tools and usage limits remain open product decisions. Simulated teammate data must be clearly labeled.

The demo should validate one central idea: a personal agent connected to a team can reduce the effort of finding context and coordinating work, compared with an isolated assistant.

### What we want to validate

- Do team members return to their agents to remember and resume work?
- Can colleagues obtain useful, source-backed context before interrupting one another?
- Can a manager obtain a more complete and reliable team picture without manually collecting every update?
- Do users trust the boundaries between their private and shared knowledge?
- Does collaboration add measurable value over a single assistant with shared search?
- Can the experience provide useful results within a manageable prompt and execution budget?

A later evaluation can measure time to locate context, answer accuracy and freshness, unnecessary interruptions, status-report completeness, user trust and cost per successful task. No improvement is claimed yet.

### Open decisions

- Whether this becomes the flagship public demo or a separate enterprise product experience.
- How personal agents are associated with users and teams, and how their professional memory is created, maintained and corrected.
- Which information can be shared with colleagues or managers and how owners control sharing.
- Which existing work sources and tools should be used first.
- Whether other agents are consulted on demand only or can also proactively notify owners.
- How to measure usefulness against an isolated assistant and define a successful pilot.

No architecture, data model, orchestration pattern, implementation schedule, brand name or roadmap change is approved by this document. These are future team-product decisions, not prerequisites for the individual FDE experience.
