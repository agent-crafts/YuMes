# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../../outline.md)

Original scenario-based practice questions. Choose the best answer under the stated constraints.

## Question 1 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

Atlas discovers a repository write tool while assigned a read-only investigation. What should the engineering team do?

- **A.** Expose only authorized capabilities and enforce authorization again at invocation.
- **B.** Expose the full catalog but filter calls using the agent's role instructions.
- **C.** Filter the catalog at discovery and trust every subsequent call from the same session.
- **D.** Expose read and write tools but require schema validation before invocation.

## Question 2 — Multiple select

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

Which two controls should the team implement? **Select two.**

- **A.** Validate arguments against the tool contract.
- **B.** Use the tool description as the authoritative access policy.
- **C.** Enforce resource authorization independently of schema validation.
- **D.** Reuse the MCP connection's negotiated capabilities as proof of user permission.

## Question 3 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A C# function is registered but never called. Which approach best satisfies the requirement?

- **A.** Registration executes the function to infer its result schema.
- **B.** Registration exposes callable metadata; invocation is a separate operation.
- **C.** Registration validates the function's external business effects.
- **D.** Registration authorizes the function for every agent in the host.

## Question 4 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A tool receives an argument of the wrong type. Which approach best satisfies the requirement?

- **A.** Convert the value to a compatible type without checking the contract.
- **B.** Invoke the function and classify any resulting exception.
- **C.** Reject the incompatible argument during schema or binding validation.
- **D.** Ask the model to decide whether the declared type is required.

## Question 5 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A valid request violates a business rule. Which approach best satisfies the requirement?

- **A.** Accept the request because the schema is valid.
- **B.** Reject the request during semantic validation of business invariants.
- **C.** Treat successful discovery as evidence that the request is permitted.
- **D.** Change the requested value to a valid default without notifying the caller.

## Question 6 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

An invocation-time authorization check cannot reach its policy service. Which approach best satisfies the requirement?

- **A.** Use the last successful authorization decision regardless of its scope or expiry.
- **B.** Execute read-only tools automatically and audit them afterward.
- **C.** Fail closed before executing the operation.
- **D.** Delegate the authorization decision to the model using its current context.

## Question 7 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A team needs reusable remote capabilities across hosts. Which approach best satisfies the requirement?

- **A.** Implement separate provider-specific adapters in every host.
- **B.** Use MCP to expose reusable capabilities with explicit access controls.
- **C.** Share a prompt library that describes remote operations without a callable interface.
- **D.** Use a shared REST client and assume all hosts have identical integration requirements.

## Question 8 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A client receives a JSON-RPC response ID. Which approach best satisfies the requirement?

- **A.** Use the ID to correlate the response with the corresponding request.
- **B.** Use the ID as a durable idempotency guarantee across retries.
- **C.** Use the ID to identify the authenticated tenant.
- **D.** Use the ID as proof that the tool invocation was authorized.

## Question 9 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A tool call needs trusted tenant identity. Which approach best satisfies the requirement?

- **A.** Accept the tenant identifier from the model's structured arguments.
- **B.** Infer the tenant from the selected tool's name.
- **C.** Use a tenant identifier configured globally for the host.
- **D.** Inject the tenant identity from authenticated execution context.

## Question 10 — Single choice

YuMes is integrating native C# functions and remote MCP capabilities. Tool execution must remain auditable, tenant-isolated and subject to runtime authorization.

A tool returns a successful transport response containing a business error. Which approach best satisfies the requirement?

- **A.** Treat the successful transport status as completion of the business operation.
- **B.** Retry the request immediately regardless of the error classification.
- **C.** Inspect the result contract and classify the business error before deciding recovery.
- **D.** Ask the model to infer success from the response's natural-language summary.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **A** | Catalog filtering reduces exposure, while invocation-time authorization protects against stale permissions and bypasses. Prompt instructions, discovery filtering alone and schema validation do not enforce current permission. |
| 2 | **A, C** | Contract validation and authorization address different risks. Descriptions and capability negotiation do not establish user authorization. |
| 3 | **B** | Registration exposes callable metadata; invocation is a separate operation. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 4 | **C** | Reject the incompatible argument during schema or binding validation. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 5 | **B** | Reject the request during semantic validation of business invariants. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 6 | **C** | Fail closed before executing the operation. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 7 | **B** | Use MCP to expose reusable capabilities with explicit access controls. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 8 | **A** | Use the ID to correlate the response with the corresponding request. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 9 | **D** | Inject the tenant identity from authenticated execution context. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |
| 10 | **C** | Inspect the result contract and classify the business error before deciding recovery. This addresses the stated requirement directly; the competing approaches omit a required control, change the execution boundary, or solve a different problem. |

</details>
