# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

Implementation depends on an approved design. Which action most directly addresses this specific condition?

- **A.** Use a sequential workflow with explicit completion events.
- **B.** Use bounded concurrent execution for independent work.
- **C.** Sequence dependent tasks and parallelize independent checks.
- **D.** Delegate scheduling to a supervisor with a task registry.

## Question 2 — Multiple select

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

Implementation depends on an approved design.

Which two controls directly address the preceding scenario? **Select two.**

- **A.** Define failure propagation.
- **B.** Use bounded concurrent execution for independent work.
- **C.** Delegate scheduling to a supervisor with a task registry.
- **D.** Represent dependencies.

## Question 3 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

Two tasks share a mutable resource. Which action most directly addresses this specific condition?

- **A.** Delegate scheduling to a supervisor with a task registry.
- **B.** Use a sequential workflow with explicit completion events.
- **C.** Coordinate conflicting writes.
- **D.** Use bounded concurrent execution for independent work.

## Question 4 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

A task needs an approved plan. Which action most directly addresses this specific condition?

- **A.** Use a sequential workflow with explicit completion events.
- **B.** Enforce prerequisite completion.
- **C.** Use bounded concurrent execution for independent work.
- **D.** Delegate scheduling to a supervisor with a task registry.

## Question 5 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

Independent checks run slowly. Which action most directly addresses this specific condition?

- **A.** Use bounded concurrency.
- **B.** Use bounded concurrent execution for independent work.
- **C.** Delegate scheduling to a supervisor with a task registry.
- **D.** Use a sequential workflow with explicit completion events.

## Question 6 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

A supervisor loses a worker result. Which action most directly addresses this specific condition?

- **A.** Delegate scheduling to a supervisor with a task registry.
- **B.** Use a sequential workflow with explicit completion events.
- **C.** Use bounded concurrent execution for independent work.
- **D.** Track delegated execution state.

## Question 7 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

A workflow loops indefinitely. Which action most directly addresses this specific condition?

- **A.** Use a sequential workflow with explicit completion events.
- **B.** Use bounded concurrent execution for independent work.
- **C.** Enforce iteration limits.
- **D.** Delegate scheduling to a supervisor with a task registry.

## Question 8 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

A worker cannot finish. Which action most directly addresses this specific condition?

- **A.** Use bounded concurrent execution for independent work.
- **B.** Apply failure propagation policy.
- **C.** Delegate scheduling to a supervisor with a task registry.
- **D.** Use a sequential workflow with explicit completion events.

## Question 9 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

A handoff changes responsibility. Which action most directly addresses this specific condition?

- **A.** Record ownership transfer.
- **B.** Delegate scheduling to a supervisor with a task registry.
- **C.** Use a sequential workflow with explicit completion events.
- **D.** Use bounded concurrent execution for independent work.

## Question 10 — Single choice

An orchestration service coordinates dependent implementation and verification tasks under a shared execution budget.

A workflow needs predictable ordering. Which action most directly addresses this specific condition?

- **A.** Use a sequential workflow with explicit completion events.
- **B.** Use bounded concurrent execution for independent work.
- **C.** Delegate scheduling to a supervisor with a task registry.
- **D.** Use explicit sequential orchestration.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **C** | Sequence dependent tasks and parallelize independent checks. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 2 | **A, D** | Define failure propagation. Represent dependencies. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 3 | **C** | Coordinate conflicting writes. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 4 | **B** | Enforce prerequisite completion. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 5 | **A** | Use bounded concurrency. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 6 | **D** | Track delegated execution state. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 7 | **C** | Enforce iteration limits. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 8 | **B** | Apply failure propagation policy. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 9 | **A** | Record ownership transfer. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 10 | **D** | Use explicit sequential orchestration. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |

</details>
