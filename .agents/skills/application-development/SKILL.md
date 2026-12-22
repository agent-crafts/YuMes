---
name: application-development
description: Implement or modify YuMes application use cases using CQRS, vertical slices, Mediator handlers, transactional persistence and thin controllers.
---

# Application development

## CQRS and vertical slices

Follow Command Query Responsibility Segregation (CQRS) with feature-oriented vertical slices in `src/YuMes.Application`. Use the existing [Agents feature](../../../src/YuMes.Application/Agents) as the reference implementation for new and changed application use cases.

- Organize use cases by business feature, with `Commands/` for operations that change state or execute work and `Queries/` for read-only operations.
- Follow the existing Mediator library conventions: define typed request records implementing `ICommand<TResult>` or `IQuery<TResult>`, and colocate each request with its dedicated `ICommandHandler<TCommand, TResult>` or `IQueryHandler<TQuery, TResult>` in the same file.
- Use constructor injection, asynchronous `ValueTask<TResult>` handlers, and propagate cancellation tokens through repository and execution calls.
- Commands coordinate domain behavior and use `IUnitOfWork` for transactional persistence where applicable. Queries retrieve and project data into appropriate read models without changing business state.
- Keep domain invariants in Domain and persistence implementations in Infrastructure.
- Controllers must contain no business logic, application workflow logic, data access, or business validation. Limit controllers to HTTP concerns: request binding, transport-level validation, authentication and authorization integration, dispatching requests, and mapping results to HTTP responses.
- Always dispatch application commands and queries through Mediator's `ISender.Send(request, cancellationToken)`. Never instantiate, inject, or invoke command/query handlers directly from controllers or other application consumers. Do not bypass Mediator by calling handler `Handle` methods directly. Constructing typed request records for dispatch is expected.
- Keep use-case orchestration in application handlers; reuse application requests from tool adapters instead of duplicating business logic.
- Reuse existing contracts and feature-local models. Do not introduce a second mediator framework, generic service layer, separate read database, or event sourcing merely to implement CQRS.

Reference slices: [CreateAgentCommand](../../../src/YuMes.Application/Agents/Commands/CreateAgentCommand.cs), [UpdateAgentCommand](../../../src/YuMes.Application/Agents/Commands/UpdateAgentCommand.cs), [ListAgentsQuery](../../../src/YuMes.Application/Agents/Queries/ListAgentsQuery.cs), and [GetAgentQuery](../../../src/YuMes.Application/Agents/Queries/GetAgentQuery.cs). Existing features that use older handler conventions should be aligned when relevant changes are approved; do not perform unrelated migrations or refactors.

## Validation

Follow the repository validation guidelines in [AGENTS.md](../../../AGENTS.md). Add focused unit tests for new or changed application use cases and verify command/query dispatch, domain behavior, transaction handling where applicable, and cancellation propagation.
