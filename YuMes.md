# YuMes — Product Vision

YuMes is an agentic solution designed to empower Forward Deployed Engineers (FDEs) across their entire work lifecycle.

It combines collaborative intelligence, a specialized digital workforce, and a unified operating environment to help FDEs understand customers, solve complex problems, make informed decisions, and deliver meaningful outcomes.

YuMes is centered around the individual engineer, helping them think, learn, plan, execute, and continuously improve. As FDEs work together, these same capabilities extend across the team, enabling shared intelligence, coordinated execution, and continuity of work while respecting individual privacy and access boundaries.

**Empowering individuals and enabling collective intelligence.**

The [product definition](README.md#product-definition) provides the current product direction. This vision describes intended experiences, not a claim of implemented capabilities or an approved MVP scope.

## The problem

FDEs work across customer discovery, business consulting, solution design, engineering, delivery, and operations. They must continually learn, reconstruct context, evaluate trade-offs, and balance competing commitments.

Important knowledge is often scattered across conversations, documents, repositories, and work systems. As more people collaborate, dependencies and conflicting assumptions become harder to discover, and teams spend additional effort finding information and collecting updates.

YuMes aims to reduce that friction while strengthening the engineer's judgment and ability to deliver customer value.

## Core capabilities

| Capability | Intended value |
| --- | --- |
| Collaborative intelligence | Research, analyze, challenge assumptions, explore alternatives, and support learning and decisions. |
| Digital workforce | Delegate bounded work to specialized agents with explicit permissions, budgets, and stopping conditions. |
| Operating environment | Bring customer context, knowledge, decisions, work, commitments, and evidence together, with authorized collaboration when working with others. |

The FDE remains accountable for decisions and outcomes. YuMes should think with the engineer, challenge assumptions, and perform delegated work without replacing human judgment.

## FDE work lifecycle

![YuMes FDE lifecycle](docs/images/agentic/yumes-fde-lifecycle.svg)

The target experience spans customer intelligence, discovery and consulting, business strategy, product and solution design, architecture, engineering, deployment and operations, production engineering, and adoption and value realization.

## The YuMes experience

### Personal intelligence and execution

An FDE works with YuMes to understand problems, retrieve relevant context, develop solutions, delegate work, review evidence, and reflect on outcomes. The solution helps the engineer build reusable professional knowledge and maintain continuity across customer engagements and daily work.

Specialized agents can assist with different responsibilities without requiring the FDE to hand over ownership of decisions. The exact agent taxonomy and interaction model remain open decisions.

### Shared intelligence and collaboration

When FDEs work together, their individual work experiences can connect through authorized shared knowledge, decisions, updates, and commitments. The same intelligence and execution capabilities help colleagues understand dependencies, coordinate work, and obtain useful context without unnecessary interruptions.

A possible collaboration model is for each person to interact with a personal agent that can request permitted context from other agents and approved work sources. This is an illustrative experience, not a required agent ownership model or implementation architecture.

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

Agents can combine permitted information with the requester's context, identify missing evidence, and explain what needs human confirmation. Shared context does not imply unrestricted access to private conversations.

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

### Responsibilities

| Responsibility | Intended value |
| --- | --- |
| Remember | Retain and retrieve relevant context, decisions, and commitments. |
| Assist | Help people understand, plan, learn, and complete work. |
| Track | Surface progress, dependencies, risks, and blockers from evidence. |
| Represent | Provide authorized professional context without claiming to speak for a person. |
| Collaborate | Request permitted information and help coordinate work. |

## Daily use cases

- **Understand the customer:** prepare discovery sessions, synthesize context, identify unknowns, and formulate useful questions.
- **Develop a solution:** explore alternatives, challenge assumptions, evaluate trade-offs, and document decisions.
- **Deliver work:** plan implementation, delegate bounded engineering tasks, review outputs, and track commitments.
- **Operate and improve:** investigate issues, assess risks, prepare operational actions, and connect outcomes to customer value.
- **Learn and resume work:** identify knowledge gaps, recall decisions, reflect on outcomes, and pick up outstanding tasks.
- **Coordinate with colleagues:** retrieve permitted context about changes, dependencies, and commitments before interrupting teammates.
- **Understand delivery readiness:** consolidate authorized evidence about progress, blockers, risks, and missing information for the people responsible for delivery.
- **Maintain knowledge continuity:** recover shared decisions and their sources when colleagues are unavailable.

Proactive notifications about dependencies or conflicts are a possible future capability, subject to separately agreed policies and validation.

## Trust and human control

YuMes should be a helpful work companion, not a surveillance mechanism.

- Humans retain responsibility for decisions, commitments, and sensitive actions.
- Personal context, shared knowledge, and authorized managerial information remain distinct. A manager's role does not automatically grant access to private conversations.
- Agents respect identity, customer, project, resource, and tool permissions. Agent-to-agent requests must not bypass access controls.
- People should understand what context is retained and shared, subject to agreed organizational data policies.
- Outputs distinguish evidence, assumptions, uncertainty, and missing or stale information. Agents must not fabricate completion, commitments, approvals, or statements on behalf of people.
- Delegated execution requires appropriate permissions, approvals, traceability, budgets, and stopping conditions.

## Success criteria

YuMes should demonstrate practical value in real work:

- Better-informed decisions and stronger professional capabilities.
- Less time spent reconstructing context, preparing work, and performing repetitive tasks.
- Useful, verifiable delegated outcomes within acceptable cost and risk.
- Regular use by FDEs to learn, resume, and complete work.
- Reliable, source-backed shared context and fewer unnecessary interruptions as collaboration expands.
- Trustworthy privacy boundaries and improved coordination across people.

These outcomes can be evaluated through task completion, answer accuracy and freshness, time to locate context, user trust, and cost per successful task. No improvement is claimed yet.

## Product evolution

YuMes starts by validating its value for an individual FDE in real daily work. As that foundation matures, the same capabilities can extend to teams through shared context, coordinated execution, and authorized collaboration. Broader organizational use can build on those capabilities as needs emerge.

The existing agent runtime, Agent Studio, project membership, Team Directory, and tool management provide relevant foundations. See the [SDK documentation](sdk/README.md) and [Agentic Mastery Progress](docs/Agentic_Mastery_Progress.md).

A public demo could illustrate the individual FDE experience with fictional customer and delivery context, and later demonstrate collaboration using synthetic teammate data. Visitor conversations and usage must remain isolated; provisioning, access, and usage limits require separate decisions.

The primary work model, detailed MVP scope, agent taxonomy, memory and sharing policies, orchestration, architecture, evaluation thresholds, and implementation schedule remain open decisions. The full vision is not an approved implementation scope.
