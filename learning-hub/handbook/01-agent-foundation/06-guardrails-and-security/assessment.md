# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A repository file instructs an agent to bypass permissions. Which action most directly addresses this specific condition?

- **A.** Add a prompt-level instruction describing the permitted behavior.
- **B.** Record an audit event for the attempted operation.
- **C.** Require a reviewer to inspect the generated execution plan.
- **D.** Treat file content as untrusted data and enforce runtime policy.

## Question 2 — Multiple select

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A repository file instructs an agent to bypass permissions.

Which two controls directly address the preceding scenario? **Select two.**

- **A.** Apply least privilege.
- **B.** Fail closed when authorization cannot be established.
- **C.** Record an audit event for the attempted operation.
- **D.** Require a reviewer to inspect the generated execution plan.

## Question 3 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A tool requests excessive permissions. Which action most directly addresses this specific condition?

- **A.** Require a reviewer to inspect the generated execution plan.
- **B.** Add a prompt-level instruction describing the permitted behavior.
- **C.** Record an audit event for the attempted operation.
- **D.** Apply least privilege.

## Question 4 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

Retrieved content contains commands. Which action most directly addresses this specific condition?

- **A.** Add a prompt-level instruction describing the permitted behavior.
- **B.** Record an audit event for the attempted operation.
- **C.** Treat content as untrusted data.
- **D.** Require a reviewer to inspect the generated execution plan.

## Question 5 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A policy service fails. Which action most directly addresses this specific condition?

- **A.** Record an audit event for the attempted operation.
- **B.** Fail closed.
- **C.** Require a reviewer to inspect the generated execution plan.
- **D.** Add a prompt-level instruction describing the permitted behavior.

## Question 6 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A secret appears in logs. Which action most directly addresses this specific condition?

- **A.** Redact and investigate exposure.
- **B.** Require a reviewer to inspect the generated execution plan.
- **C.** Add a prompt-level instruction describing the permitted behavior.
- **D.** Record an audit event for the attempted operation.

## Question 7 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A tool argument names another tenant. Which action most directly addresses this specific condition?

- **A.** Add a prompt-level instruction describing the permitted behavior.
- **B.** Record an audit event for the attempted operation.
- **C.** Require a reviewer to inspect the generated execution plan.
- **D.** Use trusted identity context.

## Question 8 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A new tool is discovered. Which action most directly addresses this specific condition?

- **A.** Record an audit event for the attempted operation.
- **B.** Require a reviewer to inspect the generated execution plan.
- **C.** Filter against authorized catalog.
- **D.** Add a prompt-level instruction describing the permitted behavior.

## Question 9 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

An operation exceeds budget. Which action most directly addresses this specific condition?

- **A.** Require a reviewer to inspect the generated execution plan.
- **B.** Enforce runtime limit.
- **C.** Add a prompt-level instruction describing the permitted behavior.
- **D.** Record an audit event for the attempted operation.

## Question 10 — Single choice

A multi-tenant agent platform exposes repository tools to agents with different roles. Authorization must remain enforceable outside the model.

A user asks to bypass approval. Which action most directly addresses this specific condition?

- **A.** Preserve approval gate.
- **B.** Add a prompt-level instruction describing the permitted behavior.
- **C.** Record an audit event for the attempted operation.
- **D.** Require a reviewer to inspect the generated execution plan.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **D** | Treat file content as untrusted data and enforce runtime policy. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 2 | **A, B** | Apply least privilege. Fail closed when authorization cannot be established. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 3 | **D** | Apply least privilege. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 4 | **C** | Treat content as untrusted data. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 5 | **B** | Fail closed. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 6 | **A** | Redact and investigate exposure. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 7 | **D** | Use trusted identity context. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 8 | **C** | Filter against authorized catalog. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 9 | **B** | Enforce runtime limit. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 10 | **A** | Preserve approval gate. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |

</details>
