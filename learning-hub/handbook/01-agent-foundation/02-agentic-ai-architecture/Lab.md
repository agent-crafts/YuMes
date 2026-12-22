# Day 02 — Practice: Run an architecture agent through YuMes

[Theory](README.md) · [Progress tracker](../../outline.md)

**Status:** Runtime implemented; live inference owner-confirmed

## Summary

Understand the runtime boundary and run an agent through a reusable application contract.

## Business story

Illustrative business scenario: A team needs architecture advice repeatedly, but does not want every application feature to depend directly on an AI provider. YuMes needs a reusable way to run an architect agent.

## Purpose of the day

Understand the runtime boundary and run an agent through a reusable application contract. The business value is a more reliable, evidence-driven engineering workflow.

## Business problem

Provide a reusable runtime boundary for architecture analysis.

## Implementation and investigation steps

1. Inspect runtime contracts and composition root.
2. Configure OpenAI locally.
3. Execute architect sample.
4. Compare output against requirements.

## Acceptance criteria

- Application consumes abstractions.
- Actual inference output is captured.
- No secrets committed.

## Verification and evidence



## Day 2 practical lab — Microsoft Agent Framework

#### Failure categories

**Transient failures:** Temporary network or service errors; retry within a bounded policy.

**Permanent failures:** Invalid credentials or denied permissions; correct or escalate rather than repeat.

**Ambiguous failures:** The caller cannot determine whether an external operation succeeded; reconcile before retrying.

**Example:** A timed-out write may already have created a resource. A timed-out read is generally safer to retry.

### Standalone framework example

The original lab demonstrates a read-only planner. Use compatible versions of Microsoft.Agents.AI, Microsoft.Extensions.AI.OpenAI and OpenAI. Review the official quickstart before selecting versions.

```csharp
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("Missing API key");
var model = Environment.GetEnvironmentVariable("OPENAI_MODEL")
    ?? throw new InvalidOperationException("Missing model ID");
IChatClient client = new OpenAIClient(key).GetChatClient(model).AsIChatClient();
AIAgent planner = client.AsAIAgent(
    instructions: "Produce plans only. Identify risks and tests. Do not invent repository contents.",
    name: "YuMesPlanner");
var result = await planner.RunAsync("Plan correlation ID support for a .NET application.");
Console.WriteLine(result);
```

Expected: a plan covering correlation ID definition, middleware, logging, outbound propagation and tests. Actual output varies. No file-writing tools are exposed.

### Current YuMes implementation (M1–M2)

See [runtime architecture](../../../../sdk/yumes-agentic.md) and [console sample](../../../../samples/YuMes.Agentic.Console/README.md). PR #7 introduced the contract-based runtime and OpenAI sample; PR #8 relocates samples to the repository root.

![YuMes runtime architecture](images/yumes-runtime.svg)

Application code uses only AgentDefinition, AgentRunRequest, AgentRunResponse and IAgentRunner. The sample composition root configures OpenAI and calls AddAgenticAI. The runtime currently creates a fresh agent per run and returns text; sessions, tools, persistence and orchestration are deferred.

Set OPENAI_API_KEY and OPENAI_MODEL locally. Never commit secrets. API billing is separate from ChatGPT subscriptions.

```bash
dotnet restore YuMes.slnx
dotnet build YuMes.slnx --no-restore
dotnet test YuMes.slnx --no-build
dotnet run --project samples/YuMes.Agentic.Console -- "Design a distributed notification system."
```

Live execution was confirmed by the project owner. Full unit-test results have not been independently verified.

