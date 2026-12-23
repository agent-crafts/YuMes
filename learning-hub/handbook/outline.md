# YuMes — learning outline and progress tracker

[Handbook index](README.md) · [Glossary](glossary.md) · [References](references.md)

## Progress snapshot

- Theory completed: 2 of 7 lessons (28.6%); Agent Identity, Agent Definition & Instructions, and Tool Calling & Environment in progress.
- Completed assessments: 2 of 7; historical cumulative including the removed Agent Identity assessment: 41/42 (97.6%).
- Tool Calling & Environment checkpoint: 5/6 (83.3%); excluded from cumulative assessment scores.
- Current focus: Tool Calling & Environment, Part 9 — Atlas repository intelligence; Parts 6–8 conceptual study completed.
- Practical mastery is tracked independently from theory and quiz completion. A topic is not fully mastered merely because its theory is complete.
- Study cadence: 90–120 minutes per study session; mastery takes priority over calendar deadlines.

## Learning Hub engineering track

- Foundation: [specification and agent handoff](../../learning-hub/README.md) and [Agentic AI Fundamentals pilot data](01-agent-foundation/agentic-ai-fundamentals/knowledge-map.json) authored; initial UI implementation authored; build/browser/deployment pending.
- Interactive assessment engine authored: Markdown projection, deterministic scoring, feedback and browser-local attempts; verification pending. No learner scores changed.
- Knowledge maps authored for Agent Identity, Agent Definition & Instructions, and Tool Calling & Environment from existing theory; later topics remain planned. Map source anchors checked; browser/build verification pending.
- Next: generate lockfile, validate build and browser behavior, then expand maps as lessons are authored. No change to lesson completion, lab verification or mastery.

The first discipline, [Agent Foundation](01-agent-foundation/README.md), contains the foundational topics. Seven Agent Foundation topics are listed, including Agent Identity and Agent Definition & Instructions. Lesson and assessment progress is unchanged.

## Topic tracker

| Topic | Theory | Practical / verification |
| --- | --- | --- |
| [Agentic AI Fundamentals](01-agent-foundation/agentic-ai-fundamentals/README.md) · [Practice](01-agent-foundation/agentic-ai-fundamentals/Lab.md) | Complete | Introductory example; execution unverified |
| [Agentic AI Architecture](01-agent-foundation/agentic-ai-architecture/README.md) · [Practice](01-agent-foundation/agentic-ai-architecture/Lab.md) | Complete | M1/M2 merged; live sample owner-confirmed |
| [Agent Identity](01-agent-foundation/agent-identity/README.md) · [Practice](01-agent-foundation/agent-identity/Lab.md) | In progress | Planned |
| [Agent Definition & Instructions](01-agent-foundation/agent-definition-and-instructions/README.md) · [Practice](01-agent-foundation/agent-definition-and-instructions/Lab.md) | In progress | Planned |
| [Tool Calling And Environment](01-agent-foundation/tool-calling-and-environment/README.md) · [Practice](01-agent-foundation/tool-calling-and-environment/Lab.md) | In progress | Offline lab in PR #15; execution pending |
| [Structured Output And Validation](01-agent-foundation/structured-output-and-validation/README.md) · [Practice](01-agent-foundation/structured-output-and-validation/Lab.md) | Not started | Not started |
| [Guardrails And Security](01-agent-foundation/guardrails-and-security/README.md) · [Practice](01-agent-foundation/guardrails-and-security/Lab.md) | Not started | Not started |

The next two topics are a proposed learning sequence, not a commitment to new YuMes architecture. Refine it against the [product roadmap](../../ROADMAP.md) and verified business needs.

## Detailed topic tracking

### Agentic AI Fundamentals
- [x] Agentic AI, assistants, workflows and agents
- [x] Runtime, context, memory, state and execution loop
- [x] ReAct, planning, evaluation and autonomy
- [x] Human oversight and GitHub Copilot fundamentals
- [ ] Independently verify introductory code examples
- [ ] [Lab](01-agent-foundation/agentic-ai-fundamentals/Lab.md)
- [x] [Assessment](01-agent-foundation/agentic-ai-fundamentals/assessment.md)


### Agentic AI Architecture
- [x] Runtime controller, control/data planes and lifecycle
- [x] FSM, orchestration, structured plans and tool contracts
- [x] Dependency injection, recovery, retries and idempotency
- [x] YuMes runtime foundation and OpenAI sample (PRs #7–8)
- [x] Owner-confirmed live inference
- [ ] Revisit structured plan validation error
- [x] [Lab](01-agent-foundation/agentic-ai-architecture/Lab.md)
- [x] [Assessment](01-agent-foundation/agentic-ai-architecture/assessment.md)



### Agent Identity
- [ ] Part 1 — Agent identity fundamentals (authored; learner review pending)
- [ ] Part 2 — Identity and configuration boundaries (authored; learner review pending)
- [ ] Part 3 — Ownership, scope and trust (authored; learner review pending)
- [ ] Part 4 — Identity modeling and anti-patterns (authored; learner review pending)
- [ ] Part 5 — YuMes architecture (authored; learner review pending)
- [ ] [Lab](01-agent-foundation/agent-identity/Lab.md)
- [ ] [Assessment](01-agent-foundation/agent-identity/assessment.md)

### Agent Definition & Instructions
- [ ] Part 1 — What does an agent definition describe? (authored; learner review pending)
- [ ] Part 2 — Writing instructions Atlas can follow (authored; learner review pending)
- [ ] [Lab](01-agent-foundation/agent-definition-and-instructions/Lab.md)
- [ ] [Assessment](01-agent-foundation/agent-definition-and-instructions/assessment.md)

### Tool Calling & Environment
- [x] Part 1 — Environment, tools, discovery and selection
- [x] Part 2 — Contracts, JSON Schema, binding and validation
- [x] Part 3 — Invocation, middleware and execution context
- [x] Part 4 — Native function anatomy theory
- [x] Part 5 — MCP architecture, primitives, lifecycle and transports
- [ ] Part 5 assessment
- [ ] Verify native function lab build and execution
- [x] Part 6 — External systems integration
- [x] Part 7 — Tool security and authorization
- [x] Part 8 — Reliability and error recovery
- [ ] Part 9 — Atlas reads real GitHub issue and repository context
- [ ] Part 10 — Integrated verification and mastery assessment
- [ ] Part 11 — YuMes architecture (initial inspection complete; final synthesis after integration verification)
- Session conceptual checkpoints: Part 6 4/4, Part 7 5/5, Part 8 8/8 (17/17; not a completed assessment). Advanced reliability solution was explained, not independently demonstrated. Part 5 assessment and practical verification remain pending. M3 enterprise integration in draft PR #34 on `feature/m3-enterprise-tool-integration`. Connection definition, bearer credential provider contract and endpoint-bound per-request authentication handler authored; authenticated factory transport and credential-aware run-scoped client cache authored; tool definitions, credential-isolated resolver discovery cache and runtime scoped provider resolution wired; standalone authenticated discovery wired through the shared client scope; host-configuration credential provider and explicit user/agent/tool grant selection and recheck authored; initial connection and bearer transport regression tests authored; CI on 4f768af reported 141 passing tests, zero skipped, including seven PostgreSQL repository tests. Learning Hub stale architecture anchor fixed in 6a39b5d. Authenticated argument authorization and conservative GitHub repository read policy plus seven policy tests authored; new revision verification, actual GitHub tool contract verification, authenticated application discovery, reliability policies, remaining tests and live verification pending. Owner requires complete authenticated MCP management through the existing UI (credential creation, rotation, revocation, authenticated discovery/import, Try Now, permissions and Playground). Server-bound credential store contract authored; encrypted persistence, UI wiring and verification pending.
- [ ] Synchronize PR #15 with main and verify CI before authorized merge
- [ ] [Lab](01-agent-foundation/tool-calling-and-environment/Lab.md)
- [ ] [Assessment](01-agent-foundation/tool-calling-and-environment/assessment.md)


### Structured Output & Validation
- [ ] [Theory](01-agent-foundation/structured-output-and-validation/README.md)
- [ ] [Lab](01-agent-foundation/structured-output-and-validation/Lab.md)
- [ ] [Assessment](01-agent-foundation/structured-output-and-validation/assessment.md)












### Agent Security & Guardrails
- [ ] [Theory](01-agent-foundation/guardrails-and-security/README.md)
- [ ] [Lab](01-agent-foundation/guardrails-and-security/Lab.md)
- [ ] [Assessment](01-agent-foundation/guardrails-and-security/assessment.md)





## YuMes milestone tracking

| Milestone | Status |
|---|---|
| M1 — Architectural foundation | Merged in PR #7 |
| M2 — Agent execution | Foundation in PR #7; Playground and rich responses merged in PR #9; console live execution owner-confirmed; 59 automated tests passed in CI run #3; browser regression verification pending |
| M3 — Tool calling | In progress; theory and offline experiment in PR #15; production integration pending |
| M4 — Structured output | Planned |
| M5 — Sessions | Planned |
| M6 — Memory | Planned |
| M7 — Observability | Planned |
| M8 — Multi-agent orchestration | Planned |
| M9 — Governance | Planned |
| M10 — YuMes integration | Planned |


## Tracking rules

Update the tracker after each lesson, lab, assessment or verified milestone. Mark theory, implementation and verification separately. Record actual assessment scores, PRs and evidence; never infer successful execution from code creation. Keep future topics explicitly planned until work begins. Keep scenario-based questions in assessment.md files; track completion without individual assessment scores. Do not merge changes before successful CI and owner authorization.
