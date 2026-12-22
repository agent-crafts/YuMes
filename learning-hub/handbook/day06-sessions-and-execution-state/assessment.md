# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

A user resumes a session after an agent version changes. What should the engineering team do?

- **A.** Persist the entire conversation as an immutable transcript.
- **B.** Use a versioned session snapshot at the start of each run.
- **C.** Bind history to the authorized user and compatible agent version.
- **D.** Serialize requests through a per-session queue.

## Question 2 — Multiple select

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

A user resumes a session after an agent version changes.

Which two controls directly address the preceding failure condition? **Select two.**

- **A.** Track relevant version metadata.
- **B.** Use a versioned session snapshot at the start of each run.
- **C.** Serialize requests through a per-session queue.
- **D.** Isolate session ownership.

## Question 3 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, two users share a session identifier. Which action most directly addresses this specific condition before further processing?

- **A.** Serialize requests through a per-session queue.
- **B.** Persist the entire conversation as an immutable transcript.
- **C.** Use a versioned session snapshot at the start of each run.
- **D.** Enforce ownership checks.

## Question 4 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, agent version changes. Which action most directly addresses this specific condition before further processing?

- **A.** Persist the entire conversation as an immutable transcript.
- **B.** Use a versioned session snapshot at the start of each run.
- **C.** Check compatibility before replay.
- **D.** Serialize requests through a per-session queue.

## Question 5 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, conversation grows. Which action most directly addresses this specific condition before further processing?

- **A.** Use a versioned session snapshot at the start of each run.
- **B.** Bound retained history.
- **C.** Serialize requests through a per-session queue.
- **D.** Persist the entire conversation as an immutable transcript.

## Question 6 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, concurrent messages arrive. Which action most directly addresses this specific condition before further processing?

- **A.** Control state updates.
- **B.** Serialize requests through a per-session queue.
- **C.** Persist the entire conversation as an immutable transcript.
- **D.** Use a versioned session snapshot at the start of each run.

## Question 7 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, user starts new chat. Which action most directly addresses this specific condition before further processing?

- **A.** Persist the entire conversation as an immutable transcript.
- **B.** Use a versioned session snapshot at the start of each run.
- **C.** Serialize requests through a per-session queue.
- **D.** Create isolated session.

## Question 8 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, run interrupted. Which action most directly addresses this specific condition before further processing?

- **A.** Use a versioned session snapshot at the start of each run.
- **B.** Serialize requests through a per-session queue.
- **C.** Preserve execution state separately.
- **D.** Persist the entire conversation as an immutable transcript.

## Question 9 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, session expires. Which action most directly addresses this specific condition before further processing?

- **A.** Serialize requests through a per-session queue.
- **B.** Apply retention policy.
- **C.** Persist the entire conversation as an immutable transcript.
- **D.** Use a versioned session snapshot at the start of each run.

## Question 10 — Single choice

A multi-tenant engineering assistant supports resumable conversations and concurrent requests. The service must preserve ownership and reproducibility.

In an agentic engineering system, history contains tool output. Which action most directly addresses this specific condition before further processing?

- **A.** Preserve provenance.
- **B.** Persist the entire conversation as an immutable transcript.
- **C.** Use a versioned session snapshot at the start of each run.
- **D.** Serialize requests through a per-session queue.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **C** | Bind history to the authorized user and compatible agent version. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 2 | **A, D** | Track relevant version metadata. Isolate session ownership. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 3 | **D** | Enforce ownership checks. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 4 | **C** | Check compatibility before replay. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 5 | **B** | Bound retained history. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 6 | **A** | Control state updates. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 7 | **D** | Create isolated session. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 8 | **C** | Preserve execution state separately. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 9 | **B** | Apply retention policy. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 10 | **A** | Preserve provenance. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |

</details>
