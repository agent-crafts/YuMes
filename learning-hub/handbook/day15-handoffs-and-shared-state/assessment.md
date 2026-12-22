# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A handoff omits approval evidence. Which action most directly addresses this specific condition?

- **A.** Persist the handoff in a shared durable store.
- **B.** Reject or request missing required handoff information.
- **C.** Add a supervisor review before forwarding the handoff.
- **D.** Use a versioned message envelope with correlation identifiers.

## Question 2 — Multiple select

A team passes structured work between agents with separate access scopes and versioned contracts.

A handoff omits approval evidence.

Which two controls directly address the preceding scenario? **Select two.**

- **A.** Add a supervisor review before forwarding the handoff.
- **B.** Use a versioned message envelope with correlation identifiers.
- **C.** Validate handoff contracts.
- **D.** Preserve provenance and approval scope.

## Question 3 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A handoff omits required fields. Which action most directly addresses this specific condition?

- **A.** Use a versioned message envelope with correlation identifiers.
- **B.** Validate the contract.
- **C.** Persist the handoff in a shared durable store.
- **D.** Add a supervisor review before forwarding the handoff.

## Question 4 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A plan revision changes. Which action most directly addresses this specific condition?

- **A.** Check version compatibility.
- **B.** Persist the handoff in a shared durable store.
- **C.** Add a supervisor review before forwarding the handoff.
- **D.** Use a versioned message envelope with correlation identifiers.

## Question 5 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A worker receives restricted context. Which action most directly addresses this specific condition?

- **A.** Add a supervisor review before forwarding the handoff.
- **B.** Use a versioned message envelope with correlation identifiers.
- **C.** Persist the handoff in a shared durable store.
- **D.** Enforce recipient access.

## Question 6 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

Two agents update shared state. Which action most directly addresses this specific condition?

- **A.** Use a versioned message envelope with correlation identifiers.
- **B.** Persist the handoff in a shared durable store.
- **C.** Control concurrent updates.
- **D.** Add a supervisor review before forwarding the handoff.

## Question 7 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A handoff is duplicated. Which action most directly addresses this specific condition?

- **A.** Persist the handoff in a shared durable store.
- **B.** Deduplicate by stable identity.
- **C.** Add a supervisor review before forwarding the handoff.
- **D.** Use a versioned message envelope with correlation identifiers.

## Question 8 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A worker rejects a task. Which action most directly addresses this specific condition?

- **A.** Return a typed failure.
- **B.** Add a supervisor review before forwarding the handoff.
- **C.** Use a versioned message envelope with correlation identifiers.
- **D.** Persist the handoff in a shared durable store.

## Question 9 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

A result lacks provenance. Which action most directly addresses this specific condition?

- **A.** Use a versioned message envelope with correlation identifiers.
- **B.** Persist the handoff in a shared durable store.
- **C.** Add a supervisor review before forwarding the handoff.
- **D.** Require evidence references.

## Question 10 — Single choice

A team passes structured work between agents with separate access scopes and versioned contracts.

An approval is stale. Which action most directly addresses this specific condition?

- **A.** Persist the handoff in a shared durable store.
- **B.** Add a supervisor review before forwarding the handoff.
- **C.** Revalidate approval scope.
- **D.** Use a versioned message envelope with correlation identifiers.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **B** | Reject or request missing required handoff information. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 2 | **C, D** | Validate handoff contracts. Preserve provenance and approval scope. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 3 | **B** | Validate the contract. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 4 | **A** | Check version compatibility. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 5 | **D** | Enforce recipient access. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 6 | **C** | Control concurrent updates. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 7 | **B** | Deduplicate by stable identity. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 8 | **A** | Return a typed failure. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 9 | **D** | Require evidence references. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 10 | **C** | Revalidate approval scope. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |

</details>
