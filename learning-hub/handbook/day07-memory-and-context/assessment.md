# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

A repository is too large for the context window. What should the engineering team do?

- **A.** Increase the retrieval candidate count and rerank by semantic similarity.
- **B.** Retrieve relevant authorized evidence within a budget.
- **C.** Cache retrieved documents for the duration of a run.
- **D.** Summarize retrieved evidence before constructing the prompt.

## Question 2 — Multiple select

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

A repository is too large for the context window.

Which two controls directly address the preceding failure condition? **Select two.**

- **A.** Cache retrieved documents for the duration of a run.
- **B.** Summarize retrieved evidence before constructing the prompt.
- **C.** Check access before retrieval.
- **D.** Track evidence provenance.

## Question 3 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, retrieved file is obsolete. Which action most directly addresses this specific condition before further processing?

- **A.** Summarize retrieved evidence before constructing the prompt.
- **B.** Increase the retrieval candidate count and rerank by semantic similarity.
- **C.** Check source revision.
- **D.** Cache retrieved documents for the duration of a run.

## Question 4 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, user requests restricted context. Which action most directly addresses this specific condition before further processing?

- **A.** Increase the retrieval candidate count and rerank by semantic similarity.
- **B.** Filter before retrieval.
- **C.** Cache retrieved documents for the duration of a run.
- **D.** Summarize retrieved evidence before constructing the prompt.

## Question 5 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, context exceeds budget. Which action most directly addresses this specific condition before further processing?

- **A.** Rank relevant evidence.
- **B.** Cache retrieved documents for the duration of a run.
- **C.** Summarize retrieved evidence before constructing the prompt.
- **D.** Increase the retrieval candidate count and rerank by semantic similarity.

## Question 6 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, memory contains injected instructions. Which action most directly addresses this specific condition before further processing?

- **A.** Summarize retrieved evidence before constructing the prompt.
- **B.** Increase the retrieval candidate count and rerank by semantic similarity.
- **C.** Cache retrieved documents for the duration of a run.
- **D.** Treat retrieved content as data.

## Question 7 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, duplicate memories conflict. Which action most directly addresses this specific condition before further processing?

- **A.** Increase the retrieval candidate count and rerank by semantic similarity.
- **B.** Cache retrieved documents for the duration of a run.
- **C.** Resolve using provenance.
- **D.** Summarize retrieved evidence before constructing the prompt.

## Question 8 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, user requests deletion. Which action most directly addresses this specific condition before further processing?

- **A.** Cache retrieved documents for the duration of a run.
- **B.** Apply retention and deletion policy.
- **C.** Summarize retrieved evidence before constructing the prompt.
- **D.** Increase the retrieval candidate count and rerank by semantic similarity.

## Question 9 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, search returns irrelevant matches. Which action most directly addresses this specific condition before further processing?

- **A.** Evaluate retrieval relevance.
- **B.** Summarize retrieved evidence before constructing the prompt.
- **C.** Increase the retrieval candidate count and rerank by semantic similarity.
- **D.** Cache retrieved documents for the duration of a run.

## Question 10 — Single choice

A repository assistant retrieves context from a changing codebase. It must respect access boundaries and fit within a fixed token budget.

In an agentic engineering system, personal data is unnecessary. Which action most directly addresses this specific condition before further processing?

- **A.** Increase the retrieval candidate count and rerank by semantic similarity.
- **B.** Cache retrieved documents for the duration of a run.
- **C.** Summarize retrieved evidence before constructing the prompt.
- **D.** Minimize stored content.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **B** | Retrieve relevant authorized evidence within a budget. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 2 | **C, D** | Check access before retrieval. Track evidence provenance. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 3 | **C** | Check source revision. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 4 | **B** | Filter before retrieval. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 5 | **A** | Rank relevant evidence. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 6 | **D** | Treat retrieved content as data. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 7 | **C** | Resolve using provenance. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 8 | **B** | Apply retention and deletion policy. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 9 | **A** | Evaluate retrieval relevance. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |
| 10 | **D** | Minimize stored content. The decision must address the specific failure or requirement, rather than merely improve the surrounding process. |

</details>
