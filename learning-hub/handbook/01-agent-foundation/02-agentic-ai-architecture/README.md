# Day 2 — Agentic AI Architecture

[Progress outline](../../outline.md) · [Handbook index](../../README.md) · [Lab](Lab.md)

## Summary

An agent is not just a model with a prompt. Its architecture determines what it can do, how it recovers and who remains in control.

## Business Story

Imagine YuMes running an architect agent for several application features. Each feature should not need to know which AI provider is behind the runtime. A timeout or invalid plan should not turn into an uncontrolled operation.

## Purpose of the Day

Explore the execution controller, state, orchestration, contracts and independent validation gates that turn model decisions into controlled execution.

![WARNING: Recovery: A timeout does not establish whether a remote operation completed. Reconcile before retrying writes.](images/callouts/01-warning.svg)

![DANGER: Independent gates: Schema validity, business validity and authorization are separate checks.](images/callouts/02-caution.svg)

## Contents

- [Scenario-based architecture review](#scenario-based-architecture-review)
  - [Handling a timed-out write](#handling-a-timed-out-write)
  - [Validating a structured implementation plan](#validating-a-structured-implementation-plan)
- [Day 2 — Designing agentic AI architectures](#day-2--designing-agentic-ai-architectures)
  - [Execution controller](#execution-controller)
    - [Responsibilities](#responsibilities)
  - [Control plane and data plane](#control-plane-and-data-plane)
    - [Control plane](#control-plane)
    - [Data plane](#data-plane)
  - [Agent execution lifecycle and finite state machines](#agent-execution-lifecycle-and-finite-state-machines)
    - [Definition lifecycle](#definition-lifecycle)
    - [Run lifecycle](#run-lifecycle)
    - [Finite state machine (FSM)](#finite-state-machine-fsm)
  - [Agent orchestration](#agent-orchestration)
    - [Sequential](#sequential)
    - [Concurrent](#concurrent)
    - [Supervisor](#supervisor)
    - [Handoff](#handoff)
  - [Structured plans and validation](#structured-plans-and-validation)
    - [Schema validation](#schema-validation)
    - [Semantic validation](#semantic-validation)
    - [Authorization](#authorization)
  - [Tool contracts](#tool-contracts)
    - [Anatomy of a tool](#anatomy-of-a-tool)
  - [Dependency injection and model abstraction](#dependency-injection-and-model-abstraction)
    - [Why the boundary matters](#why-the-boundary-matters)
  - [Reliability and recovery](#reliability-and-recovery)
- [Practical lab](#practical-lab)
- [YuMes engineering workflow](#yumes-engineering-workflow)

## Day 2 — Designing agentic AI architectures

### Execution controller

**Definition:** A component coordinating agent runs and enforcing operational boundaries.

Coordinate context, models, tools, policies, state and metrics. Keep authorization outside the model. Start with one component; split workers or storage only when requirements justify it.

![Runtime responsibilities](images/runtime-controller.svg)

#### Responsibilities

The controller establishes a run boundary, checks cancellation and budgets, routes model and tool calls and records outcomes. It can be an in-process component; a distributed service is not required.

**Example:** Stop execution when the time budget expires, even if the model requests another action.

The execution controller gives us a starting point. To understand how it governs work, we need to separate control decisions from the data being processed.

### Control plane and data plane

The control plane defines and governs execution; the data plane performs workloads. Separation is logical first, not necessarily separate services. GitHub Issues define work, rulesets constrain it, Actions execute checks and pull requests retain review evidence.

![Control and data planes](images/control-data-plane.svg)

#### Control plane

**Definition:** The layer that defines configuration, permissions and operational policies.

Agent Studio is intended to configure agent definitions. Changing the allowed tool list is a control-plane operation.

#### Data plane

**Definition:** The layer that executes workloads under configured policies.

Invoking an authorized tool or model is a data-plane operation. Both planes may coexist in one process while retaining separate responsibilities.

### Agent execution lifecycle and finite state machines

An agent definition has a registration, update and retirement lifecycle. An individual run has its own identity, state and budget from creation to termination. A finite state machine (FSM) defines permitted transitions. Approval must be tied to the plan, approver and code revision; revalidate if scope or risk changes.

![Run lifecycle](images/run-lifecycle.svg)

```csharp
enum RunStatus { Planning, Validating, AwaitingApproval, Executing, Completed, Failed }

static class RunPolicy
{
    public static bool CanExecute(RunStatus status, bool validApproval, bool planUnchanged)
        => status == RunStatus.AwaitingApproval && validApproval && planUnchanged;
}
```

This illustrative predicate is not a full state machine. Production approval and plan integrity values must come from trusted storage, not model input. Test rejection, cancellation, plan changes and concurrent workers.

#### Definition lifecycle

An agent definition describes reusable configuration and has its own creation, update and retirement lifecycle.

#### Run lifecycle

Each invocation has an independent identifier, state, budget and outcome.

#### Finite state machine (FSM)

**Definition:** A finite set of states and permitted transitions.

An FSM prevents invalid transitions, such as moving directly from planning to execution when approval is mandatory. In durable systems, protect transitions against concurrent updates.

**Example:** A model saying that approval was granted is insufficient; consult trusted approval state.

### Agent orchestration

**Definition:** Coordination of agents, tools, dependencies and execution flows toward a shared goal.

- Sequential: dependent tasks run in order.
- Concurrent: independent tasks run in parallel.
- Supervisor: a coordinator dynamically selects the next agent.
- Handoff: responsibility transfers between agents.

Run security and quality reviews concurrently on the same immutable revision; avoid concurrent edits to the same file without coordination. Choose the simplest pattern that meets requirements.

![Orchestration patterns](images/orchestration.svg)

#### Sequential

Use when one result is required by the next task.

#### Concurrent

Use when tasks are independent, such as security and maintainability reviews of the same immutable revision.

#### Supervisor

Use when a coordinator must dynamically select the next specialist based on evidence.

#### Handoff

Use when another agent should own the remaining task.

**Key takeaway:** Multiple agents introduce coordination costs and additional failure modes. Choose the simplest suitable pattern.

### Structured plans and validation

A structured plan is a machine-readable goal, steps, dependencies and acceptance criteria. Independent validation checks structure and policy constraints. Valid JSON is not authorization. Bind plans to repository and base revision; check tool arguments, cycles, scope and budget. Keep planners read-only and executors narrowly authorized.

```csharp
public sealed record PlanStep(string Id, string Tool, string[] DependsOn);
public sealed record AgentPlan(string Goal, string BaseCommit,
    PlanStep[] Steps, string[] AcceptanceCriteria);
```

![Plan validation](images/plan-validation.svg)

These are teaching examples, not contracts in YuMes.Agentic. Task-specific plans belong in the consuming application.

#### Schema validation

Checks required fields and data types.

#### Semantic validation

Checks whether dependencies exist, steps are coherent and the plan is feasible.

#### Authorization

Checks whether the caller is permitted to execute each operation against its target resource.

**Example:** A correctly formatted deployment plan may pass schema validation and still fail authorization. Never treat model-generated JSON as a trusted command.

### Tool contracts

**Definition:** An explicit interface and schema describing a callable capability and its operational constraints.

Narrow tools are easier to test and govern than arbitrary commands. Validate paths, principal, repository and branch; treat file content and tool output as untrusted data. Schema validation and authorization are separate checks.

```csharp
public sealed record ToolContext(Guid RunId, string Repository, string PrincipalId);
public sealed record ToolResult<T>(bool Success, T? Data, string? ErrorCode);
public interface IAgentTool<TIn, TOut>
{
    Task<ToolResult<TOut>> ExecuteAsync(TIn input, ToolContext context, CancellationToken ct);
}
```

Illustrative contract only; M3 will determine the actual runtime tool boundary.

#### Anatomy of a tool

A tool exposes a name, description, input schema, implementation and result. The model proposes a call; the runtime validates and authorizes it; the result becomes an observation.

**Example:** A ReadFile tool accepts a repository-relative path and validates it against allowed scope. A description saying read-only is not a substitute for implementation restrictions.

### Dependency injection and model abstraction

DI supplies dependencies externally. Model abstraction isolates provider-specific implementations behind interfaces. Microsoft.Extensions.AI provides IChatClient, but YuMes.Application deliberately consumes only YuMes.Agentic.Abstractions. The host configures IChatClient; the internal runtime adapts it to Microsoft Agent Framework. Provider abstraction reduces coupling, not differences in model capabilities.

```csharp
// Framework-level teaching example; not a YuMes.Application dependency.
using Microsoft.Extensions.AI;
public sealed class RequirementAnalyzer(IChatClient client)
{
    public async Task<string> AnalyzeAsync(string requirement, CancellationToken ct)
    {
        var response = await client.GetResponseAsync(
            "Identify acceptance criteria: " + requirement, cancellationToken: ct);
        return response.Text;
    }
}
```

#### Why the boundary matters

Dependency injection separates object construction from application behavior. The composition root selects a provider; application code consumes its own contracts.

**Example:** YuMes switched from GitHub Models to OpenAI by changing the console composition root. The application-facing runtime contracts did not change. A fake runtime can also be substituted for tests.

### Reliability and recovery

**Failure handling and retry policy:** Classify failures and apply bounded recovery. Retry transient network errors with backoff and jitter; honor Retry-After. Stop or escalate authorization failures. A failed test may require a different plan.

**Idempotency:** Repeated logical requests preserve their intended effect.

**Reconciliation:** Compare recorded state with actual external state. A timed-out PR creation may have succeeded; search for the existing PR before retrying. Persist a unique operation key and outcome; a local key does not imply provider support.

```csharp
static string OperationKey(Guid runId, string stepId, string tool)
    => $"{runId:N}:{stepId}:{tool}";
```

![Recovery after timeout](images/recovery.svg)

**Compensating action:** An operation counteracting a completed side effect in a failed distributed workflow. It is not necessarily an exact rollback. For example, close a PR created by the run if policy permits; never delete a branch containing another user's work. Record and authorize compensation.

## Practical lab

See [Lab.md](Lab.md) for implementation, commands and evidence.


## YuMes engineering workflow

**System of record:** The authoritative source of trusted information and operational decisions. GitHub stores issues, ADRs, PRs and CI evidence; ChatGPT assists analysis and review; GitHub coding agents may assist implementation. Development-time agents are distinct from YuMes runtime agents.

![YuMes engineering workflow](images/engineering-workflow.svg)

Issue template: objective, context, scope, exclusions, implementation steps, risks, acceptance criteria, required tests, evidence and approver.

Architecture review: start with a single agent; use deterministic workflows for known steps; add durable storage when recovery requires it; separate authorization from instructions; record operation IDs and outcomes without secrets. Do not add vector databases or multi-agent systems without a requirement.

Production review: time and cost limits, tool isolation, input validation, secret protection, prompt-injection resistance, plan-bound approvals, performance monitoring, failure tests and recovery.

## Scenario-based architecture review

The following original teaching scenarios use realistic engineering constraints and worked decisions. They are not actual certification exam items.

### Handling a timed-out write

**Scenario:** Forge requests creation of a pull request. The remote service accepts the request but the response is lost. The runtime must decide whether to retry.

**Recommended decision:** Reconcile using the branch and existing pull request state; use an idempotency mechanism where supported.

**Reasoning and verification:** Blind retries can duplicate effects. A timeout is not proof of failure. Record the actual outcome and retry only when safe.

### Validating a structured implementation plan

**Scenario:** Atlas returns valid JSON describing a change to an unauthorized repository. The plan matches the schema and contains all required fields.

**Recommended decision:** Apply schema validation, semantic business validation and authorization as independent gates.

**Reasoning and verification:** A valid schema establishes shape, not correctness or permission. Reject the operation even if the model describes it confidently.
