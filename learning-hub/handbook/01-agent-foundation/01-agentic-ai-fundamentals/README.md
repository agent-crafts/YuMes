# Day 1 — Agentic AI Fundamentals

[Progress outline](../../outline.md) · [Handbook index](../../README.md) · [Lab](Lab.md)

## Summary

What changes when an AI system can do more than answer a question? This chapter introduces agents through their decisions, actions and boundaries.

## Business Story

Imagine a developer investigating a 401 error. A chatbot can suggest causes, but an agent with authorized access could inspect evidence, choose the next diagnostic step and revise its hypothesis. The difference matters when the team needs a reliable investigation rather than another plausible answer.

## Purpose of the Day

Follow the journey from assistant to workflow to agent, then understand the runtime, memory, execution loop and autonomy patterns that make those behaviors possible.

![IMPORTANT: Evidence over confidence: An agent's explanation is not proof that a tool ran or an external state changed.](images/callouts/01-important.svg)

![DANGER: Bounded autonomy: Do not grant production write permissions merely because an agent can reason about a problem.](images/callouts/02-caution.svg)

## Contents

- [Scenario-based architecture review](#scenario-based-architecture-review)
  - [Choosing autonomy for incident triage](#choosing-autonomy-for-incident-triage)
  - [Separating memory from execution state](#separating-memory-from-execution-state)
- [Day 1 — Agentic AI fundamentals](#day-1--agentic-ai-fundamentals-1)
  - [Agentic AI](#agentic-ai)
    - [Definition](#definition)
    - [How it differs from a single model call](#how-it-differs-from-a-single-model-call)
    - [Practical example — Investigating an authentication failure](#practical-example--investigating-an-authentication-failure)
    - [Evidence and verification](#evidence-and-verification)
    - [Key takeaways](#key-takeaways)
  - [Assistant vs. workflow vs. agent](#assistant-vs-workflow-vs-agent)
    - [AI Assistant](#ai-assistant)
    - [AI Workflow](#ai-workflow)
    - [AI Agent](#ai-agent)
  - [Agent runtime](#agent-runtime)
    - [Responsibilities](#responsibilities)
  - [Context, memory and state](#context-memory-and-state)
    - [Context](#context)
    - [Memory](#memory)
    - [Execution state](#execution-state)
    - [Checkpoint](#checkpoint)
  - [Agentic execution loop](#agentic-execution-loop)
    - [Execution steps](#execution-steps)
  - [Patterns](#patterns)
    - [ReAct (Reasoning and Acting)](#react-reasoning-and-acting)
    - [Plan and Execute](#plan-and-execute)
    - [Evaluator-Optimizer](#evaluator-optimizer)
  - [Bounded autonomy, HITL and HOTL](#bounded-autonomy-hitl-and-hotl)
    - [Bounded autonomy](#bounded-autonomy)
    - [Human-in-the-loop (HITL)](#human-in-the-loop-hitl)
    - [Human-on-the-loop (HOTL)](#human-on-the-loop-hotl)

## Day 1 — Agentic AI fundamentals

### Agentic AI

#### Definition

Agentic AI is an approach to building AI systems that can pursue a goal by selecting actions, observing their results and adapting subsequent decisions within explicit constraints.

#### How it differs from a single model call

A language model can generate an explanation or suggest a solution. An agentic system can additionally interact with its environment through tools and use the resulting evidence to decide what to do next.

The distinction is not the number of model calls or tools. It is whether the system can adapt its execution path to observations.

#### Practical example — Investigating an authentication failure

Imagine that a developer reports that an API endpoint returns HTTP 401 for a valid user. The agent receives the goal of diagnosing the failure.

1. **Inspect:** Read the authentication configuration and relevant logs using authorized read-only tools.
2. **Form a hypothesis:** Identify a possible mismatch between the token issuer and the configured issuer.
3. **Investigate:** Inspect the token validation settings to determine whether the hypothesis is supported.
4. **Propose a fix:** Suggest a configuration change. Apply it only if the runtime permits writes and any required approval has been granted.
5. **Verify:** Run the relevant authentication tests if authorized, and inspect the actual results.
6. **Adapt:** If the tests fail, investigate the new evidence. If they pass, report the change and supporting test results.

The next investigation step is not necessarily known before the run starts. It depends on what the agent discovers.

#### Evidence and verification

A statement such as "The authentication issue is fixed" is a model-generated claim, not proof.

A passing test result, an inspected code diff or a verified configuration value provides evidence for a specific conclusion. Even passing tests do not prove that every possible authentication scenario is correct; the report should state what was actually checked.

#### Key takeaways

- The model selects or proposes actions; the runtime controls whether they can execute.
- Observations inform subsequent decisions.
- Permissions, budgets and stopping conditions bound autonomy.
- Report verified outcomes separately from assumptions and proposed changes.

Now that we have seen what an agent can do, the next question is whether every AI-powered task actually needs one.

### Assistant vs. workflow vs. agent

The same language model can power all three approaches. The important difference is who controls the next action.

#### AI Assistant

**Definition:** A system that supports a user's decisions by answering questions, explaining information or producing drafts.

**Example:** A developer asks why an API test failed. The assistant explains the exception and suggests a fix. The developer decides whether to inspect another file, apply the fix or run a test.

#### AI Workflow

**Definition:** A predefined sequence or graph of operations executed according to explicit rules.

**Example:** A CI workflow collects test logs, calls a model to summarize them and publishes a report. The designer determines the available steps and their connections before execution.

A workflow can contain conditional branches, parallel steps, tools and model calls without becoming autonomous.

#### AI Agent

**Definition:** A goal-directed system that dynamically selects actions based on observations within runtime constraints.

**Example:** An agent receives the goal of diagnosing the same failing test. It inspects logs, decides to inspect configuration, discovers a missing setting and requests another test. The next action depends on the previous observation.

The agent may be restricted to read-only operations. Decision-making autonomy does not grant write permissions.

| Dimension | Assistant | Workflow | Agent |
|---|---|---|---|
| Decision owner | User | Predefined rules | Model and runtime |
| Execution path | User-directed | Defined in advance | Adapted to observations |
| Typical result | Advice or draft | Repeatable output | Goal-directed outcome |

**Common misconception:** Tool calling alone does not establish agency. A fixed pipeline can invoke many tools without dynamically choosing its next action.

**Key takeaway:** Prefer a workflow when the process is known. Introduce agentic decisions when the investigation path genuinely depends on new evidence.

![Assistant vs. workflow vs. agent](images/assistant-workflow-agent.svg)

### Agent runtime

**Definition:** The execution environment managing model interactions, tools, state, policies and limits.

The model proposes; the runtime enforces. Separate decision-making from execution, and use scoped services rather than exposing credentials to the model.

#### Responsibilities

The runtime receives requests, prepares model context, manages model interactions and controls execution. In a tool-enabled system it validates arguments, checks permissions, dispatches tools and returns observations. It also enforces termination limits and cancellation.

**Example:** A model proposes reading a repository file. The runtime must check the caller's permissions and repository scope before invoking the tool.

**Key takeaway:** The model proposes; the runtime enforces. YuMes currently implements single-turn execution; tool dispatch and advanced policy enforcement are future capabilities.

### Context, memory and state

#### Context

**Definition:** Information available to the model during the current invocation, including instructions, messages and selected tool results.

Context is limited. Passing an entire repository may obscure relevant evidence and increase cost.

#### Memory

**Definition:** Information retained for retrieval across interactions or runs.

A project convention or earlier investigation summary may be useful memory. Retrieved information may be stale and must not override trusted policies.

#### Execution state

**Definition:** Operational information describing the progress of a run.

State includes run identifiers, completed steps, budgets, pending approvals and external operation identifiers.

#### Checkpoint

**Definition:** A persisted recovery point from which execution can safely resume.

After creating a pull request, persist its identifier. If execution crashes, reconcile the external state before attempting another creation.

**Key takeaway:** Context supports reasoning, memory supports retrieval, and state supports execution control.

### Agentic execution loop

**Definition:** An iterative observe, decide, act and evaluate cycle that adapts to feedback.

A failed test may require replanning rather than repeating the same action indefinitely. Set step, time and cost budgets and stop when progress stalls or approval is required.

![Agentic execution loop](images/execution-loop.svg)

#### Execution steps

1. Observe the request, current state and evidence.
2. Decide which action is useful next.
3. Execute the authorized action.
4. Evaluate the result against the goal.
5. Stop, request approval or adapt and repeat.

**Example:** If a test fails because a dependency is missing, investigate that dependency rather than running the same test indefinitely.

**Key takeaway:** Termination must be enforced even if the model requests additional actions.

### Patterns

#### ReAct (Reasoning and Acting)

**Definition:** Interleaves decisions, actions and observations.

Use it when the next step depends on the previous result, such as exploratory debugging. Record observable actions and evidence rather than private model reasoning.

#### Plan and Execute

**Definition:** Separates planning from execution.

A planner proposes steps, a validator checks dependencies and scope, and an executor performs authorized operations. Replan when new evidence invalidates assumptions.

#### Evaluator-Optimizer

**Definition:** Evaluates an output against criteria and iteratively revises it.

For example, generate a change, run tests and static analysis, then revise the change if checks fail. Prefer deterministic evidence and bound the number of iterations.

**Key takeaway:** Select patterns according to uncertainty, risk and available evidence.

### Bounded autonomy, HITL and HOTL

#### Bounded autonomy

**Definition:** Independent action within explicit operational limits.

An agent may read a repository and run tests but be prohibited from merging. The runtime enforces scope and budgets.

#### Human-in-the-loop (HITL)

**Definition:** Human participation at a defined decision or approval point.

For example, stop before merging a PR and wait for an authorized reviewer. Bind approval to the operation and revision.

#### Human-on-the-loop (HOTL)

**Definition:** Human supervision with the ability to intervene during execution.

For example, a developer monitors an investigation and cancels it when it exceeds a resource budget.

**Key takeaway:** Autonomy is not authorization. Monitoring is not the same as mandatory approval.

## Scenario-based architecture review

The following original teaching scenarios use realistic engineering constraints and worked decisions. They are not actual certification exam items.

### Choosing autonomy for incident triage

**Scenario:** A service returns HTTP 401 after a deployment. The team needs diagnosis, but production changes require approval. A fixed workflow can collect standard logs; an agent can select additional read-only evidence based on findings.

**Recommended decision:** Use bounded agentic investigation with deterministic evidence collection where possible. Require approval before changing credentials or deployment configuration.

**Reasoning and verification:** An unrestricted agent creates unnecessary operational risk; a fixed workflow alone may miss unexpected causes. Verify the diagnosis against actual logs and configuration, not the model's confidence.

### Separating memory from execution state

**Scenario:** A support agent loses its connection during a multi-step investigation. The team wants it to resume without repeating completed operations.

**Recommended decision:** Persist execution checkpoints and relevant evidence separately from conversational memory.

**Reasoning and verification:** Conversation history alone cannot establish whether an external operation completed. Checkpoint recovery and reconciliation are required for uncertain effects.
