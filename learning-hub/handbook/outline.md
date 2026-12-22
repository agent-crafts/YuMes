# GH-600 — 21-day learning outline and progress tracker

[Handbook index](README.md) · [Glossary](glossary.md) · [References](references.md)

## Progress snapshot

- Theory completed: 3 of 21 days (14.3%); Day 4 in progress.
- Completed daily assessments: 3 of 21; cumulative 41/42 (97.6%).
- Day 4 checkpoint: 5/6 (83.3%); excluded from cumulative daily scores.
- Current focus: Day 4, Part 9 — Atlas repository intelligence; Parts 6–8 conceptual study completed.
- Practical mastery is tracked independently from theory and quiz completion. A day is not fully mastered merely because its theory is complete.
- Study cadence: 90–120 minutes per study day; mastery takes priority over calendar deadlines.

## Learning Hub engineering track

- Foundation: [specification and agent handoff](../../learning-hub/README.md) and [Day 01 pilot data](01-agent-foundation/01-agentic-ai-fundamentals/knowledge-map.json) authored; initial UI implementation authored; build/browser/deployment pending.
- Interactive assessment engine authored: Markdown projection, deterministic scoring, feedback and browser-local attempts; verification pending. No learner scores changed.
- Knowledge maps authored for Days 02–04 from existing theory; Days 05–21 remain planned. Map source anchors checked; browser/build verification pending.
- Next: generate lockfile, validate build and browser behavior, then expand maps as lessons are authored. No change to lesson completion, lab verification or mastery.

The first discipline, [Agent Foundation](01-agent-foundation/README.md), groups Days 01 and 02. Days 03–21 retain their existing locations. Lesson and assessment progress is unchanged.

## 21-day tracker

| Day | Topic | Theory | Practical / verification |
| --- | --- | --- | --- |
| 01 | [Agentic AI Fundamentals](01-agent-foundation/01-agentic-ai-fundamentals/README.md) · [Practice](01-agent-foundation/01-agentic-ai-fundamentals/Lab.md) | Complete | Introductory example; execution unverified |
| 02 | [Agentic AI Architecture](01-agent-foundation/02-agentic-ai-architecture/README.md) · [Practice](01-agent-foundation/02-agentic-ai-architecture/Lab.md) | Complete | M1/M2 merged; live sample owner-confirmed |
| 03 | [Agentic SDLC](day03-agentic-sdlc/README.md) · [Practice](day03-agentic-sdlc/Lab.md) | Complete | CI lab merged; 59 tests passed |
| 04 | [Tool Calling And Environment](day04-tool-calling-and-environment/README.md) · [Practice](day04-tool-calling-and-environment/Lab.md) | In progress | Offline lab in PR #15; execution pending |
| 05 | [Structured Output And Validation](day05-structured-output-and-validation/README.md) · [Practice](day05-structured-output-and-validation/Lab.md) | Not started | Not started |
| 06 | [Sessions And Execution State](day06-sessions-and-execution-state/README.md) · [Practice](day06-sessions-and-execution-state/Lab.md) | Not started | Not started |
| 07 | [Memory And Context](day07-memory-and-context/README.md) · [Practice](day07-memory-and-context/Lab.md) | Not started | Not started |
| 08 | [Durable Execution And Recovery](day08-durable-execution-and-recovery/README.md) · [Practice](day08-durable-execution-and-recovery/Lab.md) | Not started | Not started |
| 09 | [Evaluation Fundamentals](day09-evaluation-fundamentals/README.md) · [Practice](day09-evaluation-fundamentals/Lab.md) | Not started | Not started |
| 10 | [Error Analysis](day10-error-analysis/README.md) · [Practice](day10-error-analysis/Lab.md) | Not started | Not started |
| 11 | [Agent Tuning](day11-agent-tuning/README.md) · [Practice](day11-agent-tuning/Lab.md) | Not started | Not started |
| 12 | [Observability And Tracing](day12-observability-and-tracing/README.md) · [Practice](day12-observability-and-tracing/Lab.md) | Not started | Not started |
| 13 | [Multi Agent Fundamentals](day13-multi-agent-fundamentals/README.md) · [Practice](day13-multi-agent-fundamentals/Lab.md) | Not started | Not started |
| 14 | [Orchestration Patterns](day14-orchestration-patterns/README.md) · [Practice](day14-orchestration-patterns/Lab.md) | Not started | Not started |
| 15 | [Handoffs And Shared State](day15-handoffs-and-shared-state/README.md) · [Practice](day15-handoffs-and-shared-state/Lab.md) | Not started | Not started |
| 16 | [Team Workflow Integration](day16-team-workflow-integration/README.md) · [Practice](day16-team-workflow-integration/Lab.md) | Not started | Not started |
| 17 | [Guardrails And Security](day17-guardrails-and-security/README.md) · [Practice](day17-guardrails-and-security/Lab.md) | Not started | Not started |
| 18 | [Human Oversight And Accountability](day18-human-oversight-and-accountability/README.md) · [Practice](day18-human-oversight-and-accountability/Lab.md) | Not started | Not started |
| 19 | [Integrated YuMes Capstone](day19-integrated-yumes-capstone/README.md) · [Practice](day19-integrated-yumes-capstone/Lab.md) | Not started | Not started |
| 20 | [Exam Review And Practice](day20-exam-review-and-practice/README.md) · [Practice](day20-exam-review-and-practice/Lab.md) | Not started | Not started |
| 21 | [Final Assessment And Retrospective](day21-final-assessment-and-retrospective/README.md) · [Practice](day21-final-assessment-and-retrospective/Lab.md) | Not started | Not started |

Days 5–21 are a proposed learning sequence, not an official exam schedule or a commitment to new YuMes architecture. Refine it against the official GH-600 study guide and verified business needs.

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


### Day 3
- [x] Agentic SDLC, decomposition, acceptance criteria and quality gates
- [x] Atlas, Forge and Sentinel configured
- [x] CI implementation (PR #13, issue #11 closed)
- [x] CI evidence — 59 passed, zero skipped, seven PostgreSQL repository tests
- [x] Practical lab documented (PR #14)
- [ ] Independently verify branch protection enforcement and final merged revision
- [x] [Lab](day03-agentic-sdlc/Lab.md)
- [x] [Daily Assessment](day03-agentic-sdlc/assessment.md)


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
- [ ] [Lab](day04-tool-calling-and-environment/Lab.md)
- [ ] [Daily Assessment](day04-tool-calling-and-environment/assessment.md)


### Day 5
- [ ] [Theory](day05-structured-output-and-validation/README.md)
- [ ] [Lab](day05-structured-output-and-validation/Lab.md)
- [ ] [Daily Assessment](day05-structured-output-and-validation/assessment.md)

### Day 6
- [ ] [Theory](day06-sessions-and-execution-state/README.md)
- [ ] [Lab](day06-sessions-and-execution-state/Lab.md)
- [ ] [Daily Assessment](day06-sessions-and-execution-state/assessment.md)

### Day 7
- [ ] [Theory](day07-memory-and-context/README.md)
- [ ] [Lab](day07-memory-and-context/Lab.md)
- [ ] [Daily Assessment](day07-memory-and-context/assessment.md)

### Day 8
- [ ] [Theory](day08-durable-execution-and-recovery/README.md)
- [ ] [Lab](day08-durable-execution-and-recovery/Lab.md)
- [ ] [Daily Assessment](day08-durable-execution-and-recovery/assessment.md)

### Day 9
- [ ] [Theory](day09-evaluation-fundamentals/README.md)
- [ ] [Lab](day09-evaluation-fundamentals/Lab.md)
- [ ] [Daily Assessment](day09-evaluation-fundamentals/assessment.md)

### Day 10
- [ ] [Theory](day10-error-analysis/README.md)
- [ ] [Lab](day10-error-analysis/Lab.md)
- [ ] [Daily Assessment](day10-error-analysis/assessment.md)

### Day 11
- [ ] [Theory](day11-agent-tuning/README.md)
- [ ] [Lab](day11-agent-tuning/Lab.md)
- [ ] [Daily Assessment](day11-agent-tuning/assessment.md)

### Day 12
- [ ] [Theory](day12-observability-and-tracing/README.md)
- [ ] [Lab](day12-observability-and-tracing/Lab.md)
- [ ] [Daily Assessment](day12-observability-and-tracing/assessment.md)

### Day 13
- [ ] [Theory](day13-multi-agent-fundamentals/README.md)
- [ ] [Lab](day13-multi-agent-fundamentals/Lab.md)
- [ ] [Daily Assessment](day13-multi-agent-fundamentals/assessment.md)

### Day 14
- [ ] [Theory](day14-orchestration-patterns/README.md)
- [ ] [Lab](day14-orchestration-patterns/Lab.md)
- [ ] [Daily Assessment](day14-orchestration-patterns/assessment.md)

### Day 15
- [ ] [Theory](day15-handoffs-and-shared-state/README.md)
- [ ] [Lab](day15-handoffs-and-shared-state/Lab.md)
- [ ] [Daily Assessment](day15-handoffs-and-shared-state/assessment.md)

### Day 16
- [ ] [Theory](day16-team-workflow-integration/README.md)
- [ ] [Lab](day16-team-workflow-integration/Lab.md)
- [ ] [Daily Assessment](day16-team-workflow-integration/assessment.md)

### Day 17
- [ ] [Theory](day17-guardrails-and-security/README.md)
- [ ] [Lab](day17-guardrails-and-security/Lab.md)
- [ ] [Daily Assessment](day17-guardrails-and-security/assessment.md)

### Day 18
- [ ] [Theory](day18-human-oversight-and-accountability/README.md)
- [ ] [Lab](day18-human-oversight-and-accountability/Lab.md)
- [ ] [Daily Assessment](day18-human-oversight-and-accountability/assessment.md)

### Day 19
- [ ] [Theory](day19-integrated-yumes-capstone/README.md)
- [ ] [Lab](day19-integrated-yumes-capstone/Lab.md)
- [ ] [Daily Assessment](day19-integrated-yumes-capstone/assessment.md)

### Day 20
- [ ] [Theory](day20-exam-review-and-practice/README.md)
- [ ] [Lab](day20-exam-review-and-practice/Lab.md)
- [ ] [Daily Assessment](day20-exam-review-and-practice/assessment.md)

### Day 21
- [ ] [Theory](day21-final-assessment-and-retrospective/README.md)
- [ ] [Lab](day21-final-assessment-and-retrospective/Lab.md)
- [ ] [Daily Assessment](day21-final-assessment-and-retrospective/assessment.md)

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


## Exam objective alignment

The following study-day mapping is provisional; official exam objectives take precedence.

| Domain | Exam weight | Study days |
| --- | --- | --- |
| Agent architecture and SDLC | 15–20% | 1–3 |
| Tool use and environment interaction | 20–25% | 4–5 |
| Memory, state and execution | 10–15% | 6–8 |
| Evaluation, error analysis and tuning | 15–20% | 9–12 |
| Multi-agent orchestration | 15–20% | 13–16 |
| Guardrails and accountability | 10–15% | 17–19 |
| Cross-domain review | — | 20–21 |

## Tracking rules

Update the tracker after each lesson, lab, assessment or verified milestone. Mark theory, implementation and verification separately. Record actual assessment scores, PRs and evidence; never infer successful execution from code creation. Keep future days explicitly planned until work begins. Keep scenario-based questions in daily assessment.md files; track completion without daily scores. Do not merge changes before successful CI and owner authorization.
