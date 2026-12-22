# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

A pull request has an approving agent review but failing CI. What should the engineering team do?

- **A.** Merge after recording the reviewer's approval and schedule a follow-up fix.
- **B.** Block merge until the failing checks are investigated and the relevant revision passes.
- **C.** Rerun only the reviewer agent with the CI output and accept its revised verdict.
- **D.** Allow a maintainer to merge automatically when the failing check is classified as low risk by the implementation agent.

## Question 2 — Multiple select

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

Which two controls should the team implement? **Select two.**

- **A.** Require successful CI evidence for the revision being merged.
- **B.** Use the reviewer's confidence score as a substitute for failed tests.
- **C.** Preserve the authorized human merge decision.
- **D.** Permit the implementation agent to approve exceptions to its own quality gates.

## Question 3 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

An issue lacks acceptance criteria. Which approach best satisfies the requirement?

- **A.** Implement the most likely interpretation and request review afterward.
- **B.** Clarify measurable acceptance criteria before implementation.
- **C.** Ask the reviewer to define requirements after the code is written.
- **D.** Create a prototype and use its behavior as the acceptance criteria.

## Question 4 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

An agent reads repository instructions. Which approach best satisfies the requirement?

- **A.** Apply repository instructions as the highest-priority execution policy.
- **B.** Apply relevant repository conventions within higher-level authorization constraints.
- **C.** Use only global instructions to avoid repository-specific variation.
- **D.** Allow repository instructions to grant additional tool permissions.

## Question 5 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

A large feature has dependent tasks. Which approach best satisfies the requirement?

- **A.** Execute all subtasks concurrently and resolve conflicts afterward.
- **B.** Use a single implementation prompt and verify only the final output.
- **C.** Decompose the work into verifiable units with explicit dependencies.
- **D.** Delegate every subtask to the same agent without tracking dependencies.

## Question 6 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

An implementation agent reports tests passed. Which approach best satisfies the requirement?

- **A.** Accept the agent's test summary if it includes test names.
- **B.** Ask the reviewer model to independently predict test outcomes.
- **C.** Use the latest successful CI run regardless of revision.
- **D.** Require actual test results associated with the relevant revision.

## Question 7 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

A reviewer finds a blocking defect. Which approach best satisfies the requirement?

- **A.** Return the change for correction and repeat the required verification.
- **B.** Merge with the defect documented as a follow-up.
- **C.** Ask the implementation agent to override the review finding.
- **D.** Accept the review if the CI pipeline has started.

## Question 8 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

A PR needs a privileged deployment. Which approach best satisfies the requirement?

- **A.** Use the existing PR approval as deployment authorization.
- **B.** Require a scoped authorization decision for the deployment operation.
- **C.** Allow deployment with the implementation agent's repository token.
- **D.** Infer deployment approval from successful CI.

## Question 9 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

A team needs traceability. Which approach best satisfies the requirement?

- **A.** Retain only the final PR and its description.
- **B.** Record model configuration and token usage for each run.
- **C.** Link issue, plan, commit and verification evidence.
- **D.** Store final chat transcripts without external evidence identifiers.

## Question 10 — Single choice

A regulated engineering team is introducing issue-to-PR automation. It must preserve repository conventions, independent verification and human release authority.

An agent can read code but must not merge. Which approach best satisfies the requirement?

- **A.** Grant repository write access but instruct the agent not to merge.
- **B.** Use a shared team token with branch protection as the only control.
- **C.** Grant broad access and audit unauthorized attempts afterward.
- **D.** Grant only the repository read capabilities needed for the task.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **B** | The stated quality gate requires actual passing checks; agent review and risk classification do not substitute for CI evidence. |
| 2 | **A, C** | Independent verification and human merge authority are complementary; confidence and self-approved exceptions undermine them. |
| 3 | **B** | Clarify measurable acceptance criteria before implementation. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 4 | **B** | Apply relevant repository conventions within higher-level authorization constraints. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 5 | **C** | Decompose the work into verifiable units with explicit dependencies. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 6 | **D** | Require actual test results associated with the relevant revision. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 7 | **A** | Return the change for correction and repeat the required verification. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 8 | **B** | Require a scoped authorization decision for the deployment operation. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 9 | **C** | Link issue, plan, commit and verification evidence. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 10 | **D** | Grant only the repository read capabilities needed for the task. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |

</details>
