# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../../outline.md)

Original GH-600-style practice questions. These are not official exam items. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

An incident agent must investigate authentication failures without modifying production. What should the engineering team do?

- **A.** Give the agent read-only access and use a predetermined diagnostic sequence for every incident.
- **B.** Allow the agent to select read-only diagnostics within a budget, and require approval before remediation.
- **C.** Use a human-operated assistant that recommends each diagnostic step without executing it.
- **D.** Allow remediation automatically after the agent produces a high-confidence diagnosis.

## Question 2 — Multiple select

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

Which two controls should the team implement? **Select two.**

- **A.** Record actual diagnostic tool results with their run identifiers.
- **B.** Enforce a runtime budget for diagnostic iterations.
- **C.** Use model confidence as the criterion for granting temporary remediation access.
- **D.** Retain only the final incident summary to minimize storage.

## Question 3 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

A support agent must choose diagnostic steps based on new log evidence. Which approach best satisfies the requirement?

- **A.** Use a fixed runbook with a branch for each known error code.
- **B.** Use a bounded agent loop that selects diagnostics from observations.
- **C.** Use a single model response grounded in the initial logs.
- **D.** Use a planner that generates all actions before seeing diagnostic results.

## Question 4 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

A nightly export follows identical known steps. Which approach best satisfies the requirement?

- **A.** Use a deterministic scheduled workflow with explicit failure handling.
- **B.** Use an agent that replans the export on every run.
- **C.** Use a supervisor with separate extraction and export agents.
- **D.** Use an evaluator-optimizer to choose the export sequence.

## Question 5 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

An agent proposes a database change requiring approval. Which approach best satisfies the requirement?

- **A.** Allow execution and have an operator monitor the resulting audit event.
- **B.** Require a human decision before the database change is executed.
- **C.** Require a second model to approve the change.
- **D.** Allow execution when the plan passes schema validation.

## Question 6 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

A run must resume after interruption. Which approach best satisfies the requirement?

- **A.** Persist the user preferences and reconstruct the run from them.
- **B.** Retain the full conversation and replay all prior actions.
- **C.** Persist a checkpoint containing completed steps and pending execution state.
- **D.** Store only the final planned action and regenerate its prerequisites.

## Question 7 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

An agent alternates observations and actions. Which approach best satisfies the requirement?

- **A.** Plan and execute with a fixed plan before observing results.
- **B.** Evaluator-optimizer that revises a draft against a rubric.
- **C.** ReAct with observation-driven action selection.
- **D.** Sequential workflow with predetermined transitions.

## Question 8 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

A complex task needs decomposition before execution. Which approach best satisfies the requirement?

- **A.** Generate a plan and validate it before executing dependent steps.
- **B.** Execute the first suggested action and derive the remaining plan afterward.
- **C.** Use concurrent execution for all subtasks to minimize latency.
- **D.** Use evaluator-optimizer only after all actions have executed.

## Question 9 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

A draft needs iterative improvement against a rubric. Which approach best satisfies the requirement?

- **A.** Use a fixed sequence of two model calls regardless of quality.
- **B.** Use an evaluator-optimizer with a rubric and bounded iterations.
- **C.** Use a supervisor that delegates the same draft to several workers without scoring.
- **D.** Use ReAct to select external tools even though the task only requires draft revision.

## Question 10 — Single choice

A SaaS support team is introducing an incident investigation agent. Production changes require explicit approval, and the team must retain evidence of diagnostic decisions.

An agent reports a successful external change. Which approach best satisfies the requirement?

- **A.** Verify the generated plan against its schema.
- **B.** Compare the agent's summary with its original intent.
- **C.** Ask a second model to review the reported outcome.
- **D.** Inspect the external system's resulting state or authoritative receipt.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **B** | Adaptive read-only execution meets the investigation goal without granting remediation authority; fixed sequences and manual execution reduce adaptability or autonomy, while confidence cannot authorize writes. |
| 2 | **A, B** | Evidence and execution budgets support accountability and bounded autonomy; confidence is not authorization and summaries omit execution evidence. |
| 3 | **B** | Use a bounded agent loop that selects diagnostics from observations. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 4 | **A** | Use a deterministic scheduled workflow with explicit failure handling. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 5 | **B** | Require a human decision before the database change is executed. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 6 | **C** | Persist a checkpoint containing completed steps and pending execution state. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 7 | **C** | ReAct with observation-driven action selection. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 8 | **A** | Generate a plan and validate it before executing dependent steps. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 9 | **B** | Use an evaluator-optimizer with a rubric and bounded iterations. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 10 | **D** | Inspect the external system's resulting state or authoritative receipt. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |

</details>
