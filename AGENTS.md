# AGENTS.md

## Product direction and scope

YuMes is a human-led agentic solution designed to empower Forward Deployed Engineers (FDEs) across their work lifecycle. It combines collaborative intelligence, a specialized digital workforce, and a unified operating environment to help engineers think, learn, make informed decisions, and deliver customer value.

Follow the [product vision](YuMes.md) and [product definition](README.md#product-definition). YuMes is one product centered on individual effectiveness, with capabilities that can extend naturally to shared intelligence, coordinated execution, and team collaboration.

- Prioritize practical value for the individual FDE in the current development scope. Team collaboration and the full FDE lifecycle are part of the product vision, not automatically approved implementation requirements.
- Keep humans accountable for decisions, commitments, and sensitive actions. Respect personal, customer, project, and shared-context boundaries; agent collaboration must not bypass authorization.
- Distinguish collaborative intelligence, delegated execution, and the operating environment without prescribing an unapproved agent taxonomy, ownership model, orchestration pattern, or architecture.
- Confirm material business rules and scope changes with the owner before implementation. Preserve existing behavior and contracts unless an approved change requires otherwise.

## Repository and architecture

- Use .NET 10 and the root solution `YuMes.slnx`.
- `src/YuMes.Domain`: entities, enums, domain invariants, repository contracts and shared query models. Keep independent of persistence and web frameworks.
- `src/YuMes.Application`: feature-oriented commands and queries, application use cases and dependency registration. Depend on Domain, not Web or Infrastructure.
- `src/YuMes.Infrastructure`: EF Core, Npgsql/PostgreSQL, repository implementations, persistence configurations and migrations.
- `src/YuMes.Web`: ASP.NET Core MVC, Razor views, view models, authentication, authorization, composition root and browser assets. Keep controllers thin: handle HTTP concerns only and dispatch application use cases exclusively through Mediator's `ISender`.
- `tests/`: existing xUnit domain and application test projects.

Follow existing feature conventions, dependency injection, nullable reference types and async patterns. Keep changes focused; reuse existing abstractions and UI components before introducing new ones. Do not add frameworks, speculative modules or broad refactors without an agreed need.

## Application layer — CQRS and vertical slices

Follow Command Query Responsibility Segregation (CQRS) with feature-oriented vertical slices in `src/YuMes.Application`. Use the existing [Agents feature](src/YuMes.Application/Agents) as the reference implementation for new and changed application use cases.

- Organize use cases by business feature, with `Commands/` for operations that change state or execute work and `Queries/` for read-only operations.
- Follow the existing Mediator library conventions: define typed request records implementing `ICommand<TResult>` or `IQuery<TResult>`, and colocate each request with its dedicated `ICommandHandler<TCommand, TResult>` or `IQueryHandler<TQuery, TResult>` in the same file.
- Use constructor injection, asynchronous `ValueTask<TResult>` handlers, and propagate cancellation tokens through repository and execution calls.
- Commands coordinate domain behavior and use `IUnitOfWork` for transactional persistence where applicable. Queries retrieve and project data into appropriate read models without changing business state.
- Keep domain invariants in Domain and persistence implementations in Infrastructure.
- Controllers must contain no business logic, application workflow logic, data access, or business validation. Limit controllers to HTTP concerns: request binding, transport-level validation, authentication and authorization integration, dispatching requests, and mapping results to HTTP responses.
- Always dispatch application commands and queries through Mediator's `ISender.Send(request, cancellationToken)`. Never instantiate, inject, or invoke command/query handlers directly from controllers or other application consumers. Do not bypass Mediator by calling handler `Handle` methods directly. Constructing typed request records for dispatch is expected.
- Keep use-case orchestration in application handlers; reuse application requests from tool adapters instead of duplicating business logic.
- Reuse existing contracts and feature-local models. Do not introduce a second mediator framework, generic service layer, separate read database, or event sourcing merely to implement CQRS.

Reference slices: [CreateAgentCommand](src/YuMes.Application/Agents/Commands/CreateAgentCommand.cs), [UpdateAgentCommand](src/YuMes.Application/Agents/Commands/UpdateAgentCommand.cs), [ListAgentsQuery](src/YuMes.Application/Agents/Queries/ListAgentsQuery.cs), and [GetAgentQuery](src/YuMes.Application/Agents/Queries/GetAgentQuery.cs). Existing features that use older handler conventions should be aligned when relevant changes are approved; do not perform unrelated migrations or refactors.

## Business and data invariants

- Preserve Agent Studio's existing agent identity, role, status, soft deletion and version lifecycle. Only drafts are editable; activation must preserve the single-active-version invariant and existing transactional safeguards.
- Keep agent configuration status, team duty status and assignment execution status conceptually distinct. Do not invent mappings or add persistence for new concepts until their requirements are agreed.
- Preserve Google subject as the user identity key, verified identity handling, explicit Owner provisioning and active-account checks. Never trust a browser-supplied identity or role.
- Enforce authorization server-side, preserve antiforgery protection for mutations, and validate inputs. Hiding UI controls is not authorization.
- Keep existing persisted enum values stable. Review data compatibility whenever changing a domain entity, enum or persistence mapping.

## UI

For every UI or UX change, read and apply the repository-local [`ui-ux-pro-max` skill](.agents/skills/ui-ux-pro-max/SKILL.md) before designing or implementing the change, within YuMes's existing design system. This skill is stored in the repository and can be read directly through GitHub when local skill discovery is unavailable. If the file cannot be accessed, report the blocker before proceeding.

Owner-approved exception: the independent learning-hub/ application may proceed without ui-ux-pro-max. This exception does not apply to YuMes product UI.

Use the existing Razor layout, navigation, view models, CSS and JavaScript conventions. Maintain mobile-first responsive behavior, keyboard accessibility, clear labels and visible focus. Reuse the existing visual language rather than redesigning unrelated pages. Use server-backed data for implemented functionality.

Tailwind utilities coexist with existing CSS; Preflight is intentionally omitted. Follow [the styles guide](src/YuMes.Web/Styles/README.md). When changing Tailwind inputs or scanned utility classes, run `npm ci` and `npm run css:build` in `src/YuMes.Web` and include the updated generated utilities CSS when changed. Do not require Node.js for normal .NET builds or publishing.

## Configuration and persistence

- Use EF Plus Query Future in Infrastructure repositories to batch independent reads within a use case into one database round trip. Register all futures before materializing any result, preserve async execution and cancellation, and keep single queries and dependent reads or transactional writes on normal EF Core APIs. Verify batching against PostgreSQL.

- Follow [PostgreSQL demo setup](docs/postgresql.md) and [Google sign-in guidance](docs/google-sign-in.md); verify current configuration and code rather than assuming documentation is up to date.
- Never commit credentials, OAuth secrets, real user data or sensitive logs. Use .NET user secrets or environment/deployment configuration. Do not copy existing exposed credentials into new files, output or examples; report exposure to the owner.
- Restore local EF tools with `dotnet tool restore` when needed. Include reviewed EF migrations and the model snapshot with schema changes. Never rewrite applied migrations.
- Review migration SQL and confirm the target database before applying migrations. Do not automatically migrate on startup or modify remote/shared databases without authorization. Use synthetic fixtures and disposable development databases for local validation.

## Validation

From the repository root, use the .NET 10 SDK:

```sh
dotnet restore YuMes.slnx
dotnet build YuMes.slnx --no-restore
dotnet test YuMes.slnx --no-build
```

For code changes, run the build and relevant existing tests; use the full solution test command when practical. Add focused regression tests for changed business rules, authorization, persistence or workflows. Verify affected UI behavior at mobile and desktop widths when applicable. Do not introduce arbitrary coverage targets or unrelated test suites.

For documentation-only changes, review accuracy, links and the diff; a runtime build is not required. Report actual checks, failures and environmental limitations. Never claim unrun checks passed.

## Delivery workflow

1. Read the current task, relevant repository files, documentation and any scoped AGENTS.md before editing. Clarify material business decisions with the owner.
2. Start a focused branch from the agreed target (currently `main` unless directed otherwise). Implement only the approved scope.
3. Keep related changes in one atomic commit with a concise Conventional Commit message. Do not rewrite published history without explicit authorization.
4. Open a PR describing the outcome, scope, validation evidence and limitations. Address review feedback on the same branch. Do not merge or deploy without authorization.
5. Update relevant authoritative documentation when behavior or decisions change. Do not duplicate requirements in multiple documents or create tracking issues/boards without an agreed workflow.

Write repository documentation, code-facing content and PRs in English. Distinguish implemented behavior from proposed requirements. A merged PR is not proof of deployment or release.

## Agentic mastery progress

- At the start of each learning or engineering session, read [Agentic Mastery Progress](docs/Agentic_Mastery_Progress.md) and verify the relevant repository state. Identify the current level, capability, gaps and next milestone.
- After meaningful learning, engineering or assessment progress, update the same document on the relevant branch and include the update in the associated PR. Update affected capability statuses, evidence, remaining work and next actions; keep the change log concise. If nothing meaningful changed, no progress edit is required.
- Track Knowledge, Engineering and Demonstrated Mastery independently. Record actual assessment results, implementation references and verification evidence. Never infer mastery from a tutorial, implementation or merged PR; distinguish planned, implemented and verified work.
- Keep this document as the consolidated mastery progress record. Reference the existing GH-600 lesson tracker for detailed learning evidence rather than duplicating it. Add relevant emerging capabilities when justified; do not silently change approved priorities or architecture.
- Before completing a relevant PR, check whether the progress document needs updating. Report blockers and unverified claims explicitly. Do not push directly to main or merge without authorization.

## Native tools

Implement new application native tool providers using `IFunctionProvider` from `YuMes.Agentic.Tools`. Return the native tool metadata and handler through `GetDefinition()`. This contract does not grant tool access; authorization remains explicit.

Use singular native tool provider names ending in `Tool`; each provider returns one definition. Keep application native tool implementations in `Tools/Native`, grouped by business capability (for example, `AgentManagement`). Authorize tools through persisted direct agent assignments in `agent_tools`, shared across tool categories. Agent roles do not grant tool access. Reuse existing application use cases; do not duplicate business logic in tool adapters.

### Native tool naming convention

Name each native tool provider after its business operation: `<Verb><Resource>Tool` in PascalCase, with a corresponding stable lower snake_case tool identifier. Use List for collections, Get for a single resource, Create/Update/Delete for mutations, and a precise domain verb for other actions. Use plural resources for collection operations and singular resources for individual operations. Avoid generic provider names that hide the operation.

| Operation | Provider class | Tool identifier |
| --- | --- | --- |
| Read collection | ListEngineeringAgentsTool | list_engineering_agents |
| Read individual | GetAgentProfileTool | get_agent_profile |
| Create | CreateAgentDraftTool | create_agent_draft |
| Update | UpdateAgentDraftTool | update_agent_draft |
| Delete | DeleteAgentTool | delete_agent |
| Business action | ActivateAgentVersionTool | activate_agent_version |

Examples other than ListEngineeringAgentsTool are naming examples, not approved or implemented capabilities. Match the file name to the provider class. Define the identifier once as a ToolName constant on the provider; reuse it in GetDefinition and permission mappings. Do not duplicate production identifier literals. Keep names and descriptions aligned with actual behavior; naming alone does not establish read-only semantics or authorization. Treat identifier changes as contract changes and update consumers, permissions, tests and documentation together. Do not rename published identifiers without reviewing compatibility.
