# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../../outline.md)

Original GH-600-style practice questions. These are not official exam items. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

A remote write times out during an agent run. What should the engineering team do?

- **A.** Retry with exponential backoff and a new request identifier.
- **B.** Restore the previous checkpoint and replay the original arguments.
- **C.** Reconcile the remote outcome using a stable operation identity before retrying.
- **D.** Escalate every timeout for manual approval before checking remote state.

## Question 2 — Multiple select

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

Which two controls should the team implement? **Select two.**

- **A.** Validate the operation against business invariants before execution.
- **B.** Treat the provider's accepted request as proof of authorization.
- **C.** Enforce resource authorization independently of argument validation.
- **D.** Use a successful schema check as the sole pre-execution gate.

## Question 3 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

A feature must switch model providers without changing application logic. Which approach best satisfies the requirement?

- **A.** Expose a common provider SDK interface directly to application commands.
- **B.** Inject a provider-neutral runtime contract and adapt providers behind it.
- **C.** Use a shared factory returning concrete provider clients to each command.
- **D.** Put provider selection and execution logic in the domain model.

## Question 4 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

A run reaches an invalid state transition. Which approach best satisfies the requirement?

- **A.** Allow the model to propose a replacement state and persist it directly.
- **B.** Reset the run to its initial state and replay all operations.
- **C.** Reject the transition in the execution controller and record the failure.
- **D.** Accept the transition if the structured state payload passes schema validation.

## Question 5 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

Two independent read tasks are needed. Which approach best satisfies the requirement?

- **A.** Execute sequentially to simplify tracking.
- **B.** Run both tasks concurrently under a shared resource budget.
- **C.** Delegate one task to the other worker through a handoff.
- **D.** Launch both tasks without a concurrency limit to maximize throughput.

## Question 6 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

A plan targets a forbidden repository. Which approach best satisfies the requirement?

- **A.** Validate the plan schema and allow execution using the runtime identity.
- **B.** Reject the target at the resource authorization gate.
- **C.** Replace the target with an accessible repository without informing the caller.
- **D.** Request a broader token and retry the same plan.

## Question 7 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

An operation must undo a completed business effect. Which approach best satisfies the requirement?

- **A.** Roll back the local database transaction only.
- **B.** Replay the original external operation with the same arguments.
- **C.** Execute a defined compensating action and record its outcome.
- **D.** Restore the local checkpoint without inspecting the external system.

## Question 8 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

An agent definition is edited during a run. Which approach best satisfies the requirement?

- **A.** Bind the run to the selected agent version until completion.
- **B.** Apply the latest instructions immediately to all in-flight runs.
- **C.** Restart all in-flight runs whenever a definition changes.
- **D.** Use the latest version for subsequent steps without recording the change.

## Question 9 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

A supervisor delegates tasks. Which approach best satisfies the requirement?

- **A.** Track delegated tasks, their completion states and returned evidence.
- **B.** Treat successful dispatch as completion of the delegated task.
- **C.** Allow workers to independently expand the supervisor's authorization scope.
- **D.** Collect only the supervisor's final natural-language summary.

## Question 10 — Single choice

A platform team is building a reusable runtime for several engineering agents. Provider changes must not affect application contracts, and external operations must remain recoverable.

A tool returns a business error. Which approach best satisfies the requirement?

- **A.** Retry all typed business errors using exponential backoff.
- **B.** Interpret the result contract and apply the appropriate recovery policy.
- **C.** Treat a successful transport response as successful business execution.
- **D.** Convert every business error into a generic exception without preserving details.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **C** | A timeout does not establish whether the write occurred. Reconciliation prevents duplicate effects; backoff and checkpoint replay alone cannot establish remote state, and mandatory escalation is unnecessary when safe reconciliation is possible. |
| 2 | **A, C** | Business validity and authorization are distinct controls. Neither provider acceptance nor schema validity establishes permission. |
| 3 | **B** | Inject a provider-neutral runtime contract and adapt providers behind it. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 4 | **C** | Reject the transition in the execution controller and record the failure. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 5 | **B** | Run both tasks concurrently under a shared resource budget. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 6 | **B** | Reject the target at the resource authorization gate. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 7 | **C** | Execute a defined compensating action and record its outcome. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 8 | **A** | Bind the run to the selected agent version until completion. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 9 | **A** | Track delegated tasks, their completion states and returned evidence. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 10 | **B** | Interpret the result contract and apply the appropriate recovery policy. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |

</details>
