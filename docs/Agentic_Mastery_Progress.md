# Agentic Mastery Progress

Last reviewed: 2026-12-22 | Baseline v0.2

## 1. Current status

- Engineering update (2026-12-22): Added a compact outlined FDE integration brand mark based on the supplied HQ badge reference. The icon is selectable through the shared integration picker and generated brand sprite; legacy `hq` selections now display and resolve to FDE. Tests and sprite generator were not run per instruction; Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Project-scoped Tool Profile agent lists now include only agents active in the selected project. Workspace-level profile behavior and tool assignment commands remain unchanged. Tests not run per instruction; Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Project Profile Agents and Integrations tabs now show only project-active agents and enabled integrations for managers and read-only viewers. Catalog state and management behavior are unchanged. Tests not run per instruction; Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Standardized the description-to-action spacing to 12px across Projects, Departments, Agents, Tools and Integrations empty states through the shared studio CSS, accounting for the existing 8px grid gap. No behavior or markup changes. [CI #1128](https://github.com/agent-crafts/YuMes/actions/runs/51011190115) passed on `6bc04e9`: solution build, 11 migrations and 206 tests (zero failures/skips). Live visual verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Departments empty state reuses the Agents catalog's centered primary action layout, existing department directory icon and create dialog. No business, persistence, authorization or JavaScript changes. [CI #1126](https://github.com/agent-crafts/YuMes/actions/runs/51010448399) passed on `fb55cee`: build, eleven PostgreSQL migrations and 206 tests with zero failures or skips. Live visual verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Renamed the final fresh-baseline migration from `20261217160000_initMigrations` to `20261217160000_initTeamMembers`, including the EF migration ID/class, fixture guidance and migration-order regression. Eleven-migration baseline, unchanged schema, target model and final snapshot. [CI #1124](https://github.com/agent-crafts/YuMes/actions/runs/51008790245) passed on `17fea05`: solution build, all eleven migrations on disposable PostgreSQL, and all 206 tests (zero failures/skips). Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Added explicitly labeled synthetic Agent Profile Usage and Executions previews using existing profile navigation. Usage includes overview, trends, tools, models, skills and projects; execution history includes expandable example traces and period/project/version/status filters. No telemetry service, persistence, MAF runtime, permissions or live metrics changed. Node fixture checks passed for all six usage screens, filters and execution trace rendering; .NET CI and live visual verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Extracted `tool_permissions` from initMigrations into `20261217150500_initToolPermissions`, immediately after initTools and before initProjectTools. Preserved the role constraint, unique index, cascading tool foreign key, final schema and model snapshot. Aligned intermediate target models and migration ownership/rollback regression checks. Eleven-migration fresh-database baseline only. [CI #1121](https://github.com/agent-crafts/YuMes/actions/runs/51008120440) passed on `828de30`: solution build (zero errors), all eleven migrations on disposable PostgreSQL, and all 206 tests (zero failures/skips), including migration-order and rollback checks. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Split the existing departments table from the final initMigrations into `20261217131000_initDepartments`, immediately after initUsers. Aligned intervening migration target models and migration-order/ownership regression checks; the final schema, model snapshot and team-member foreign key remain unchanged. Ten-migration fresh-database baseline only. [CI #1119](https://github.com/agent-crafts/YuMes/actions/runs/51007377025) passed on `b5c0fca`: solution build (zero errors), all ten migrations on disposable PostgreSQL, and all 206 tests (zero failures/skips), including migration order, ownership and rollback checks. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): PR #53 test contract alignment restores coverage for catalog IsActive, project-specific AgentStatus, independent version publication, scoped Playground and tool authorization, the batched repository contract and the nine-migration baseline. Prior [CI run](https://github.com/agent-crafts/YuMes/actions/runs/51003975246) failed with 23 test compilation errors; no tests ran. [CI #1116](https://github.com/agent-crafts/YuMes/actions/runs/51005712228) on `be1e23f` passed solution build (zero errors), all nine PostgreSQL migrations, 68 domain, 26 application and 57 Agentic tests; 53 integration tests passed and two failed. Fixed the remaining MCP project-agent grant fixture and Integration availability label assertions; added project Agents navigation coverage. [CI #1117](https://github.com/agent-crafts/YuMes/actions/runs/51006241936) passed on `09fcf6a`: solution build (zero errors), all nine fresh PostgreSQL migrations and all 206 tests (68 Domain, 26 Application, 57 Agentic, 55 Integration; zero failures/skips). No tests disabled; no production or CI configuration changes. Live model evaluation and demonstrated mastery remain unassessed. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): Addressed three PR #53 review comments by bulk-loading tracked tools for assignment and read-only MCP tool mappings for both agent tool queries. Removed per-item database reads; build and tests pending. Knowledge and Demonstrated Mastery unchanged.

- Goal: independently design, implement, evaluate, secure and operate enterprise agentic solutions using Microsoft Agent Framework (MAF/MAFI).
- Current learning position: GH-600 Day 4, Part 6 — External systems integration, according to the [existing learning tracker](../learning-hub/handbook/outline.md).
- Proposed next focus: L3 Context & Harness Engineering, while closing L1/L2 gaps.
- Latest engineering milestones reported in commits: Agent Studio tool management (#28), native tools and team planning (#18), December 8, 2026.
- Main gap: evidence of intelligent, reliable agent execution beyond platform management.
- Next milestone: a context-aware, instrumented MAF agent run with authorized tools, explicit context budget and repeatable evaluation.
- Assessment boundary: repository README, engineering instructions, learning tracker and recent commit metadata reviewed. Full source, runtime versions, builds and tests not independently verified. No mastery gate certified.

- Engineering update (2026-12-22): Tool and Integration profiles reuse the Agent Profile warning styling for selected-project disabled states and missing project guidance, above the profile navigation. View-only change; build and browser verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-22): PR #53 moves operational AgentStatus to the ProjectAgent association, preserving the global catalog IsActive soft deletion flag and independent version publication. Selected-project availability defaults to disabled; owner and authorized project manager can enable/disable through CQRS and the existing confirmation flow. Playground and per-tool authorization require a live agent, enabled project assignment and authorized user; Playground rejects requests after a project switch. Added the fresh-database initProjectAgents migration before initMigrations, updating the agent baseline, model snapshots and synthetic SQL fixtures. No test projects changed. [YuMes CI](https://github.com/agent-crafts/YuMes/actions/runs/50913492558) on `e705651` compiled Domain, Application, Infrastructure and Web (including Razor); solution build failed with 29 errors exclusively in unchanged test projects referencing the former Agent status/deletion properties, update signature and handler constructors. PostgreSQL migration execution and tests were skipped. Browser verification and runtime evaluation remain pending; Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): Agent Profile removes the Capabilities placeholder and adds a Tools tab with the existing sidebar tools icon. The tab lists active catalog tools assigned to the agent and links to each Tool Profile; application query owns assignment resolution. No test projects changed. Added a Tools subtitle clarifying project availability and user permission gates. UI verification and CI pending.

- Engineering update (2026-12-21): PR #53 adds Agent availability and Delete agent cards directly beneath Overview configuration, reusing the Tool/Integration responsive management grid and existing agent confirmation dialog, fallback routes and shared toast. Management tab reuses the same partial. [YuMes CI](https://github.com/agent-crafts/YuMes/actions/runs/50907771695) on `1caffdb` compiled YuMes.Web, but the solution remains blocked by the nine unchanged `DeletedAtUtc` test references. Follow-up renames Integration and Tool profile headings to Integration availability and Tool availability, retaining project-scoped actions and descriptions. No business logic, schema or test project changes. Static markup reviewed; live visual verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #53 replaces the agent deletion timestamp with an `IsActive` flag, retaining independent configuration status, audit timestamps, concurrency protection, version filtering and unique live-name behavior. Split the fresh-database baseline into initAgent (agents, versions, agent-tool assignments) immediately before initMigrations; aligned migration target models, snapshot and SQL fixtures. Test projects intentionally unchanged at owner request; existing tests refer to the removed property and prior migration sequence. [YuMes CI](https://github.com/agent-crafts/YuMes/actions/runs/50902799386) on `d760a46` failed solution compilation with nine CS1061 errors in unchanged tests referencing `DeletedAtUtc`; production projects compiled, but migrations and tests did not run. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): Agents CQRS refactor moves agent lifecycle, version selection, confirmation preparation and playground dispatch behind Mediator; Team Directory and native agent listing use the same agent query. Existing domain invariants, project/tool authorization, MAF runner contracts, routes and schema remain unchanged. Added selection and playground version-change regressions and adapted repository tests. [YuMes CI #1055](https://github.com/agent-crafts/YuMes/actions/runs/50899757694) passed on `2080cf2`: solution build, all seven migrations on disposable PostgreSQL and all 205 tests (55 integration; zero failures or skips). Local SDK and live model/MCP verification remain unavailable. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): Refactored the Tools controller to dispatch application commands and queries through Mediator. Moved catalog selection, profile assembly and agent search into application queries; preserved native registration, tool lifecycle and permission transaction behavior. Typed Razor models replace tool-specific ViewData. Added query, MVC/PostgreSQL and migration snapshot regression coverage. YuMes CI #946 passed the solution build, all six migrations against disposable PostgreSQL and all 198 tests (zero skipped). No domain or database schema changes. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 adds the Owner-only Tools section directly below Integration Overview, reuses MCP discovery/import and soft deletion, and dispatches enable/disable through the existing tool lifecycle command with transactional integration membership validation. The catalog link redirects to the profile; project navigation context is retained without changing credential selection or runtime permissions. Added MVC/PostgreSQL coverage for navigation, discovery/import, lifecycle, cross-integration rejection, antiforgery and non-owner access. CI #948 detected a test-helper compilation issue; corrected in 6691905. YuMes CI #949 passed the solution build, all six migrations against disposable PostgreSQL and all 199 tests (zero failed/skipped). Visual acceptance and live MCP verification remain pending; no schema changes. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 moves native/MCP tool availability from global Tool.Status into ProjectTool and adds project-scoped CQRS, a data-preserving PostgreSQL upgrade, and project-aware tool/integration profiles. Existing agent/user permission and MCP integration checks are retained; tool resolution and invocation revalidate project membership and active project grants. New registrations have no project grants, and native re-registration clears old grants. Added project-isolation and migration-upgrade regressions; [YuMes CI #951](https://github.com/agent-crafts/YuMes/actions/runs/50696045299) passed for `5052fce`: solution build, seven migrations on disposable PostgreSQL, and all 202 tests (55 integration, zero failed or skipped). Visual/live MCP validation pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): Owner confirmed there is no existing database to preserve. PR #52 replaces the ProjectTool upgrade with a fresh baseline: initTools creates the catalog without status, initProjectTools creates the empty association table, and all migration target models match their respective schema stages. Removed legacy backfill and downgrade conversion; fresh-schema, rollback and project-isolation regressions cover the final architecture. [YuMes CI #953](https://github.com/agent-crafts/YuMes/actions/runs/50696974659) passed for `9f404ff`: build, all seven migrations on disposable PostgreSQL and all 202 tests (55 integration; zero failures or skips). Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): Owner requires initMigrations to remain the last initialization migration. PR #52 moves initProjectTools immediately after initTools, aligns the intermediate and final migration target models with the schema stages, and preserves the final snapshot. Test projects are unchanged by explicit owner request. [YuMes CI #955](https://github.com/agent-crafts/YuMes/actions/runs/50697728619) built successfully and applied all seven migrations in the requested order on disposable PostgreSQL; 200 tests passed and two existing FreshMigrationTests failed because they assert the superseded migration ID/order. No test or controller changes made. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 enforces thin controllers for Tools, MCP servers and project MCP servers. Mediator handlers now own project scope, catalog/profile composition and filtering, tool lifecycle dispatch, registration credential preparation, discovery/import, connection-test strategy, confirmation checks and project availability/credential operations. Confirmation and mutation execute in one transaction for integration deletion/status changes. Existing HTTP routes, policies, antiforgery, ticket protection and presentation mappings remain. Tests and migrations are unchanged by owner request. [YuMes CI #957](https://github.com/agent-crafts/YuMes/actions/runs/50699107476) on `5437556` built successfully, applied all seven migrations and passed 200 of 202 tests; only the same two existing FreshMigrationTests ID/order assertions failed. No new test failures; visual/live MCP verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 gates MCP Sync / Add tools through shared application readiness rules. Authenticated sync requires configured, nonexpired credentials for the selected active workspace project; anonymous integrations remain available to owners without credentials. Both catalog/profile UI actions are disabled with actionable guidance and discovery/import handlers recheck availability on submission. Existing credential resolution semantics, authorization, tests and migrations are preserved. [YuMes CI #959](https://github.com/agent-crafts/YuMes/actions/runs/50700223581) on `bf69266` built successfully, applied all seven migrations and passed 199 of 202 tests. Two known migration ID/order assertions failed; the existing owner registration MVC test also failed because it expects a clickable sync link before credentials are added, which is now intentionally disabled. Tests remain unchanged by owner request; visual and live MCP validation pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 aligns integration profile tool cards with project profile integration cards using the shared responsive grid, identity/status treatment, and compact footer actions. Project-scoped permissions, confirmation dialogs, credential readiness, and inline refresh remain unchanged. Tests and migrations are unchanged by owner request. [YuMes CI #961](https://github.com/agent-crafts/YuMes/actions/runs/50700823783) on `cc9093f` passed the solution build and all seven migrations; 199 of 202 tests passed, with the same three existing failures (two superseded migration ID/order assertions and one legacy pre-credential sync link assertion). No new failures. Live desktop/mobile visual validation remains pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 counts active project tool grants rather than imported MCP catalog entries in both integration card lists. The query counts non-deleted MCP tools enabled for the selected project, with the shared badge explicitly showing active tools. Integration status and execution authorization remain separate. Tests and migrations unchanged by owner request. [YuMes CI #963](https://github.com/agent-crafts/YuMes/actions/runs/50701380561) on `36fc549` passed the solution build and all seven migrations; 199 of 202 tests passed, with the same three previously reported failures and no new failures. No new count-specific regression test was added by owner request; live visual validation remains pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-21): PR #52 centralizes the shared responsive profile layout in ProfileLayoutTagHelper, used by Agent, Project, Integration and Tool profiles alongside the existing shared header and navigation. Existing routes, section selection, client-side hooks, permissions and forms are retained; redundant unbalanced Agent Overview wrappers are removed. Test projects, controllers and migrations are unchanged by owner request. [YuMes CI #971](https://github.com/agent-crafts/YuMes/actions/runs/50780398057) built successfully and applied all seven migrations, resolving the previous Razor compilation failure; 195 of 202 tests passed. Three failures identified unsupported icon IDs in the previously shared navigation, corrected using existing icon IDs; the MCP tab markup retains its prior hook ordering. Two migration assertions and the pre-credential sync link assertion remain known failures. Reverification and live desktop/mobile visual validation pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-15): YuMes rebranding in PR #42 spans SDK, application, infrastructure, web, tests, documentation, Learning Hub and handbook; All three PR workflows passed and PR #42 was squash merged; repository renamed to YuMes. Five raster branding assets and release verification remain pending. Knowledge position unchanged; mastery remains unassessed.

- Engineering update (2026-12-16): Handbook relocated into `learning-hub/handbook` as the sole authored curriculum source; Learning Hub preparation, static assets, links and CI paths aligned. Validation pending. Knowledge position and mastery status unchanged.

- Engineering update (2026-12-16): Replaced Agent Studio roles with six department-aligned roles in PR #49; seed scripts, role display/search and tests updated. The fresh-database baseline creates the final role IDs directly and leaves role validation in the domain. No legacy role conversion is included because the database is new and empty.

- Engineering update (2026-12-16): Agent Studio navigation separates registered Tools from Integrations (MCP server management), retaining existing MCP routes, authorization and tool assignments. Connection/import and native registration entry points are separated; verification pending in PR #49. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-20): Added a designated project manager and project membership roles using User and Project Manager. Project management access is scoped to the designated manager and workspace owners. Verified the fresh baseline on PostgreSQL 17, manager transfer and project isolation; all 194 tests passed and EF reports no pending model changes. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-20): Split the fresh-database baseline into initProject and initProjectMcpServer immediately after initMcpServers. Updated migration target models and sequence checks. Applied all six migrations to disposable PostgreSQL 17; all 193 tests passed and EF reports no pending model changes. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-20): Added project profile side navigation for Overview, Members and Integrations, reusing integration profile layout and project integration cards. Verified all 193 tests against disposable PostgreSQL 17, including profile rendering. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-20): Added project-scoped integration activation and non-secret settings, project-manager authorization, and project-aware MCP tool checks. The initial additive migration was verified on disposable PostgreSQL 17; project isolation and MCP activation query tests passed. Runtime consumption of project settings remains unimplemented. Moved credentials and expiration to ProjectMcpServer, renamed the shared server state to IsActive, and verified project credential rotation and removal against disposable PostgreSQL. The fresh-database baseline now creates project credentials directly and uses `is_active` for the shared server. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-17): Integration registration persists server metadata and icon without credentials or network discovery. Credential storage and explicit test/discovery are separate profile actions; new servers remain disabled and the initial MCP server schema sets the default integration icon. Verification pending in PR #49. Knowledge and Demonstrated Mastery unchanged.
- Engineering update (2026-12-17): Replaced historical migration operations with four clean schema-creation migrations in order: `initUsers`, `initMcpServers`, `initTools`, `initMigrations`. Each `Up` creates the final schema directly; there are no data backfills, legacy conversions, or records to preserve. Tool links live with their dependencies in the tools and application stages. Build and fresh-database migration verification passed in CI; broader tests still have unrelated web assertion failures. No live database was modified. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-17): Added owner-authorized integration metadata editing, shared registration/edit fields, and connection-change safeguards: clear credentials, disable the integration, reject endpoint changes with live imported tools, and recheck the endpoint during import. Source and regression tests authored in PR #49; CI verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-17): Integration profile actions use inline requests for connection testing, status changes, tool discovery and import; server-rendered tools panel refreshes without document navigation. PR #49; CI and browser verification pending. Knowledge and Demonstrated Mastery unchanged.

- Engineering update (2026-12-17): Integration profile separates Overview and temporary credential connection Playground; tool management remains accessible from Tools catalog. PR #49; runtime verification pending. Knowledge and mastery unchanged.
- Engineering update (2026-12-17): Moved MCP server lifecycle commands, queries, credential validation/protection and stored credential provider into `YuMes.Application.McpServers`; updated controllers, dependency registration, Mediator discovery and tests. Tool discovery/import remains in `Tools/Mcp`. Build and CI verification pending; Knowledge and Demonstrated Mastery unchanged.

## 2. Progress legend and roadmap

K = Knowledge; E = Engineering; M = Demonstrated Mastery. U = unassessed/unknown (not necessarily absent); S = started; B = baseline implementation reported in commits; V = independently verified; P = planned. M stays U until assessment evidence exists. B is not production readiness. Levels are a proposed consolidation of the existing roadmap, not a replacement for its objectives. Security, evaluation and observability apply from the first implementation.

| Level | Scope | Current position |
|---|---|---|
| L0 | Diagnostic and software foundations | Assessment needed |
| L1 | AI and LLM foundations | Baseline to verify |
| L2 | Agents and tool engineering | Active engineering |
| L3 | Context, retrieval and harness | Proposed next focus |
| L4 | Multi-agent and distributed AI | Initial team discovery |
| L5 | Production agentic systems | Enterprise foundations only |
| L6 | Enterprise solutions and AI-native ADLC | Capstone target |

## 3. Detailed agentic mastery roadmap

The seven domains expand the maturity levels into actionable modules. L0 and L1 remain prerequisites; multimodal AI remains an additional L6 learning objective. Domain numbering indicates learning focus, not a strict dependency order. Security, evaluation and observability apply throughout.

### Module progress overview

| View | Modules |
|---|---:|
| All | 97 |
| Started | 24 |
| Remaining mastery | 97 |
| Not yet assessed or started | 73 |

| Domain | Focus | Level | All | Started | Remaining |
|---|---|---|---:|---:|---:|
| 01 | Context Engineering Mastery | L3 | 12 | 1 | 12 |
| 02 | Agent Harness Engineering | L3 | 13 | 3 | 13 |
| 03 | Advanced Tool Engineering | L2 | 14 | 8 | 14 |
| 04 | Multi-Agent Engineering | L4 | 13 | 3 | 13 |
| 05 | Durable Agent Execution | L5 | 13 | 2 | 13 |
| 06 | Agent Evaluation, Observability & Governance | L5 | 16 | 3 | 16 |
| 07 | Enterprise Agentic Solutions & ADLC | L6 | 16 | 4 | 16 |

Started means recorded K or E progress; Remaining means mastery is not verified. Module statuses are conservative mappings from existing evidence, not new assessments. U does not imply absence. A module with no evidence remains U/U/U. Learning topics define remaining scope until verified; record specific gaps and evidence as work progresses. Refresh the module overview when statuses change.

### 01. Context Engineering Mastery

**Outcome:** Context-aware Agent Runtime

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 1.1 | Context Fundamentals | Context window, quality, context rot, information density | S | U | U | Prior context learning; GH-600 Day 1 context theory |
| 1.2 | Context Architecture | System, user, session, environment and execution context | U | U | U | — |
| 1.3 | Context Assembly | Sources, composition pipeline, ordering, prioritization | U | U | U | — |
| 1.4 | Token Budget Management | Counting, allocation, reserved output tokens, overflow | U | U | U | — |
| 1.5 | Context Selection | Relevance, filtering, deduplication, ranking | U | U | U | — |
| 1.6 | Context Compaction | Truncation, summarization, rolling summaries, compression | U | U | U | — |
| 1.7 | Dynamic Instructions | Instruction composition, roles, task-specific policies | U | U | U | — |
| 1.8 | Dynamic Tool Discovery | Capability discovery, selection, progressive disclosure | U | U | U | — |
| 1.9 | Retrieval Engineering | Embeddings, semantic search, hybrid retrieval, reranking, RAG | U | U | U | — |
| 1.10 | Memory Engineering | Working, episodic, semantic and procedural memory | U | U | U | — |
| 1.11 | Context Isolation | User, agent, project, session and tenant boundaries | U | U | U | — |
| 1.12 | Context Evaluation | Relevance, groundedness, token efficiency, ablation | U | U | U | — |

**YuMes deliverable:** Reusable MAF context assembly pipeline with explicit budgets and measurable quality.

**Mastery gate:** Design, implement and evaluate context strategies under different token and task constraints.

### 02. Agent Harness Engineering

**Outcome:** Reusable Agent Harness

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 2.1 | Harness Architecture | Model-runtime separation, control plane, contracts | S | S | U | GH-600 Day 2; #18 partial runtime foundation; capability-oriented public SDK namespaces authored while preserving the contracts assembly boundary; CI verification pending |
| 2.2 | Agent Execution Loop | Reasoning, action, observation, iteration, termination | S | S | U | Day 1 execution loop theory; README reports model execution |
| 2.3 | Runtime Lifecycle | Initialization, execution, suspension, completion, cancellation | U | U | U | — |
| 2.4 | Middleware | Pre/post hooks, model and tool middleware | S | U | U | Day 4 middleware theory |
| 2.5 | Instruction Management | Identity, system instructions, dynamic configuration | U | U | U | — |
| 2.6 | Agent Skills | Definitions, discovery, activation, progressive loading | U | U | U | — |
| 2.7 | Execution Policies | Iteration and token limits, timeouts, allowed actions | U | U | U | — |
| 2.8 | Structured Outputs | JSON Schema, typed responses, validation, repair | U | U | U | — |
| 2.9 | Execution State | Run, step, session and intermediate results | U | U | U | — |
| 2.10 | Human-in-the-Loop | Approval hooks, interruption, feedback, escalation | U | U | U | — |
| 2.11 | Model Abstraction | Provider adapters, routing, fallback | U | U | U | — |
| 2.12 | Harness Extensibility | Dependency injection, plugins, extension points, contracts | U | U | U | — |
| 2.13 | Harness Testing | Mocks, loop tests, policy enforcement, integration tests | U | U | U | — |

**YuMes deliverable:** Framework-aligned reusable harness with bounded execution and extensibility.

**Mastery gate:** Build different agents on the same harness without changing core execution logic.

### 03. Advanced Tool Engineering

**Outcome:** Reliable Tool Execution Layer

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 3.1 | Tool Fundamentals | Function calling, schemas, metadata, descriptions | S | U | U | Day 4 tool contracts theory |
| 3.2 | Native Tool Engineering | Registration, discovery, argument binding, typed results | S | B | U | Day 4 native function theory; #18 |
| 3.3 | MCP Architecture | Hosts, clients, servers, capabilities, lifecycle | S | S | U | Architecture checkpoint 4/5; domain model and Agentic MCP contracts authored; SDK and trusted-endpoint factory build/test CI passed (48292165521); discovery and native contract refactor CI passed (48296192249); per-run client scope, unified resolver and MAF runtime integration CI passed (48296824458); catalog discovery/import UI and native DI-based registration with generated schema authored; server-scoped MCP names and ID-based management authored; unified Native/MCP Playground authorization and definition resolution CI passed (48310204241); stage-aware failure diagnostics authored; authorization query projection corrected; OpenAI Responses API adapter selected for reasoning with function tools; MCP server management navigation and shared catalog header, server cards and profile tabs authored; targeted invocation authorization and per-run tool call/deadline guards authored; migration and runtime verification pending |
| 3.4 | MCP Protocol | JSON-RPC, initialization, tools, resources, prompts | U | U | U | — |
| 3.5 | MCP Transports | Stdio, Streamable HTTP, SSE compatibility | S | U | U | Transport and lifecycle checkpoint 6/6; Streamable HTTP factory authored; public HTTPS outbound policy authored (DNS-pinned sockets, redirects/proxies disabled); security tests and practical verification pending |
| 3.6 | Advanced MCP | Sampling, elicitation, notifications, tasks, version compatibility | U | U | U | — |
| 3.7 | Tool Registry | Catalog, metadata, lifecycle, versioning | U | B | U | #28 catalog and lifecycle; #31 MCP persistence; M3 MCP catalog and credential writes share one transaction pattern, and discovery queries handle supplied and stored credentials independently. Live MCP verification pending. |
| 3.8 | Tool Discovery & Selection | Semantic matching, dynamic sets, relevance filtering | U | U | U | — |
| 3.9 | Tool Authorization | Least privilege, assignments, scopes, runtime enforcement | U | B | U | #28 direct assignments; runtime enforcement pending |
| 3.10 | Result Processing | Filtering, normalization, truncation, pagination, budgets | U | U | U | — |
| 3.11 | Failure Handling | Timeouts, retries, cancellation, circuit breakers, error classification | U | S | U | Prior MCP failure experiment; YuMes verification pending |
| 3.12 | Tool Security | Untrusted outputs, injection, SSRF, credential isolation | U | V | U | Stored MCP credential lookups use a fresh projected query; PostgreSQL regression verified credential rotation and removal during a run (YuMes CI 597, 2026-12-14). Mastery remains unassessed. |
| 3.13 | Tool Observability | Traces, latency, failure rates, audit records | U | U | U | Proposed per-run OpenTelemetry inspector; deferred by owner |
| 3.14 | Tool Evaluation | Selection accuracy, argument correctness, execution success | U | U | U | — |

**YuMes deliverable:** Unified authorized native and MCP execution with consistent result processing and failures.

**Mastery gate:** Integrate an external tool independently, enforce permissions and recover from realistic failures.

### 04. Multi-Agent Engineering

**Outcome:** Collaborative Agent Teams

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 4.1 | Multi-Agent Fundamentals | Single vs. multi-agent, specialization, coordination trade-offs | S | U | U | Day 1 agent fundamentals |
| 4.2 | Agent Roles & Capabilities | Responsibilities, capability contracts, discovery | U | S | U | #18 team discovery |
| 4.3 | Planning Engineering | Goal decomposition, task graphs, dependencies, validation | S | U | U | Day 1 planning theory |
| 4.4 | Dynamic Planning | Replanning, reflection, feedback-driven execution | U | U | U | — |
| 4.5 | Delegation | Assignment, capability matching, contracts | U | U | U | — |
| 4.6 | Agent Handoffs | Context and responsibility transfer, validation | U | U | U | — |
| 4.7 | Orchestration Patterns | Sequential, concurrent, hierarchical, group chat, graph-based | U | U | U | — |
| 4.8 | Agent Communication | Message contracts, shared state, blackboard patterns | U | U | U | — |
| 4.9 | A2A Protocol | Agent Cards, discovery, tasks, messages, artifacts, streaming | U | U | U | — |
| 4.10 | Distributed Agent Execution | Concurrency, coordination, backpressure, failures | U | U | U | — |
| 4.11 | Conflict Resolution | Consensus, independent review, arbitration, escalation | U | U | U | — |
| 4.12 | Multi-Agent Security | Identity, trust boundaries, delegated permissions | U | U | U | — |
| 4.13 | Multi-Agent Evaluation | Task success, coordination quality, communication overhead | U | U | U | — |

**YuMes deliverable:** Collaborative Architect, Developer, Reviewer and Project Manager workflows.

**Mastery gate:** Execute validated delegation and controlled handoffs with recovery from agent failures.

### 05. Durable Agent Execution

**Outcome:** Resilient, Recoverable Agent Runtime

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 5.1 | Execution Persistence | Run persistence, history, durable state | U | U | U | — |
| 5.2 | Session Persistence | Identity, continuity, restoration | U | U | U | — |
| 5.3 | Checkpointing | Boundaries, snapshots, serialization | U | U | U | — |
| 5.4 | Recovery & Resumption | Crash recovery, interrupted execution, resume strategies | S | U | U | Day 2 recovery theory |
| 5.5 | Idempotency | Keys, duplicate detection, side-effect protection | S | U | U | Day 2 idempotency theory |
| 5.6 | Retry Strategies | Transient failures, exponential backoff, policies | U | U | U | — |
| 5.7 | Long-Running Agents | Background execution, asynchronous tasks, scheduling | U | U | U | — |
| 5.8 | Durable Workflows | State machines, durable orchestration, graphs | U | U | U | — |
| 5.9 | Human Approval Persistence | Suspend, approve, reject, resume | U | U | U | — |
| 5.10 | Distributed Reliability | Message delivery, concurrency control, distributed locking | U | U | U | — |
| 5.11 | Compensation | Sagas, compensating actions, partial failure recovery | U | U | U | — |
| 5.12 | Execution Versioning | Agent and workflow versions, state compatibility | U | U | U | — |
| 5.13 | Durable Execution Testing | Crash simulation, replay, recovery verification | U | U | U | — |

**YuMes deliverable:** Persistent runs and workflows surviving restarts, failures and delayed approvals.

**Mastery gate:** Interrupt a workflow, restart and safely resume without duplicating completed side effects.

### 06. Agent Evaluation, Observability & Governance

**Outcome:** Production-Ready, Trustworthy Agentic Platform

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 6.1 | Evaluation Fundamentals | Objectives, metrics, success criteria | S | U | U | Day 1 evaluation theory |
| 6.2 | Evaluation Datasets | Golden datasets, synthetic scenarios, edge cases | U | U | U | — |
| 6.3 | Deterministic Evaluation | Assertions, schemas, business rules | U | U | U | — |
| 6.4 | Model-Based Evaluation | LLM-as-a-judge, rubrics, bias, calibration | U | U | U | — |
| 6.5 | Agent Trajectory Evaluation | Tool selection, intermediate steps, planning quality | U | U | U | — |
| 6.6 | Regression Evaluation | Baselines, version comparison, CI quality gates | S | U | U | Day 3 quality gate theory |
| 6.7 | Error Analysis | Failure taxonomy, root cause, tuning | U | U | U | — |
| 6.8 | Agent Observability | OpenTelemetry, traces, spans, correlation IDs | U | U | U | Proposed OpenTelemetry/OTLP and Aspire dashboard; deferred by owner |
| 6.9 | Performance Engineering | Latency, throughput, tokens, bottlenecks | U | U | U | — |
| 6.10 | Cost Engineering | Cost per run, routing, caching, budgets | U | U | U | — |
| 6.11 | Agent Security | Prompt injection, leakage, excessive agency | U | U | U | — |
| 6.12 | Identity & Access Management | Agent identity, RBAC, scopes, tenant isolation | U | S | U | #25/#28 authorization foundations |
| 6.13 | Governance & Compliance | Policies, audit trails, accountability | U | U | U | — |
| 6.14 | Human Oversight | Approvals, intervention, escalation, emergency termination | U | U | U | — |
| 6.15 | AgentOps & LLMOps | Deployment, monitoring, versioning, rollback, incidents | U | U | U | — |
| 6.16 | Production Reliability | SLOs, capacity, load tests, readiness | U | U | U | — |

**YuMes deliverable:** Integrated evaluation, telemetry and governance across agent runs.

**Mastery gate:** Measure quality, detect regressions, investigate traces and enforce policies in production-like scenarios.

### 07. Enterprise Agentic Solutions & ADLC

**Outcome:** Enterprise Agentic Engineering Platform

| ID | Module | Learning topics | K | E | M | Evidence |
|---|---|---|:---:|:---:|:---:|---|
| 7.1 | Enterprise Agentic Architecture | Platform architecture, boundaries, scalability | U | U | U | — |
| 7.2 | Agent Studio | Configuration, instructions, models, tools, skills | U | S | U | #28 Studio tool management |
| 7.3 | Agent Lifecycle Management | Draft, version, evaluate, activate, retire | U | U | U | — |
| 7.4 | Agent Registry | Metadata, capabilities, ownership, discovery | U | U | U | — |
| 7.5 | Enterprise Knowledge Integration | Organizational knowledge, documents, repositories, APIs | U | U | U | — |
| 7.6 | Enterprise Workflow Integration | Business processes, events, external systems | U | U | U | — |
| 7.7 | Project & Workspace Isolation | Project context, membership, permissions, resources | U | B | U | #25/#26 project membership foundations |
| 7.8 | Specification Engineering | Requirements, specifications, acceptance criteria | U | U | U | — |
| 7.9 | Agentic Development Lifecycle | Discovery, design, implementation, verification, review | S | S | U | Day 3 ADLC theory and CI lab |
| 7.10 | Agentic Quality Engineering | Test generation, independent review, automated validation | U | U | U | — |
| 7.11 | Agentic Modernization | Legacy analysis, architecture discovery, incremental migration | U | U | U | — |
| 7.12 | Enterprise Human Governance | Ownership, approval boundaries, responsibility | U | U | U | — |
| 7.13 | Platform Extensibility | Reusable capabilities, connectors, templates, integrations | U | U | U | — |
| 7.14 | Enterprise Deployment | Infrastructure, CI/CD, environments, configuration | U | S | U | #20 production configuration; deployment unverified |
| 7.15 | Business Value Evaluation | Productivity, quality, cost, risk, outcomes | U | U | U | — |
| 7.16 | Enterprise Capstone | Complete autonomous-assisted engineering workflow | U | U | U | — |

**YuMes deliverable:** Requirements-to-reviewed, tested and human-approved engineering outcomes.

**Mastery gate:** Architect, implement and operate an end-to-end governed solution with measurable business value.


## 4. Mastery gates

- L0: independently build, test, containerize and operate a backend; identify diagnostic gaps.
- L1: build an LLM application directly against model APIs; explain inference, tokens, parameters, structured outputs and trade-offs.
- L2: independently implement and debug a tool-enabled agent; enforce permissions and handle MCP/native failures.
- L3: implement context assembly and retrieval; demonstrate quality under token constraints, injection resistance and traceable harness behavior.
- L4: design and implement a multi-agent workflow; justify orchestration vs. a single agent and handle delegation failures.
- L5: demonstrate recovery, security, evaluation, tracing, load and cost behavior with reproducible tests.
- L6: deliver a governed enterprise workflow; demonstrate independent design, implementation, debugging, operation and transfer to a new problem.

For every gate: Explain → Reason → Implement → Debug → Design → Operate → Transfer. Record evidence before marking mastery V.

## 5. Next actions (proposed priority)

- [ ] Verify runtime source, MAF/MAFI versions, branch and existing tests; reconcile baseline.
- [ ] Resume Day 4 external systems integration; assess L1/L2 knowledge and close critical gaps, including MCP response limits.
- [ ] Learn context engineering from first principles; implement a minimal context assembler and budget tests.
- [ ] Integrate the context pipeline into YuMes's MAF runtime with traces, authorization and baseline evals.
- [ ] Complete independent L3 assessment and record evidence; then expand to multi-agent execution.

## 6. Evidence and source references

- [#18 Native tools and agent team planning](https://github.com/agent-crafts/YuMes/pull/18)
- [#28 Agent Studio tool management](https://github.com/agent-crafts/YuMes/pull/28)
- [#25 Project-scoped workspaces](https://github.com/agent-crafts/YuMes/pull/25)
- [#26 Project manager access](https://github.com/agent-crafts/YuMes/pull/26)
- [#20 Production configuration](https://github.com/agent-crafts/YuMes/pull/20)
- [#24 Learning Hub](https://github.com/agent-crafts/YuMes/pull/24)
- [GH-600 learning tracker](../learning-hub/handbook/outline.md): theory complete for Days 1–3, three daily assessments totaling 41/42, Day 4 checkpoint 5/6. The tracker reports 59 passing CI tests for the earlier Day 3 lab; these are historical results, not current verification.
- [YuMes architecture and engineering roadmap](../README.md)
- Project references: AI_Native_Engineering_Mastery_Framework.md and AI_Engineer_Mastery_Roadmap.md (existing project materials). The framework uses the earlier AgentForge name; YuMes is the current implementation repository per project instructions.
- Previous session observations: context engineering learning and MCP import/execution debugging; not independently reverified.

## 7. Living update protocol

At session start, read the latest version and verify relevant GitHub state. After meaningful progress, update the affected module row, evidence, next actions and current status. Keep Knowledge, Engineering and Mastery separate. Add relevant new industry capabilities under the appropriate level; do not adopt technology solely because it trends. Record significant changes in the short log below. Use a focused branch and PR for repository updates; never push to main without explicit permission. Do not claim tests, merges or mastery without evidence. This file is the consolidated mastery progress record, not a new dashboard or reporting system. The existing GH-600 tracker remains the detailed lesson and assessment record; reference it rather than duplicating its history.

## 8. Change log

- 2026-12-16: Simplified public SDK namespaces under `YuMes.Agentic` while retaining the framework-independent contracts assembly and single NuGet package. Updated consumers, samples, tests and guides; extended package smoke test. Build/test verification pending CI; knowledge and mastery unchanged.

- 2026-12-15: Separated MCP credential types into individual files and documented secret handling in PR #37. Public API and redaction behavior unchanged by design; verification pending.

- 2026-12-15: Renamed ApiKeyHeaderPolicy and extracted named validation predicates in PR #37; security rules preserved by design, regression verification pending.

- 2026-12-15: Aligned MCP contract namespaces with Mcp and Mcp.Authentication folders in PR #37; updated known runtime, application and test imports. Full reference scan and CI pending; knowledge and mastery unchanged.

- 2026-12-15: Aligned middleware namespaces with their folder, removed unused agent name from invocation context, and refined XML documentation in PR #37. Verification pending; knowledge and mastery unchanged.

- 2026-12-15: Generalized schema generation to IToolSchemaProvider<TDefinition> with a function-specific implementation in PR #37. MCP schema support deferred; verification pending. Knowledge and mastery unchanged.

- 2026-12-15: Simplified Tools contract names to FunctionDefinition, IFunctionProvider and IFunctionSchemaProvider in PR #37; ToolDefinition retained. Verification pending.

- 2026-12-15: Standardized function tool terminology in SDK Tools source files and XML documentation in PR #37; no behavior changes intended. Verification pending.

- 2026-12-15: Renamed four Tools contracts in PR #37 to ToolDefinition, FunctionToolDefinition, IFunctionToolProvider and IFunctionToolSchemaProvider. Consumer updates made; verification pending. Knowledge and mastery unchanged.

- 2026-12-15: Flattened Abstractions into Core, Tools, Middleware and Mcp (with Authentication) in PR #37. Physical moves only; public namespaces and type names preserved pending contract review. Verification pending.

- 2026-12-15: Renamed IAgentRuntime and its implementation to IAgentRunner and AgentRunner in PR #37 to align with the RunAsync API. Execution behavior unchanged by the rename; verification pending.

- 2026-12-15: Added typed agent responses using native MAF structured output and a shared runtime pipeline in PR #37. Added offline fake-client regression tests; build and test verification pending. Knowledge and demonstrated mastery unchanged.

- 2026-12-15: Consolidated runtime contracts under Core and renamed AgentRunResult to AgentRunResponse on the SDK refactoring branch. Started technical and usage guides. Engineering verification pending CI; knowledge and mastery statuses unchanged.

- 2026-12-15: Draft PR #36 adds typed Bearer, Basic and API key authentication strategies, protected registration tickets, credential rotation and removal, UI fields and runtime header isolation tests. Engineering changes are pending CI and integration verification; knowledge and mastery assessment statuses are unchanged.

- 2026-12-14: Routed YuMes Studio's MCP server commands and queries through Mediator. Commands retain the existing unit of work.

- 2026-12-14: Standardized MCP command handlers, reused catalog import rules, and kept remote credential checks outside write transactions. Added regression coverage for credential updates and compatibility with existing registration tickets.

- 2026-12-14: Fixed stored MCP credential freshness and verified the rotation/removal PostgreSQL regression in YuMes CI 597 (151 tests passed, 0 skipped). Mastery remains unassessed.

- 2026-12-09: MCP architecture and transport checkpoints 4/5 and 6/6; started production domain model. No practical mastery or live execution verified.

- 2026-12-09: Removed the duplicate parent capability matrix; retained the detailed module tracker and maturity levels.

- 2026-12-09: Removed the parent capability progress overview to avoid duplicate summaries; retained the detailed module overview.

- 2026-12-09: Expanded the seven agentic domains into 97 modules with learning topics, separate K/E/M statuses, outcomes and mastery gates; preserved the parent capability baseline.

- 2026-12-09: Added All / Started / Remaining overview derived from capability statuses; no assessment status changed.

- 2026-12-09: Initial consolidated baseline; proposed L0–L6 structure, recent commit evidence, L3 focus and assessment gaps. Reconciled with the existing GH-600 learning tracker; pending user review.

- 2026-12-15: Co-located ApiKeyCredential and ApiKeyHeaderPolicy in ApiKeyCredential.cs in PR #37, preserving separate public types and behavior. Build/test verification pending.

- 2026-12-15: Simplified IMcpCredentialProvider to polymorphic GetCredentialAsync; migrated known implementations and tests in PR #37. Verification pending.

- 2026-12-15: Unified MCP discovery in PR #37 with optional execution-scoped credential override for temporary registration secrets and scoped DI fallback. Verification pending.

- 2026-12-15: Composed McpToolDefinition with McpConnectionDefinition in PR #37; migrated known consumers and retained runtime authorization checks. Verification pending.

- 2026-12-15: Renamed McpToolDescriptor to McpToolMetadata and migrated known discovery consumers in PR #37. Verification pending.

- 2026-12-15: Renamed McpConnectionDefinition to McpConnectionOptions, moved cache identity to internal runtime helper, migrated known consumers and corrected stale tool composition test. Abstractions design review complete; build and regression verification pending. No mastery assessment performed.

- 2026-12-15: Reordered McpToolDefinition constructor to place RemoteName before Connection; updated known call sites. Verification pending.

- 2026-12-15: Placed RemoteName second in McpToolDefinition constructor, before Description; migrated known call sites. Verification pending.

- 2026-12-15: Abstractions baseline passed YuMes CI #655 and Learning Hub #351 at b757345. Started implementation folder refactoring: moved AgentRunner to Core and aligned namespace and known references; no execution logic changes. New CI verification pending; mastery unchanged.

- 2026-12-15: Cleaned AgentRunner imports and formatting, clarified scope names and extracted MAF middleware assembly into BuildAgent. Verification pending; mastery unchanged.

- 2026-12-15: Added structured AgentRunner lifecycle logging with optional host logger, per-run correlation and elapsed time; no exception messages or payloads logged. CI and logging-specific tests pending.

- 2026-12-15: Added opt-in AgenticOptions.EnableLogging (default false) for AgentRunner lifecycle logs; disabled runs use NullLogger. Updated consumer guide. Verification pending.

- 2026-12-15: Moved SDK configuration to Core/AgentRuntimeOptions.cs and renamed the public options type, retaining YuMes.Agentic namespace and existing configuration behavior. Verification pending.

- 2026-12-15: Separated runtime options, OpenAI configuration and middleware registration; introduced fluent AgenticBuilder and retained callback registration overload. Added configuration tests and migrated web registration. CI pending; mastery unchanged.

- 2026-12-15: Replaced AgenticBuilder with extensible AgentOptions and feature-owned extension methods for OpenAI, middleware, execution budget and runtime settings. Exposed service collection for external extensions. Verification pending; mastery unchanged.

- 2026-12-15: Consolidated runtime configuration methods into AgentOptions and removed AgentOptionsExtensions; feature-specific extensions remain independent. Verification pending.

- 2026-12-15: Removed redundant ConfigureRuntime callback; retained UseRunTimeout and added UseLogging for fluent configuration. Updated web registration, configuration test and consumer guide. CI pending.

- 2026-12-15: Switched web registration to the AgentOptions callback without changing configuration values. CI pending.

- 2026-12-15: Consolidated model provider infrastructure under Providers; moved IChatClientFactory and aligned known imports and documentation. No execution behavior changes. CI pending; mastery unchanged.

- 2026-12-15: Simplified OpenAIChatClientFactory to consume OpenAIOptions directly, clarified model selection and Responses adapter creation, and updated registration. Preserved deferred validation and client creation behavior. CI pending.

- 2026-12-15: Removed unnecessary OpenAIOptions wrapper; OpenAIChatClientFactory receives API key and default model directly. Retained deferred validation and Responses API integration. CI pending.

- 2026-12-15: Cleaned OpenAIExtensions formatting and documented registration, fallback model and deferred validation semantics. No behavior changes. CI pending.

- 2026-12-15: Removed redundant dependency injection namespace import from OpenAIExtensions. CI pending.

- 2026-12-15: Verified Core and Providers baseline (YuMes CI #671 and Learning Hub #367 passed). Reorganized implementation files into flat Tools, Middleware and Mcp folders, preserving namespaces and behavior for subsequent component-by-component review. New CI pending; mastery unchanged.

- 2026-12-15: Renamed ToolFactory to FunctionFactory, aligned its namespace with Tools and updated resolver/schema consumers. No behavior changes. CI pending.

- 2026-12-15: Simplified FunctionSchemaProvider formatting and documentation, aligned its namespace with Tools and updated DI imports. Preserved schema generation and scoped registration. CI pending.

- 2026-12-15: Renamed AuthorizedFunction to FunctionAccessGuard, aligned its namespace with Tools and separated function and argument authorization checks for readability. Preserved authorization order, cancellation and denial behavior. CI pending; guardrails remain future scope.

- 2026-12-15: Split ToolResolver into orchestration, ToolValidator and per-resolution McpToolResolver. Preserved pre-discovery authorization, invocation guard, shared name reservation, connection-identity discovery cache and cancellation. CI pending; mastery unchanged.

- 2026-12-15: Restricted ToolValidator to common metadata of one ToolDefinition. Moved collection validation/name reservation to ToolResolver and subtype checks to FunctionFactory and McpToolResolver; retained full preflight before remote connections. CI pending.

- 2026-12-15: Renamed ToolResolver to ToolFactory and its entry point to CreateAsync; updated AgentRunner and current documentation references. No intended behavior changes. CI pending.

- 2026-12-15: Introduced internal IToolFactory strategies, moved MCP creation and argument authorization into McpToolFactory and MCP registration into its feature folder. ToolFactory and AgentRunner no longer reference MCP types. Run-scoped DI owns MCP client disposal; shared preflight and name reservation retained. CI pending.

- 2026-12-15: Removed standalone ToolValidator and consolidated common metadata validation into ToolFactory. MCP alias generation shares the same name length limit. No intended behavior changes; CI pending.

- 2026-12-15: Aligned ToolMiddlewareAdapter namespace with Middleware folder, extracted context mapping and clarified linked cancellation handling. Preserved MAF signature and single-next enforcement. CI pending.

- 2026-12-15: Grouped tool invocation budget middleware, extensions and options under Middleware/ToolInvocationBudget; renamed types and aligned feature namespace while retaining UseExecutionBudget and root extension namespace. Updated known consumers. CI pending.

- 2026-12-15: Improved readability and documentation of all three ToolInvocationBudget files; extracted budget registration and limit checks, retained public configuration API, scoped counters, cancellation and repeat-registration behavior. CI pending.

- 2026-12-15: Converted AgentRunRequest to required/init properties and added optional per-run tool invocation budget override. Preserved global defaults and run isolation; explicit overrides enable budget for that run even without global registration. CI pending.

- 2026-12-15: Removed budget-specific pipeline resolution. A scoped AgentRunContext carries the request; the budget middleware resolves its own limit and passes through when neither request nor global options specify one. Generic middleware collection restored. Built-in budget middleware is registered once by default, with enforcement opt-in. CI pending.

- 2026-12-15: Simplified middleware request propagation using existing ToolInvocationContext and adapter; removed AgentRunContext and its DI registration. Budget middleware resolves request override or configured default without shared mutable state. Updated budget tests. CI pending.

- 2026-12-15: Fixed CI #689 CS7036 in the budget override test by passing its request into ToolInvocationContext. Reverification pending.

- 2026-12-15: YuMes CI #690 and Learning Hub #386 passed on 08a66d5. Started MCP implementation review; renamed registration extension to McpExtensions.AddMcp without changing service lifetimes. New CI pending.

- 2026-12-15: Cleaned McpClientFactory naming, shared transport creation and literal address validation. Preserved outbound restrictions, ownership and timeouts; namespace migration deferred. CI pending.

- 2026-12-15: Organized MCP implementation into Clients, Tools and existing Authentication folders. Physical moves only; namespaces and behavior unchanged. Transport extraction deferred to its own review. CI pending.

- 2026-12-15: Extracted public HTTPS handler creation and network address validation into Transport/McpHttpHandlerFactory. Preserved client ownership, transport configuration and outbound security policy. No new DI registrations. CI pending.

- 2026-12-15: Clarified McpClientScope cache lookup, client creation and disposal naming. Preserved sequential resolution, connection identity and aggregate disposal errors. CI pending.

- 2026-12-15: Unified MCP client creation under CreateAsync(McpConnectionOptions, IMcpCredentialProvider?, CancellationToken). Factory selects authentication and owns failure cleanup; scope delegates creation. Structural endpoint validation remains in McpConnectionOptions; public address validation remains in factory. CI pending.

- 2026-12-15: Simplified McpClientScope to one GetOrCreateAsync overload, clarified cache and disposal naming and documented sequential usage. Retained shared McpConnectionIdentity for McpToolFactory. CI pending.

- 2026-12-15: Replaced tuple-based MCP connection keys with a readonly record struct shared by client and tool discovery caches. Preserved absolute URI and credential reference equality. CI pending.

- 2026-12-15: Clarified MCP HTTP handler networking logic and separated IPv4/IPv6 address predicates without intentionally changing the outbound policy. CI and security regression verification pending.

- 2026-12-15: Simplified MCP tool discovery to create and dispose a single client directly, removing unnecessary run-level caching. Retained credential selection and timeout; disposal exceptions now propagate directly. CI pending.

- 2026-12-15: Consolidated MCP tool creation into CreateAsync, clarified remote tool cache naming, and retained pre-connection and invocation authorization, aliasing and run-level caching. CI pending.

- 2026-12-15: Renamed MCP-specific validation helper to private ValidateDefinition, preserving the IToolFactory contract and validation logic. CI pending.

- 2026-12-15: Changed FunctionFactory and McpToolFactory validation to implicit interface implementation; retained IToolFactory contract and validation behavior. CI pending.

- 2026-12-15: Extracted MCP authentication request validation and clarified header naming while retaining destination checks, per-request credentials and cleanup. CI pending.

- 2026-12-15: Split MCP authentication strategy contract and resolver into separate files; grouped concrete Bearer, Basic and API key strategies under Authentication/Strategies. Retained existing namespaces and security behavior. CI pending.

- 2026-12-15: Replaced MCP authentication strategy resolver with a pattern-matching factory, removed Supports from contract and implementations, retained credential validation and header cleanup. CI pending.

- 2026-12-15: Registered authentication strategies as keyed singletons, resolved them through the DI-backed factory, passed the factory through client and handler construction, and adapted direct handler tests. No new scopes; credential provider remains execution-specific. CI pending.

- 2026-12-15: Extracted Bearer token and character validation helpers, preserving existing accepted characters and rejection behavior. CI pending.

- 2026-12-15: Extracted Basic credential validation and encoding helpers, preserving existing validation and UTF-8 Base64 encoding. CI pending.

- 2026-12-15: Extracted API key credential validation and named length limit, preserving header policy and duplicate header rejection. Retained internal IsAllowedHeader wrapper pending full consumer scan. MCP class review complete; namespace cleanup and CI pending.

- 2026-12-15: Fixed stale Day 4 handbook source links identified by Learning Hub CI after MCP folder reorganization. Reverification pending.

- 2026-12-15: PR #37 squash merged after both CI workflows passed. Align internal MCP namespaces with folders and update authentication test imports; preserve public root extension namespaces. CI pending for cleanup. Mastery unassessed.

- 2026-12-15: Namespace cleanup YuMes CI passed. Added consumer SDK README, expanded installation and usage documentation, and documented DI ownership after static registration review. Local package creation and examples not independently executed; mastery remains unassessed.

- 2026-12-15: Renamed src/agentic to src/Agentic and updated known solution, project and documentation references. CI pending.
