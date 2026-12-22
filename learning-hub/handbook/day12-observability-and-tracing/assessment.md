# Daily Assessment

[Theory](README.md) · [Lab](Lab.md) · [Progress outline](../outline.md)

Original scenario-based practice questions, provisional until the lesson is completed and reviewed. Choose the best answer under the stated constraints.

## Question 1 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A run is slow and its bottleneck is unknown. Which action most directly addresses this specific condition?

- **A.** Correlate model and tool spans with durations.
- **B.** Collect aggregate metrics at the service boundary.
- **C.** Increase trace sampling for the affected workload.
- **D.** Add structured logs to the model invocation stage.

## Question 2 — Multiple select

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A run is slow and its bottleneck is unknown.

Which two controls directly address the preceding scenario? **Select two.**

- **A.** Increase trace sampling for the affected workload.
- **B.** Correlate spans with run identity.
- **C.** Redact sensitive telemetry.
- **D.** Add structured logs to the model invocation stage.

## Question 3 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A trace spans multiple services. Which action most directly addresses this specific condition?

- **A.** Propagate correlation identifiers.
- **B.** Add structured logs to the model invocation stage.
- **C.** Collect aggregate metrics at the service boundary.
- **D.** Increase trace sampling for the affected workload.

## Question 4 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A tool span contains credentials. Which action most directly addresses this specific condition?

- **A.** Collect aggregate metrics at the service boundary.
- **B.** Increase trace sampling for the affected workload.
- **C.** Add structured logs to the model invocation stage.
- **D.** Redact sensitive fields.

## Question 5 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

Latency varies by provider. Which action most directly addresses this specific condition?

- **A.** Increase trace sampling for the affected workload.
- **B.** Add structured logs to the model invocation stage.
- **C.** Measure provider-specific durations.
- **D.** Collect aggregate metrics at the service boundary.

## Question 6 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A run fails before tool execution. Which action most directly addresses this specific condition?

- **A.** Add structured logs to the model invocation stage.
- **B.** Record the failure stage.
- **C.** Collect aggregate metrics at the service boundary.
- **D.** Increase trace sampling for the affected workload.

## Question 7 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

Trace volume is excessive. Which action most directly addresses this specific condition?

- **A.** Apply deliberate sampling.
- **B.** Collect aggregate metrics at the service boundary.
- **C.** Increase trace sampling for the affected workload.
- **D.** Add structured logs to the model invocation stage.

## Question 8 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A user reports a specific failure. Which action most directly addresses this specific condition?

- **A.** Increase trace sampling for the affected workload.
- **B.** Add structured logs to the model invocation stage.
- **C.** Collect aggregate metrics at the service boundary.
- **D.** Locate the correlated run.

## Question 9 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A tool returns an error. Which action most directly addresses this specific condition?

- **A.** Add structured logs to the model invocation stage.
- **B.** Collect aggregate metrics at the service boundary.
- **C.** Record outcome separately from duration.
- **D.** Increase trace sampling for the affected workload.

## Question 10 — Single choice

A distributed agent platform must diagnose production failures while limiting telemetry overhead and protecting credentials.

A metric shows rising cost. Which action most directly addresses this specific condition?

- **A.** Collect aggregate metrics at the service boundary.
- **B.** Measure token and tool usage.
- **C.** Increase trace sampling for the affected workload.
- **D.** Add structured logs to the model invocation stage.

## Correct Answers and Explanations

<details>
<summary>Reveal answer key after completing the assessment</summary>

| Question | Correct answer | Explanation |
| --- | --- | --- |
| 1 | **A** | Correlate model and tool spans with durations. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 2 | **B, C** | Correlate spans with run identity. Redact sensitive telemetry. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 3 | **A** | Propagate correlation identifiers. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 4 | **D** | Redact sensitive fields. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 5 | **C** | Measure provider-specific durations. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 6 | **B** | Record the failure stage. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 7 | **A** | Apply deliberate sampling. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 8 | **D** | Locate the correlated run. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 9 | **C** | Record outcome separately from duration. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |
| 10 | **B** | Measure token and tool usage. The selected action targets the stated condition; the other approaches may support the wider workflow but do not directly resolve it. |

</details>
