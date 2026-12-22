# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

An external operation may have succeeded before a crash. What should the engineering team do?

- **A.** Reconcile external state using a stable operation identity.
- **B.** Restore the most recent local checkpoint and replay pending work.
- **C.** Use bounded exponential backoff for transient errors.
- **D.** Route uncertain outcomes to an operator for reconciliation.

## Question 2 — Multiple select

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

An external operation may have succeeded before a crash.

Which two controls directly address the preceding failure condition? **Select two.**

- **A.** Use bounded exponential backoff for transient errors.
- **B.** Persist recovery checkpoints.
- **C.** Use idempotency where supported.
- **D.** Route uncertain outcomes to an operator for reconciliation.

## Question 3 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, write succeeds before crash. Which action most directly addresses this specific condition before further processing?

- **A.** Route uncertain outcomes to an operator for reconciliation.
- **B.** Reconcile external state.
- **C.** Restore the most recent local checkpoint and replay pending work.
- **D.** Use bounded exponential backoff for transient errors.

## Question 4 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, transient read failure. Which action most directly addresses this specific condition before further processing?

- **A.** Retry with bounded backoff.
- **B.** Restore the most recent local checkpoint and replay pending work.
- **C.** Use bounded exponential backoff for transient errors.
- **D.** Route uncertain outcomes to an operator for reconciliation.

## Question 5 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, permanent validation failure. Which action most directly addresses this specific condition before further processing?

- **A.** Use bounded exponential backoff for transient errors.
- **B.** Route uncertain outcomes to an operator for reconciliation.
- **C.** Restore the most recent local checkpoint and replay pending work.
- **D.** Stop and report.

## Question 6 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, checkpoint is stale. Which action most directly addresses this specific condition before further processing?

- **A.** Route uncertain outcomes to an operator for reconciliation.
- **B.** Restore the most recent local checkpoint and replay pending work.
- **C.** Validate state before resume.
- **D.** Use bounded exponential backoff for transient errors.

## Question 7 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, duplicate event arrives. Which action most directly addresses this specific condition before further processing?

- **A.** Restore the most recent local checkpoint and replay pending work.
- **B.** Deduplicate using stable identity.
- **C.** Use bounded exponential backoff for transient errors.
- **D.** Route uncertain outcomes to an operator for reconciliation.

## Question 8 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, partial transaction spans services. Which action most directly addresses this specific condition before further processing?

- **A.** Use defined compensation.
- **B.** Use bounded exponential backoff for transient errors.
- **C.** Route uncertain outcomes to an operator for reconciliation.
- **D.** Restore the most recent local checkpoint and replay pending work.

## Question 9 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, retry budget exhausted. Which action most directly addresses this specific condition before further processing?

- **A.** Route uncertain outcomes to an operator for reconciliation.
- **B.** Restore the most recent local checkpoint and replay pending work.
- **C.** Use bounded exponential backoff for transient errors.
- **D.** Escalate failure.

## Question 10 — Single choice

A provisioning agent invokes remote APIs that can fail independently of its local database. Recovery must avoid duplicate effects.

In an agentic engineering system, cancellation arrives during write. Which action most directly addresses this specific condition before further processing?

- **A.** Restore the most recent local checkpoint and replay pending work.
- **B.** Use bounded exponential backoff for transient errors.
- **C.** Determine external outcome.
- **D.** Route uncertain outcomes to an operator for reconciliation.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **A** | Reconcile external state using a stable operation identity. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 2 | **B, C** | Persist recovery checkpoints. Use idempotency where supported. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 3 | **B** | Reconcile external state. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 4 | **A** | Retry with bounded backoff. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 5 | **D** | Stop and report. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 6 | **C** | Validate state before resume. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 7 | **B** | Deduplicate using stable identity. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 8 | **A** | Use defined compensation. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 9 | **D** | Escalate failure. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 10 | **C** | Determine external outcome. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |

</details>
