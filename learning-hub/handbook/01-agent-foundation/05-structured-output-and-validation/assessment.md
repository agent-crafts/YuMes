# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

A structured plan passes schema validation but violates a business invariant. What should the engineering team do?

- **A.** Add a downstream exception handler and retain the original model output.
- **B.** Use a stricter generation prompt and monitor rejected outputs.
- **C.** Apply a bounded regeneration policy before downstream processing.
- **D.** Reject the plan at semantic validation.

## Question 2 — Multiple select

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

A structured plan passes schema validation but violates a business invariant.

Which two controls directly address the preceding failure condition? **Select two.**

- **A.** Validate required fields.
- **B.** Check business constraints.
- **C.** Use a stricter generation prompt and monitor rejected outputs.
- **D.** Apply a bounded regeneration policy before downstream processing.

## Question 3 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, required field missing. Which action most directly addresses this specific condition before further processing?

- **A.** Reject against schema.
- **B.** Apply a bounded regeneration policy before downstream processing.
- **C.** Add a downstream exception handler and retain the original model output.
- **D.** Use a stricter generation prompt and monitor rejected outputs.

## Question 4 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, valid schema but impossible deadline. Which action most directly addresses this specific condition before further processing?

- **A.** Add a downstream exception handler and retain the original model output.
- **B.** Use a stricter generation prompt and monitor rejected outputs.
- **C.** Apply a bounded regeneration policy before downstream processing.
- **D.** Check business invariants.

## Question 5 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, unknown enum value. Which action most directly addresses this specific condition before further processing?

- **A.** Use a stricter generation prompt and monitor rejected outputs.
- **B.** Apply a bounded regeneration policy before downstream processing.
- **C.** Reject invalid contract value.
- **D.** Add a downstream exception handler and retain the original model output.

## Question 6 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, model emits prose instead of JSON. Which action most directly addresses this specific condition before further processing?

- **A.** Apply a bounded regeneration policy before downstream processing.
- **B.** Request bounded regeneration.
- **C.** Add a downstream exception handler and retain the original model output.
- **D.** Use a stricter generation prompt and monitor rejected outputs.

## Question 7 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, valid plan targets forbidden resource. Which action most directly addresses this specific condition before further processing?

- **A.** Check authorization.
- **B.** Add a downstream exception handler and retain the original model output.
- **C.** Use a stricter generation prompt and monitor rejected outputs.
- **D.** Apply a bounded regeneration policy before downstream processing.

## Question 8 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, contract evolves. Which action most directly addresses this specific condition before further processing?

- **A.** Use a stricter generation prompt and monitor rejected outputs.
- **B.** Apply a bounded regeneration policy before downstream processing.
- **C.** Add a downstream exception handler and retain the original model output.
- **D.** Version the schema.

## Question 9 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, downstream parser fails. Which action most directly addresses this specific condition before further processing?

- **A.** Apply a bounded regeneration policy before downstream processing.
- **B.** Add a downstream exception handler and retain the original model output.
- **C.** Record validation failure.
- **D.** Use a stricter generation prompt and monitor rejected outputs.

## Question 10 — Single choice

A financial operations agent produces structured plans consumed by a workflow engine. Invalid plans must not trigger external actions.

In an agentic engineering system, optional field absent. Which action most directly addresses this specific condition before further processing?

- **A.** Add a downstream exception handler and retain the original model output.
- **B.** Apply documented default only.
- **C.** Use a stricter generation prompt and monitor rejected outputs.
- **D.** Apply a bounded regeneration policy before downstream processing.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **D** | Reject the plan at semantic validation. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 2 | **A, B** | Validate required fields. Check business constraints. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 3 | **A** | Reject against schema. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 4 | **D** | Check business invariants. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 5 | **C** | Reject invalid contract value. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 6 | **B** | Request bounded regeneration. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 7 | **A** | Check authorization. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 8 | **D** | Version the schema. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 9 | **C** | Record validation failure. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 10 | **B** | Apply documented default only. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |

</details>
