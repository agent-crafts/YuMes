# YuMes — five-lesson learning outline and progress tracker

[Handbook index](README.md) · [Glossary](glossary.md) · [References](references.md)

## Progress snapshot

- Theory completed: 2 of 5 days (40%); Day 4 in progress.
- Completed daily assessments: 2 of 5; historical cumulative including removed Day 03: 41/42 (97.6%).
- Day 4 checkpoint: 5/6 (83.3%); excluded from cumulative daily scores.
- Current focus: Day 4, Part 9 — Atlas repository intelligence; Parts 6–8 conceptual study completed.
- Practical mastery is tracked independently from theory and quiz completion. A day is not fully mastered merely because its theory is complete.
- Study cadence: 90–120 minutes per study day; mastery takes priority over calendar deadlines.

## Learning Hub engineering track

- Foundation: [specification and agent handoff](../../learning-hub/README.md) and [Day 01 pilot data](01-agent-foundation/01-agentic-ai-fundamentals/knowledge-map.json) authored; initial UI implementation authored; build/browser/deployment pending.
- Interactive assessment engine authored: Markdown projection, deterministic scoring, feedback and browser-local attempts; verification pending. No learner scores changed.
- Knowledge maps authored for Days 02–04 from existing theory; Days 05–21 remain planned. Map source anchors checked; browser/build verification pending.
- Next: generate lockfile, validate build and browser behavior, then expand maps as lessons are authored. No change to lesson completion, lab verification or mastery.

The first discipline, [Agent Foundation](01-agent-foundation/README.md), groups Days 01 and 02. Only the five Agent Foundation lessons remain. Lesson and assessment progress is unchanged.

## five-lesson tracker

| Day | Topic | Theory | Practical / verification |
| --- | --- | --- | --- |
| 01 | [Agentic AI Fundamentals](01-agent-foundation/01-agentic-ai-fundamentals/README.md) · [Practice](01-agent-foundation/01-agentic-ai-fundamentals/Lab.md) | Complete | Introductory example; execution unverified |
| 02 | [Agentic AI Architecture](01-agent-foundation/02-agentic-ai-architecture/README.md) · [Practice](01-agent-foundation/02-agentic-ai-architecture/Lab.md) | Complete | M1/M2 merged; live sample owner-confirmed |
| 04 | [Tool Calling And Environment](01-agent-foundation/04-tool-calling-and-environment/README.md) · [Practice](01-agent-foundation/04-tool-calling-and-environment/Lab.md) | In progress | Offline lab in PR #15; execution pending |
| 05 | [Structured Output And Validation](01-agent-foundation/05-structured-output-and-validation/README.md) · [Practice](01-agent-foundation/05-structured-output-and-validation/Lab.md) | Not started | Not started |
| 06 | [Guardrails And Security](01-agent-foundation/06-guardrails-and-security/README.md) · [Practice](01-agent-foundation/06-guardrails-and-security/Lab.md) | Not started | Not started |

Days 5–6 are a proposed learning sequence, not a commitment to new YuMes architecture. Refine it against the [product roadmap](../../ROADMAP.md) and verified business needs.

## Detailed topic tracking

### Day 1
- [x] Agentic AI, assistants, workflows and agents
- [x] Runtime, context, memory, state and execution loop
- [x] ReAct, planning, evaluation and autonomy
- [x] Human oversight and GitHub Copilot fundamentals
- [ ] Independently verify introductory code examples
- [ ] [Lab](01-agent-foundation/01-agentic-ai-fundamentals/Lab.md)
- [x] [Daily Assessment](01-agent-foundation/01-agentic-ai-fundamentals/assessment.md)


### Day 2
- [x] Runtime controller, control/data planes and lifecycle
- [x] FSM, orchestration, structured plans and tool contracts
- [x] Dependency injection, recovery, retries and idempotency
- [x] YuMes runtime foundation and OpenAI sample (PRs #7–8)
- [x] Owner-confirmed live inference
- [ ] Revisit structured plan validation error
- [x] [Lab](01-agent-foundation/02-agentic-ai-architecture/Lab.md)
- [x] [Daily Assessment](01-agent-foundation/02-agentic-ai-architecture/assessment.md)



### Day 4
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
- Session conceptual checkpoints: Part 6 4/4, Part 7 5/5, Part 8 8/8 (17/17; not a completed daily assessment). Advanced reliability solution was explained, not independently demonstrated. Part 5 assessment and practical verification remain pending. M3 enterprise integration in draft PR #34 on `feature/m3-enterprise-tool-integration`. Connection definition, bearer credential provider contract and endpoint-bound per-request authentication handler authored; authenticated factory transport and credential-aware run-scoped client cache authored; tool definitions, credential-isolated resolver discovery cache and runtime scoped provider resolution wired; standalone authenticated discovery wired through the shared client scope; host-configuration credential provider and explicit user/agent/tool grant selection and recheck authored; initial connection and bearer transport regression tests authored; CI on 4f768af reported 141 passing tests, zero skipped, including seven PostgreSQL repository tests. Learning Hub stale architecture anchor fixed in 6a39b5d. Authenticated argument authorization and conservative GitHub repository read policy plus seven policy tests authored; new revision verification, actual GitHub tool contract verification, authenticated application discovery, reliability policies, remaining tests and live verification pending. Owner requires complete authenticated MCP management through the existing UI (credential creation, rotation, revocation, authenticated discovery/import, Try Now, permissions and Playground). Server-bound credential store contract authored; encrypted persistence, UI wiring and verification pending.
- [ ] Synchronize PR #15 with main and verify CI before authorized merge
- [ ] [Lab](01-agent-foundation/04-tool-calling-and-environment/Lab.md)
- [ ] [Daily Assessment](01-agent-foundation/04-tool-calling-and-environment/assessment.md)


### Day 5
- [ ] [Theory](01-agent-foundation/05-structured-output-and-validation/README.md)
- [ ] [Lab](01-agent-foundation/05-structured-output-and-validation/Lab.md)
- [ ] [Daily Assessment](01-agent-foundation/05-structured-output-and-validation/assessment.md)












### Day 6
- [ ] [Theory](01-agent-foundation/06-guardrails-and-security/README.md)
- [ ] [Lab](01-agent-foundation/06-guardrails-and-security/Lab.md)
- [ ] [Daily Assessment](01-agent-foundation/06-guardrails-and-security/assessment.md)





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

Update the tracker after each lesson, lab, assessment or verified milestone. Mark theory, implementation and verification separately. Record actual assessment scores, PRs and evidence; never infer successful execution from code creation. Keep future days explicitly planned until work begins. Keep scenario-based questions in daily assessment.md files; track completion without daily scores. Do not merge changes before successful CI and owner authorization.
