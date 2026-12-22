# Day 4 — Tool Calling And Environment

[Progress outline](../../outline.md) · [Handbook index](../../README.md) · [Lab](Lab.md)

## Summary

Tools enable agents to interact with external systems, access information, and perform actions beyond reasoning.

## Business Story

Imagine asking Atlas to analyze GitHub issue #11. Without an authorized connection, it must rely on information an engineer supplies. With a controlled read tool, it could gather evidence itself. Giving it that ability also creates a new responsibility: deciding what it may access.

## Purpose of the Day

Begin with the environment and tool anatomy, then follow a tool request through discovery, selection, validation and execution. Native C# functions and MCP illustrate different integration boundaries.

![NOTE: Version awareness: Verify the MCP protocol revision and SDK compatibility before adopting wire-level examples.](images/callouts/01-note.svg)

![TIP: Integration strategy: Start with an authorized read-only business capability and verify actual tool results before expanding scope.](images/callouts/02-tip.svg)

## Contents

- [Part 1 — Tool calling and environment](#part-1--tool-calling-and-environment)
  - [Agent and Environment Interaction](#agent-and-environment-interaction)
  - [Agent environment](#agent-environment)
  - [Tool anatomy](#tool-anatomy)
  - [Tool classification](#tool-classification)
  - [Tool calling versus tool execution](#tool-calling-versus-tool-execution)
  - [Tool calling lifecycle](#tool-calling-lifecycle)
  - [Tool discovery](#tool-discovery)
  - [Tool selection](#tool-selection)
- [Part 2 — Tool contracts and structured arguments](#part-2--tool-contracts-and-structured-arguments)
  - [Tool contract and JSON Schema](#tool-contract-and-json-schema)
  - [Structured arguments and validation](#structured-arguments-and-validation)
  - [Tool results and structured output](#tool-results-and-structured-output)
- [Part 3 — Tool execution and middleware](#part-3--tool-execution-and-middleware)
  - [Execution host and invocation pipeline](#execution-host-and-invocation-pipeline)
  - [Middleware and cross-cutting concerns](#middleware-and-cross-cutting-concerns)
  - [Short-circuiting and execution limits](#short-circuiting-and-execution-limits)
  - [Tool execution context](#tool-execution-context)
  - [Automatic versus manual invocation](#automatic-versus-manual-invocation)
- [Part 4 — Native functions](#part-4--native-functions)
  - [Native function anatomy](#native-function-anatomy)
- [Part 5 — Model Context Protocol (MCP)](#part-5--model-context-protocol-mcp)
  - [What is MCP](#what-is-mcp)
  - [Host client and server](#host-client-and-server)
  - [Data layer and transport layer](#data-layer-and-transport-layer)
  - [MCP primitives](#mcp-primitives)
  - [Lifecycle and capability negotiation](#lifecycle-and-capability-negotiation)
  - [MCP discovery and authorization](#mcp-discovery-and-authorization)
  - [End-to-end MCP execution](#end-to-end-mcp-execution)
  - [MCP transports](#mcp-transports)
  - [Native functions MCP and REST](#native-functions-mcp-and-rest)
- [Part 6 — External systems integration](#part-6--external-systems-integration)
- [Part 7 — Tool security and authorization](#part-7--tool-security-and-authorization)
- [Part 8 — Reliability and error recovery](#part-8--reliability-and-error-recovery)
- [Part 9 — Atlas repository intelligence](#part-9--atlas-repository-intelligence-practical-integration)
- [Part 10 — Integrated verification and mastery](#part-10--integrated-verification-and-mastery)
- [Part 11 — YuMes architecture](#part-11--yumes-architecture)
- [Scenario-based architecture review](#scenario-based-architecture-review)
- [Key takeaways](#key-takeaways)
- [Further reading and practice](#further-reading-and-practice)

## Part 1 — Tool calling and environment

### Agent and Environment Interaction

**Concept:** An agentic system connects a model's reasoning to the environment through a trusted runtime and executable tools. The model interprets the user's goal and proposes actions, while the runtime manages the interaction and controls which operations can actually be performed.

**Why:** Understanding these boundaries helps distinguish reasoning from execution and explains how an agent obtains real information without giving the model direct access to databases, APIs or external systems.

**How it works:**

<p align="center">
  <img src="images/agent-environment-interaction.svg" alt="Agent and environment interaction architecture" width="440" />
</p>

| Component | Responsibility |
|---|---|
| User | Defines the goal. |
| Model (LLM) | Reasons about the request and decides whether to request a tool or answer. |
| Agent Runtime | Orchestrates the interaction, enforces policies and manages execution. |
| Tools | Provide executable capabilities and return results. |
| Environment | Provides information and receives actions. |

Native tools can also call external systems, and MCP servers can expose internal systems. The diagram illustrates YuMes's current integration pattern rather than a universal restriction.

**YuMes example:** Atlas receives an engineer's request through YuMes Studio. MAF manages the interaction with the model, while YuMes controls access to native and public MCP tools. The native team-list tool retrieves internal application data; a permitted MCP tool communicates with a remote server. Results return through the runtime to the model.

> [!IMPORTANT]
> **Key principle:** The model reasons, the runtime controls, and tools connect the agentic system to its environment.

This diagram explains the structure of the system. The [Tool calling lifecycle](#tool-calling-lifecycle) sequence diagram explains how its components interact over time.

### Agent environment

**Concept:** An agent's environment is everything outside its reasoning process that it can observe or interact with. For a software engineering agent, this includes repositories, issue trackers, databases, build systems and people. The model does not automatically have access to these systems. The application must provide interfaces through which the agent can obtain information or request actions.

**Why:** Without access to its environment, an agent can only reason from the information already supplied to it. Connecting it to real systems allows it to base decisions on current evidence and receive feedback about the effects of its actions.

**How it works:**

1. The user provides a goal to the agent.
2. The model identifies information or actions needed to achieve that goal.
3. The runtime uses an authorized tool to interact with the relevant system.
4. The resulting observation is returned to the model, which can revise its answer or request another action.

<p align="center">
  <img src="images/agent-environment-cycle.svg" alt="Agent environment interaction cycle" width="340" />
</p>

The agent requests an action through authorized tools, receives observations from the environment and uses that feedback to decide what to do next. The environment systems shown are illustrative, not a list of all current YuMes integrations.

**YuMes example:** Atlas can retrieve configured engineering agents from YuMes's application data through a native tool. It can also use permitted public MCP capabilities. These are real integration boundaries; merely instructing Atlas to inspect GitHub does not give it authenticated repository access.

> [!IMPORTANT]
> **Key principle:** An environment is the world an agent interacts with; tools are the controlled interfaces into that world.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs)

### Tool anatomy

**Concept:** A tool is an executable capability that an application makes available to an agent. It has two sides: a description that tells the model what it can do and an implementation that actually performs the operation. The description includes a name, purpose and input requirements; the implementation may query a database, calculate a value or call an external service.

**Why:** The model needs enough information to choose and request the right operation without understanding the internal implementation. The application needs a clear contract so it can interpret the request and control execution.

**How it works:**

1. The application registers a capability with its name, description and input contract.
2. The runtime exposes the permitted definition to the model.
3. The model selects the tool and supplies arguments when needed.
4. The runtime invokes the implementation and returns the actual result.

| Element | YuMes example |
|---|---|
| Name | list_engineering_agents |
| Description | Lists configured agents |
| Input | No business arguments |
| Result | Agent IDs, names, roles, descriptions and configuration status |

**YuMes example:** YuMes exposes list_engineering_agents as a native tool. Its implementation retrieves configured agents and returns their IDs, names, roles, descriptions and configuration status. The description explicitly excludes workload availability, so the model should not infer who is free to take a task.

> [!IMPORTANT]
> **Key principle:** A tool definition describes a capability; its implementation performs it.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs)

### Tool classification

**Concept:** Tool classification groups capabilities according to what they do and the consequences of executing them. A read tool retrieves information, a write tool changes external state, and a computational tool performs a calculation or transformation. High-impact operations are those whose effects may be sensitive, costly or difficult to reverse; they can overlap with the other categories.

**Why:** Different operations require different safeguards. Reading a public document and deploying production code should not receive the same level of access or approval. Even read operations can expose confidential information or introduce untrusted content into model context.

**How it works:**

| Category | Purpose | Illustrative example |
|---|---|---|
| Read-only | Retrieve information | Read an issue |
| Write | Change business state | Update an issue |
| Computational | Calculate or transform | Validate a schema |
| High-impact | Perform a consequential operation | Merge a PR or deploy production |

Classify tools by their actual behavior, not just their names. Use the classification to decide access, approval and verification requirements.

**YuMes example:** YuMes's team-list tool is read-only. An imported MCP tool may read or modify external state, so an owner must review its behavior before enabling it. Catalog administration is not itself an agent-exposed capability.

> [!IMPORTANT]
> **Key principle:** Classify a tool by its effects and risk, not by its integration technology.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [ImportMcpServerCommand.cs](../../../../src/YuMes.Application/Tools/Mcp/Commands/ImportMcpServerCommand.cs) · [DiscoverMcpToolsQuery.cs](../../../../src/YuMes.Application/Tools/Mcp/Queries/DiscoverMcpToolsQuery.cs)

### Tool calling versus tool execution

**Concept:** Tool calling is the model producing a structured request to use a capability. Tool execution is the trusted application or external service carrying out that request. These are separate events: the model can request an operation without having the ability or permission to perform it itself.

**Why:** This distinction establishes a security and reliability boundary. A model saying that it created a pull request does not prove that a pull request exists. The application must obtain an actual execution outcome before treating the operation as successful.

**How it works:**

1. The model selects an exposed tool and supplies arguments.
2. The runtime resolves the requested capability and checks applicable policies.
3. If allowed, the runtime invokes the implementation.
4. The result or failure is returned for interpretation. A denied request must not reach the implementation.

<p align="center">
  <img src="images/tool-calling-execution-boundary.svg" alt="Model tool request crosses a trust boundary into runtime checks; denied requests are rejected and allowed requests execute." width="340" />
</p>

**YuMes example:** In YuMes, MAF handles the function invocation mechanism. YuMes supplies authorized native and MCP functions and applies execution limits and permission checks. A model request for list_engineering_agents is not itself a database query; the native implementation performs that query.

> [!IMPORTANT]
> **Key principle:** The model requests an operation; trusted software performs it and reports what actually happened.

**Source reference:** [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

### Tool calling lifecycle

**Concept:** The interaction loop between the user, agent runtime, model (LLM) and tools. The model decides what information or action it needs; the runtime controls execution; the tool performs the operation.

**Why:** The model may need external evidence before answering, and one tool result may lead to another tool call.

**How it works:**

1. The user sends a request to the agent runtime.
2. The runtime sends the request, context and authorized tool definitions to the model.
3. The model decides whether to answer directly or request a tool with structured arguments.
4. The runtime checks the requested call against its authorization and execution limits, then invokes the tool if allowed.
5. The tool returns its result to the runtime, which passes it back to the model.
6. The model evaluates the result and may request another tool. When ready, it generates the final answer, which the runtime delivers to the user.

```mermaid
sequenceDiagram
    participant U as User
    participant R as Agent Runtime
    participant M as Model (LLM)
    participant T as Tool

    U->>R: Send request
    R->>M: Request, context and authorized tools
    loop While the model requests tools
        M->>R: Tool call with arguments
        R->>R: Check authorization and execution limits
        R->>T: Execute permitted tool
        T-->>R: Tool result
        R->>M: Return tool result
    end
    M-->>R: Final answer
    R-->>U: Deliver response
```

The diagram shows the successful path. The model can answer without calling any tool. Denied calls must not reach the tool, and the runtime stops execution when its limits are exhausted.

**YuMes example:** An engineer asks Atlas to list configured engineering agents. The model selects `list_engineering_agents` from the authorized tools. YuMes checks permission and execution limits, and the native tool retrieves the configured agents. MAF manages the interaction loop, returning the tool result to the model so it can generate an evidence-based team summary. This is an illustrative trace, not a recorded execution.

> [!IMPORTANT]
> **Key principle:** The model decides, the runtime controls, the tool executes, and the model interprets the result.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs)


### Tool discovery

**Concept:** Tool discovery is the process by which an agentic application identifies available capabilities and obtains the metadata needed to describe them to a model. The model does not automatically know which tools exist, what operations they support or which inputs they require. Discovery makes that information available to the application before it decides which definitions to expose.

**Why:** An application may connect to many systems, each offering different capabilities. Hardcoding every external operation into agent instructions makes integrations difficult to maintain. Discovery allows capabilities to evolve independently of the model's reasoning logic.

**How it works:**

1. Identify capabilities from registered native providers or connected external systems.
2. Retrieve their names, descriptions and input schemas.
3. Register or organize selected capabilities in a catalog when the application uses one.
4. Apply authorization and relevance filters before exposing definitions to the model.

| Pattern | Meaning |
|---|---|
| Static registration | The application defines its available tools in advance. |
| Dynamic discovery | The application queries a provider for available capabilities. |
| Semantic retrieval | The application retrieves relevant definitions based on the meaning of a task. |

These patterns can be combined. Semantic retrieval is a relevance mechanism, not a permission check.

```mermaid
flowchart TD
 N[Native providers] --> D[Discover metadata]
 M[MCP server] --> D
 D --> C[Tool catalog]
 C --> P[Authorization and filtering]
 P --> L[Model receives allowed definitions]
```

**YuMes example:** YuMes discovers native capabilities from its application providers. When an owner connects a public MCP server, YuMes requests the available tool definitions and allows selected tools to be imported into its catalog. Imported tools start disabled and require explicit access configuration. Semantic ranking is not currently implemented.

> [!IMPORTANT]
> **Key principle:** Discovery answers what exists; authorization answers what is allowed; selection answers what should be used.

**Source reference:** [ImportMcpServerCommand.cs](../../../../src/YuMes.Application/Tools/Mcp/Commands/ImportMcpServerCommand.cs) · [DiscoverMcpToolsQuery.cs](../../../../src/YuMes.Application/Tools/Mcp/Queries/DiscoverMcpToolsQuery.cs) · [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs) · [AuthorizedToolProvider.cs](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs)

### Tool selection

**Concept:** Tool selection is the process of choosing a capability that fits the current task. Discovery may produce many candidates, but only some are relevant or permitted. The model can use tool names, descriptions, input schemas and conversation context to choose among the definitions supplied by the runtime.

**Why:** Exposing every tool increases ambiguity and context usage and may expose unnecessary capabilities. Clear descriptions and carefully scoped tool sets help the model distinguish similar operations while preserving application control.

**How it works:**

| Pattern | Who chooses? |
|---|---|
| Model-driven | The model selects from exposed definitions. |
| Deterministic | Application rules select a required operation. |
| Hybrid | Application policy narrows the candidates and the model chooses among them. |

In a hybrid flow, the application first filters by permissions, the model proposes a suitable call, and the runtime independently rechecks access before execution.

```mermaid
flowchart LR
 C[Catalog] --> P[Allowed tools]
 P --> M[Model chooses]
 M --> V[Runtime recheck]
```

**YuMes example:** YuMes resolves tools based on the selected agent, authenticated user, role permissions and tool status. MAF exposes the resulting definitions to the model. The model can select the team-list tool when asked about configured agents, but cannot grant itself access to another tool.

> [!IMPORTANT]
> **Key principle:** Relevance guides selection; authorization remains an independent runtime responsibility.

**Source reference:** [AuthorizedToolProvider.cs](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

## Part 2 — Tool contracts and structured arguments

### Tool contract and JSON Schema

**Concept:** A tool contract defines how a capability is used and what its caller can expect. It includes descriptive metadata, input requirements and the meaning of its results. JSON Schema is a declarative way to describe the structure of JSON inputs, including property names, types and required fields. It is one part of the wider contract, not the implementation.

**Why:** Models generate arguments from descriptions and context. A clear schema reduces ambiguity and helps the runtime interpret requests. Without a contract, a model may supply missing fields, incorrect types or values that the implementation cannot understand.

**How it works:**

For a hypothetical issue-reading tool, the contract might require a repository name and an integer issue number. The schema describes those fields; business rules determine whether the repository and issue are valid, and authorization determines whether access is permitted.

| Contract element | Question answered |
|---|---|
| Name and description | What does the tool do? |
| Input schema | What arguments are expected? |
| Result semantics | What does the returned data mean? |
| Execution policy | Under what conditions may it run? |

**YuMes example:** YuMes generates schemas for native functions and obtains MCP schemas from remote servers. The catalog stores a schema snapshot that can be inspected in the Tool Profile Schema tab. A remote definition may change after import, so the stored schema and live schema can differ.

> [!IMPORTANT]
> **Key principle:** A schema describes input structure; it does not establish business validity, permission or successful execution.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs)

### Structured arguments and validation

**Concept:** Structured arguments are the named input values a model supplies when requesting a tool. Argument binding translates these values into the inputs expected by the underlying implementation. Validation determines whether the request is acceptable before sensitive work is performed.

**Why:** A request can have the correct JSON structure while still being meaningless or unauthorized. For example, an integer issue number may refer to a nonexistent issue, and a valid repository name may refer to a repository the user cannot access.

**How it works:**

| Concern | Question | Example |
|---|---|---|
| Structural validation | Are the fields and types correct? | Issue number is an integer. |
| Semantic validation | Do the values make business sense? | The issue reference is valid. |
| Authorization | Is this operation allowed? | The user may access the repository. |

These checks are distinct; their exact ordering depends on the operation. Authorization must precede sensitive lookups.

<p align="center">
  <img src="./images/structured-arguments-validation.svg" alt="Illustrative user request becomes structured tool arguments, then undergoes structural, authorization and semantic checks before execution or rejection." width="340" />
</p>

*Illustrative example: the model transforms a user request into structured arguments; trusted software validates them before execution. `get_issue` is not an implemented YuMes native tool.*

**YuMes example:** YuMes's native team-list tool has no business arguments. Remote MCP tools provide their own input schemas. YuMes independently checks tool access before invocation. The diagram represents a general validation model rather than a claim that YuMes implements every possible business validation stage.

> [!IMPORTANT]
> **Key principle:** Correctly shaped arguments are not necessarily valid or authorized arguments.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs) · [AuthorizedToolProvider.cs](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs)

### Tool results and structured output

**Concept:** A tool result is the outcome returned by an executed capability, such as retrieved records, a calculation or a failure. Structured output is a model-generated response arranged in a predictable machine-readable format. A tool result supplies evidence; structured output organizes the model's answer for another consumer.

**Why:** An application must distinguish actual external outcomes from model-generated statements. A valid response format does not prove that an operation happened or that its claims are correct.

**How it works:**

1. A tool returns data or a failure to the runtime.
2. The runtime supplies the appropriate result to the model.
3. The model interprets the evidence and may produce a structured response.
4. The application can validate that response separately.

Invalid arguments may be corrected; denied access must not be bypassed. A timed-out write may already have succeeded, so reconcile external state before retrying.

**YuMes example:** YuMes's native team-list tool returns typed engineering team records. The model can summarize those records, but must not invent workload availability. YuMes does not impose a universal result envelope on every native and MCP tool.

> [!IMPORTANT]
> **Key principle:** Tool results report what happened; structured output describes how the model communicates its answer.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs)

## Part 3 — Tool execution and middleware

### Execution host and invocation pipeline

**Concept:** The execution host is the trusted software responsible for running a requested tool. An invocation pipeline is the sequence of processing stages around that operation, including checks before execution and handling of the outcome afterward. The model is a caller, not the execution host.

**Why:** Without a consistent execution boundary, each tool would need to independently manage permissions, limits and failures. A shared invocation mechanism helps enforce common policies while allowing each tool to retain its own business logic.

**How it works:**

1. Resolve the requested tool to an available implementation.
2. Establish trusted execution context and enforce applicable checks.
3. Invoke the tool only when the required conditions are satisfied.
4. Capture the result or failure and return it to the caller.

The exact stages depend on the operation; resource-specific rules remain at the appropriate business boundary.

<p align="center">
  <img src="./images/execution-host-invocation-pipeline.svg" alt="Execution host controls pre-execution checks, native or MCP invocation, rejection and outcome handling." width="340" />
</p>

**YuMes example:** YuMes uses MAF function middleware through ToolMiddlewareAdapter for configurable execution controls, and FunctionAccessGuard independently rechecks permission before invoking a protected function. MAF manages the surrounding model interaction.

> [!IMPORTANT]
> **Key principle:** The execution host owns the control boundary between a model request and a real operation.

**Source reference:** [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs) · [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs)

### Middleware and cross-cutting concerns

**Concept:** Cross-cutting concerns are responsibilities shared by many operations, such as authorization, logging, timing and error handling. Middleware is a pattern for intercepting an operation so these responsibilities can be applied before, after or instead of the underlying work.

**Why:** If every tool implements the same checks independently, behavior becomes inconsistent and maintenance becomes harder. Shared interception allows common policies to evolve without rewriting each business capability.

**How it works:**

- **Before execution:** Check permissions, validate execution conditions, and enforce applicable limits.
- **Forward execution:** Pass the request to the underlying tool when all required conditions are satisfied.
- **Short-circuit execution:** Stop the request before invoking the tool if any required condition fails.
- **After execution:** Inspect the result, classify failures, or record execution duration.
- **Return outcome:** Return the result or failure to the caller.

These are general middleware patterns; not every system implements every stage.

<p align="center">
  <img src="./images/middleware-wrapping-pattern.svg" alt="Middleware wraps tool business logic with before and after execution concerns." width="340" />
</p>

*General middleware pattern — successful forwarding path. Middleware may also short-circuit execution.*

**YuMes example:** YuMes exposes IToolMiddleware for consumer-defined interception and adapts it to MAF. The optional built-in ToolInvocationBudgetMiddleware counts invocation attempts per run. FunctionAccessGuard remains a separate authorization decorator. Advanced execution history and observability remain outside the current scope.

> [!IMPORTANT]
> **Key principle:** Middleware handles shared execution concerns; tools retain responsibility for their business operations.

**Source reference:** [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

### Short-circuiting and execution limits

**Concept:** Short-circuiting means ending an invocation before the underlying operation executes because a required condition is not satisfied. Execution limits constrain how long an agent run may continue or how many tool calls it may attempt. Together they prevent unauthorized or unbounded execution.

**Why:** A model may repeatedly request tools, or permissions may change after a tool was exposed. The runtime needs independent controls that do not depend on the model voluntarily stopping.

**How it works:**

1. Check the remaining execution budget and applicable permissions.
2. If a required condition fails, stop before invoking the underlying tool.
3. If allowed, continue execution within the remaining limits.
4. Propagate cancellation when a deadline expires.

Cancellation is cooperative: it does not prove that remote work has stopped or that an external write was undone.

**YuMes example:** YuMes Web configures a two-minute run deadline and opts into a ten-attempt tool invocation budget using UseExecutionBudget. The eleventh attempt requests cooperative run cancellation. The budget counts attempts, not tokens or seconds; other consumers can omit or replace it. Authorization denial also prevents forwarding to the underlying function.

> [!IMPORTANT]
> **Key principle:** Fail closed when required permission cannot be established, and enforce execution limits outside the model.

**Source reference:** [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

### Tool execution context

**Concept:** Tool execution context is the trusted information the host associates with an invocation. It identifies the user, agent and applicable policies, and may include cancellation, budgets and correlation identifiers. It is different from the business arguments generated by the model.

**Why:** A model can generate arbitrary input values. If the application accepted a model-supplied user identity or administrator flag as authoritative, the model could accidentally or deliberately bypass access controls.

**How it works:**

| Model-generated arguments | Host-controlled context |
|---|---|
| Repository name | Authenticated user identity |
| Issue number | Selected agent identity |
| Requested business values | Permissions and execution limits |

The runtime obtains identity from trusted application state and uses it to evaluate the requested operation. Credentials should not be supplied through model-generated arguments.

<p align="center">
  <img src="./images/tool-execution-context.svg" alt="Model-generated business arguments and trusted host-controlled execution context converge at the execution host." width="340" />
</p>

**YuMes example:** YuMes uses the authenticated user and selected persisted agent to resolve authorized tools. Its authorization callback rechecks access before invocation, including applicable role, assignment and tool/server status.

> [!IMPORTANT]
> **Key principle:** The model supplies business inputs; the host supplies trusted identity and authority.

**Source reference:** [AuthorizedToolProvider.cs](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

### Automatic versus manual invocation

**Concept:** Automatic function invocation means a framework manages the repeated exchange between model tool requests, tool execution and returned results. Manual invocation means the application explicitly processes model requests, invokes functions and submits results back to the model.

**Why:** Managing the interaction loop involves more than executing a method. The application must preserve the relationship between requests and results, handle repeated calls and decide when execution ends. Framework support reduces duplicated infrastructure.

**How it works:**

| Approach | Responsibility |
|---|---|
| Automatic | The framework manages the model-function interaction loop. |
| Manual | Application code manages the loop explicitly. |

Both approaches require application-specific authorization, safe execution boundaries and resource limits. Automatic invocation is not automatic permission.

<p align="center">
  <img src="./images/automatic-invocation-responsibilities.svg" alt="MAF manages automatic invocation while YuMes controls authorization, deadline and budget for native and MCP functions." width="340" />
</p>

*YuMes automatic invocation: logical responsibility boundaries, not separate deployment units.*

**YuMes example:** YuMes uses Microsoft Agent Framework to manage agent execution and Microsoft.Extensions.AI to represent invocable functions. YuMes supplies the permitted functions and its configurable middleware and authorization decorator rather than rebuilding the model invocation loop.

> [!IMPORTANT]
> **Key principle:** Reuse framework orchestration where appropriate, but keep application policies under application control.

**Source reference:** [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

## Part 4 — Native functions

### Native function anatomy

**Concept:** A native function is a method or delegate implemented in the host application and exposed as a tool an AI system can request. The framework adapts ordinary application code into an AI-facing function with descriptive metadata, an input contract and an invocation mechanism.

**Why:** Many useful agent capabilities already exist as business services. Exposing a controlled function lets an agent reuse those services without duplicating business logic or introducing an unnecessary remote server.

**How it works:**

1. Define or reuse an application method that performs the business operation.
2. Supply a meaningful tool name and description.
3. Adapt the method into an AI function with generated metadata using Microsoft.Extensions.AI.
4. Register the permitted function with MAF for agent execution.

Creating the function does not execute it. Direct invocation tests the function independently; model-driven invocation also tests selection and argument generation.

<p align="center">
  <img src="./images/native-function-anatomy.svg" alt="Native AI function separates model-facing metadata from runtime-facing invocation and application business logic." width="340" />
</p>

*Logical function anatomy: the framework mediates model interaction; the model cannot directly invoke the application handler.*

**YuMes example:** ListEngineeringAgentsTool exposes an existing application query as a native capability. YuMes adapts it for framework execution while keeping business logic in its owning application layer. The Lab contains the detailed C# and direct invocation examples.

> [!IMPORTANT]
> **Key principle:** Native tools connect the model to existing business logic through a controlled function contract.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs) · [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs)

## Part 5 — Model Context Protocol (MCP)

### What is MCP

**Concept:** The Model Context Protocol (MCP) is an open protocol defining how AI applications communicate with capability providers. It standardizes the discovery and use of tools, resources and prompts so that an application can integrate compatible servers through a common AI-facing interface.

**Why:** Without a common protocol, each external integration may require its own discovery mechanism and AI-facing adapter. MCP provides a shared boundary, while provider-specific operations and access controls remain necessary behind that boundary.

**How it works:**

1. An AI application acts as the host and establishes communication through an MCP client.
2. The client discovers supported capabilities from the server.
3. The host decides which capabilities to expose or use.
4. The client sends requests to the server, which executes or delegates the operation and returns the result.

MCP is not a language model, agent runtime or authorization engine.

```mermaid
flowchart LR
 A[AI application] --> C[MCP client]
 C --> S[MCP server]
 S --> E[External system]
```

**YuMes example:** YuMes integrates public MCP tools alongside native functions. It can discover and import compatible public capabilities without building a dedicated AI-facing adapter for each server. Authenticated GitHub and Jira integrations remain future possibilities.

> [!IMPORTANT]
> **Key principle:** MCP standardizes capability communication; it does not replace agent orchestration or application security.

**Source reference:** [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs) · [McpClientFactory.cs](../../../../sdk/YuMes.Agentic/Mcp/Clients/McpClientFactory.cs)

### Host client and server

**Concept:** MCP separates three roles. The host is the AI application that coordinates models and manages capability exposure. The client is the protocol component that communicates with a server. The server advertises capabilities and performs or delegates the requested operations.

**Why:** Separating these responsibilities prevents the model from becoming responsible for network connections, protocol details or access policy. It also lets the host manage several server relationships while keeping a consistent application boundary.

**How it works:**

| Component | Responsibility |
|---|---|
| Host | Manage the AI application, clients and exposure policy. |
| Client | Exchange protocol messages and invoke server capabilities. |
| Server | Advertise capabilities and execute or delegate operations. |

The model belongs to the host's reasoning workflow; it is not the MCP client.

```mermaid
flowchart LR
 subgraph H[YuMes host]
 M[Model] <--> R[Agent runtime]
 R <--> C[MCP client]
 end
 C <--> S[MCP server]
 S <--> E[External system]
```

**YuMes example:** YuMes is the host, its MCP SDK client handles communication, and a connected public MCP server provides remote capabilities. YuMes manages one client per endpoint per agent run and disposes clients when execution ends.

> [!IMPORTANT]
> **Key principle:** The host coordinates, the client communicates, and the server provides capabilities.

**Source reference:** [McpClientScope.cs](../../../../sdk/YuMes.Agentic/Mcp/Clients/McpClientScope.cs) · [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs)

### Data layer and transport layer

**Concept:** The MCP data layer defines the meaning and structure of protocol messages, including operations, arguments, results and errors. The transport layer defines how those messages move between client and server. JSON-RPC provides the request, response and notification message conventions used by MCP.

**Why:** Separating message meaning from delivery lets compatible operations work across different supported transports. A tool invocation can have the same logical purpose whether messages travel through a local process or HTTP.

**How it works:**

1. The client constructs a protocol request, such as a tool discovery or invocation request.
2. The transport delivers that message to the server.
3. The server processes the operation and returns a response or error.
4. The client correlates the response with the original request.

A notification does not expect a JSON-RPC response. A request identifier correlates messages; it does not guarantee safe retries or prevent duplicate business effects.

**YuMes example:** YuMes uses the MCP SDK for message handling and Streamable HTTP communication rather than implementing JSON-RPC or transport mechanics itself.

> [!IMPORTANT]
> **Key principle:** The data layer defines what is communicated; the transport defines how it is delivered.

**Source reference:** [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs) · [McpClientFactory.cs](../../../../sdk/YuMes.Agentic/Mcp/Clients/McpClientFactory.cs)

### MCP primitives

**Concept:** MCP primitives are the fundamental kinds of capabilities a server can expose. Tools represent executable operations, resources represent addressable information, and prompts represent reusable message templates. They serve different purposes within an AI application's workflow.

**Why:** Not every piece of external information needs to be represented as an executable operation. Separating these primitives helps an application choose whether it needs an action, context data or a reusable interaction pattern.

**How it works:**

| Primitive | Purpose | Illustrative example |
|---|---|---|
| Tools | Execute a capability with inputs | Read an issue |
| Resources | Retrieve addressable context | Architecture guidelines |
| Prompts | Prepare reusable messages | Architecture review template |

Tools are often model-driven, resources application-driven and prompts user-driven, but these are typical patterns rather than mandatory restrictions. A prompt template does not itself run a model.

**YuMes example:** YuMes currently discovers and executes MCP tools only. Resource retrieval and prompt integration are not implemented in the current catalog or runtime.

> [!IMPORTANT]
> **Key principle:** Tools perform operations, resources supply context, and prompts prepare interactions.

**Source reference:** [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs)

### Lifecycle and capability negotiation

**Concept:** The MCP lifecycle describes how a client and server establish compatible communication, use supported capabilities and release resources. Capability negotiation identifies the protocol version and features supported by the participants in initialization-based revisions.

**Why:** Clients and servers may support different features or protocol revisions. Establishing compatibility avoids assuming that every server supports every operation or that a capability is currently available.

**How it works:**

1. Establish communication with the server.
2. Negotiate protocol compatibility and supported features where required by the revision.
3. Discover available capabilities.
4. Invoke supported operations when authorized.
5. Release communication resources when no longer needed.

Consult the versioned specification for exact messages and lifecycle behavior; do not assume all revisions use identical initialization or session semantics.

```mermaid
flowchart LR
 C[Connect] --> N[Negotiate]
 N --> D[Discover]
 D --> I[Invoke]
 I --> X[Release]
```

**YuMes example:** YuMes delegates protocol lifecycle handling to the MCP SDK. Discovery uses a temporary client, while runtime clients are scoped to the agent run. A supported capability still requires availability and application permission.

> [!IMPORTANT]
> **Key principle:** Protocol compatibility, capability availability, permission and approval are separate concerns.

**Source reference:** [McpClientFactory.cs](../../../../sdk/YuMes.Agentic/Mcp/Clients/McpClientFactory.cs) · [McpClientScope.cs](../../../../sdk/YuMes.Agentic/Mcp/Clients/McpClientScope.cs)

### MCP discovery and authorization

**Concept:** MCP discovery retrieves the capabilities advertised by a server, including tool names, descriptions and input schemas. Authorization is the independent application decision about whether a particular user and agent may access a capability. A discovered definition is metadata, not a grant of authority.

**Why:** A server may advertise operations that are irrelevant, sensitive or destructive. Automatically exposing everything to a model would give it unnecessary capabilities and weaken the application's control boundary.

**How it works:**

1. Connect to a server and retrieve its available tool definitions.
2. Select and register the capabilities needed by the application.
3. Enable approved tools and configure agent and user access.
4. Expose only permitted definitions to the model.
5. Recheck authorization when a model requests execution.

Server-side access controls remain necessary; application filtering does not replace them.

```mermaid
flowchart TD
 A[Discover server tools] --> B[Import selected tools]
 B --> C[Enable and assign access]
 C --> D[Expose allowed tools]
 D --> E[Recheck before execution]
```

**YuMes example:** YuMes lets owners discover and import selected public MCP tools. Imports start disabled. Runtime exposure depends on agent assignment, user role, tool status and server status, with authorization checked again before invocation. Automatic schema synchronization is not implemented.

> [!IMPORTANT]
> **Key principle:** Discover broadly when appropriate, expose narrowly, and authorize every invocation.

**Source reference:** [ImportMcpServerCommand.cs](../../../../src/YuMes.Application/Tools/Mcp/Commands/ImportMcpServerCommand.cs) · [DiscoverMcpToolsQuery.cs](../../../../src/YuMes.Application/Tools/Mcp/Queries/DiscoverMcpToolsQuery.cs) · [AuthorizedToolProvider.cs](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

### End-to-end MCP execution

**Concept:** End-to-end MCP execution connects two different interactions: the model requesting an AI tool and the MCP client requesting a remote server operation. The host translates between these boundaries and returns the remote outcome to the model.

**Why:** The model should not directly manage remote connections or decide whether it has permission. The host needs to control the operation while preserving the actual result or failure as evidence for the model.

**How it works:**

1. The runtime exposes authorized tool definitions to the model.
2. The model requests a tool with arguments.
3. The host checks policy and execution limits.
4. The MCP client sends the invocation to the server.
5. The server executes or delegates the operation and returns a result or error.
6. The host returns the outcome to the model, which may request more tools or generate an answer.

```mermaid
sequenceDiagram
 participant M as Model
 participant H as YuMes runtime
 participant C as MCP client
 participant S as MCP server
 M->>H: Tool request with arguments
 H->>H: Check permission and limits
 H->>C: Invoke permitted tool
 C->>S: tools/call
 S-->>C: Result or error
 C-->>H: Tool outcome
 H-->>M: Return result
```

**YuMes example:** YuMes resolves permitted MCP definitions using live discovery and exposes them through MAF. Its runtime checks access before invoking the remote function. The sequence illustrates the successful integration path, not a recorded live execution.

> [!IMPORTANT]
> **Key principle:** The model's tool call and the MCP protocol call are different operations connected by the trusted host.

**Source reference:** [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs) · [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs)

### MCP transports

**Concept:** An MCP transport is the communication mechanism that carries protocol messages between a client and server. It determines how messages are sent and received, not the business meaning of a tool or the permissions needed to execute it.

**Why:** Local processes and remote services have different deployment, reliability and security requirements. Choosing the appropriate transport affects connection management, failure handling and the controls needed around communication.

**How it works:**

| Transport | How it communicates | Typical use |
|---|---|---|
| stdio | Standard input and output of a process | Local tool server |
| Streamable HTTP | HTTP requests with optional streaming | Local or remote HTTP service |
| Legacy HTTP+SSE | Older HTTP and event-stream mechanism | Compatibility with older implementations |

Local processes need process isolation and lifecycle management. HTTP services need network and application security. Consult the supported protocol revision and SDK.

**YuMes example:** YuMes supports anonymous Streamable HTTP over public HTTPS with outbound network restrictions. STDIO, private networks and authenticated MCP remain outside the current scope.

> [!IMPORTANT]
> **Key principle:** Choose a transport according to deployment and security requirements, not according to the tool's business purpose.

**Source reference:** [McpClientFactory.cs](../../../../sdk/YuMes.Agentic/Mcp/Clients/McpClientFactory.cs)

### Native functions MCP and REST

**Concept:** Native functions, MCP and REST represent different integration boundaries. A native function exposes host application code as an AI capability. MCP defines a standard AI-facing protocol for discovering and using external capabilities. REST is a general-purpose HTTP API approach that can be used by applications with or without agents.

**Why:** Choosing the wrong boundary introduces unnecessary complexity. A local calculation does not need a remote server, while a reusable external integration may benefit from standardized discovery. A direct API can be appropriate when precise provider-specific behavior is required.

**How it works:**

| Approach | Best fit | Example |
|---|---|---|
| Native function | Existing internal business logic | List configured agents |
| MCP | Discoverable external capabilities | Connect a compatible tool server |
| REST | Direct provider-specific operations | Retrieve an issue through an API |

These approaches can coexist. A native function or MCP server can call a REST API internally.

**YuMes example:** YuMes uses native functions for internal engineering information and MCP for public remote capabilities. Authenticated GitHub access remains a future integration decision rather than a completed feature.

> [!IMPORTANT]
> **Key principle:** Choose the simplest boundary that meets the business need; MCP is not mandatory for every tool.

**Source reference:** [ListEngineeringAgentsTool.cs](../../../../src/YuMes.Application/Tools/Native/AgentManagement/ListEngineeringAgentsTool.cs) · [McpToolDiscovery.cs](../../../../sdk/YuMes.Agentic/Mcp/Tools/McpToolDiscovery.cs)

## Part 6 — External systems integration

**Concept:** Connect agents to external systems through trusted application integrations rather than relying on model knowledge alone.

**Why:** External systems provide current, authoritative context and controlled operations. Integration choices should reflect ownership, security, operational cost and reuse.

**How it works:**

1. **Native functions:** Choose a native function backed by an API client when a narrow provider-specific contract or domain operation needs direct control.
2. **MCP integration:** Choose MCP when standardized discovery and reusable external tool contracts provide value.
3. **Hybrid integration:** Support both approaches within the same runtime without exposing transport details to the model.

| Scenario | Appropriate approach |
|---|---|
| List configured engineering agents | Native function |
| Calculate project cost deterministically | Native function |
| Read GitHub issues | MCP or native REST, depending on requirements |
| Enterprise runtime with internal and external capabilities | Hybrid integration |

Native REST offers direct control over contracts and provider-specific behavior; remote MCP reduces repeated adapter work but adds a protocol and trust boundary. Local MCP additionally requires process or hosting lifecycle management. Neither MCP discovery nor a tool schema grants permission. Keep credentials, resource authorization and execution policies in trusted software.

**Key principle:** The model requests, the runtime controls, and the integration executes. See Part 11 for the concrete YuMes architecture.

## Part 7 — Tool security and authorization

Discovery is not authentication, authorization or approval. A server may advertise a capability that an agent must never invoke. Authenticate the external connection, authorize the user and agent at exposure and invocation, validate the target resource and operation, and require human approval for high-impact actions. Approval must bind to the exact operation, resource, revision, identity and expiry where applicable.

| Agent | Proposed GitHub access |
|---|---|
| Atlas | Read authorized issues and repository context |
| Forge | Read and explicitly authorized implementation writes |
| Sentinel | Read and review; no automatic merge |

Use least-privilege credentials, deny by default, and keep secrets outside model context. Treat tool results as untrusted data, not instructions. RBAC controls role-level access; resource and contextual policies refine it. Fail closed when authorization cannot be established; fail open may be appropriate for optional telemetry, not access control.

YuMes currently rechecks authorization through FunctionAccessGuard, but its callback receives only a cancellation token, not tool arguments. Repository-level policy therefore needs an additional trusted enforcement boundary. The anonymous MCP factory is not authenticated connectivity.

## Part 8 — Reliability and error recovery

| Failure | Recovery |
|---|---|
| Transient read failure (503) | Bounded retry with backoff and jitter |
| Forbidden (403) | Inspect reason; deny on permission failure, handle rate limits separately |
| Throttling (429) | Respect Retry-After within the remaining deadline |
| Invalid arguments or credentials | Correct or stop; no blind retry |
| Timeout after a write | Outcome unknown; reconcile before considering another write |
| Invalid or misleading result | Validate and report failure |

A timeout bounds waiting; cancellation is cooperative and does not prove that a remote operation stopped. Use a shared run budget and bounded per-attempt timeouts. Exponential backoff increases delay between attempts; jitter reduces synchronized retries. Circuit breakers isolate failing dependencies: closed permits calls, open rejects locally, half-open permits limited probes. Choose the scope by failure domain.

Idempotency prevents repeated intended effects; reconciliation determines actual state after ambiguity. For a timed-out create-PR operation, search the authorized repository and head/base branches, return an existing matching PR, and stop with an unknown outcome if verification fails. Absence alone may not prove the first request cannot still complete.

Keep retries deterministic and avoid nested retry amplification (three attempts at each of three layers can produce 27 external requests). Return structured errors with category, retryability, attempts and outcome certainty. The agent may replan or escalate within the remaining budget; it must not bypass policy.

YuMes already propagates a run deadline. ToolMiddlewareAdapter permits next only once, so a conventional retry middleware cannot simply call next repeatedly. Evaluate operation-aware retries at the integration boundary; do not blindly retry MCP POST requests. Retry and circuit-breaker behavior remain unverified.

## Part 9 — Atlas repository intelligence (practical integration)

Target: Atlas reads issue #11 and relevant files from agent-crafts/YuMes, then produces an evidence-grounded architecture proposal. Compare native REST with remote MCP; remote MCP is the proposed direction, subject to actual authentication and tool contract verification.

Reuse MAF for the agent loop, MEAI for function abstractions, MCP SDK for protocol communication and YuMes for application policy. Extend the existing anonymous connectivity with isolated credentials, enforce repository and operation authorization, then add bounded recovery and verify through Playground. Never expose credentials to the model or weaken existing outbound network protections. Credential-aware client reuse must not mix identities.

All remaining Day 4/M3 work belongs to one feature branch and draft PR, with incremental reviewable commits. See [Lab](Lab.md) for exercises. No authenticated execution is claimed.

## Part 10 — Integrated verification and mastery

Verify authorized reads, denied writes and unauthorized repositories, missing issues, unavailable dependencies, cancellation, bounded retries and untrusted tool content. Capture commit, environment, prompt, actual tool trace, result and pass/fail. Complete the daily assessment and an independent architectural exercise; conceptual quiz success is not practical mastery. Build, tests, live execution and owner review are required before merge.

## Part 11 — YuMes architecture

**Concept:** YuMes separates the responsibilities of business capabilities, application policies and AI framework integration. The application decides which operations are available and permitted. The Agentic runtime manages interaction with the model and adapts native and MCP capabilities into functions that MAF can invoke.

**Why:** Business rules should not depend on the details of a particular model provider or protocol SDK. Separating these boundaries allows YuMes to add capabilities and evolve integrations without duplicating authorization logic or coupling every business service to the AI framework.

**How it works:**

1. YuMes Studio receives the user's request and selected agent.
2. The application resolves capabilities permitted for that user and agent.
3. The Agentic runtime adapts native and MCP definitions and exposes them to the model through MAF.
4. When the model requests a tool, YuMes applies execution controls and invokes the appropriate implementation.
5. The result returns through the runtime to the model, which continues reasoning or generates its final answer.

```mermaid
flowchart TD
 U[YuMes Studio] --> A[Application and permissions]
 A --> R[Agentic runtime / MAF]
 R --> N[Native functions]
 R --> M[MCP client]
 N --> D[Internal systems]
 M --> E[External servers]
```

The diagram represents logical responsibilities rather than a complete project dependency graph. Microsoft Agent Framework manages the agent interaction loop; Microsoft.Extensions.AI provides function abstractions; the MCP SDK handles remote protocol communication. YuMes owns business capabilities and application authorization.

**YuMes example:** Atlas can use the native team-list tool and permitted public MCP tools through the same agent runtime. Reading GitHub issue #11 through authenticated access remains a future business capability. The Lab provides implementation examples and verification exercises.

> [!IMPORTANT]
> **Key principle:** Keep business logic, application policy, model orchestration and protocol communication separate.

**Source references:** [AuthorizedToolProvider.cs](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs) · [AgentRunner.cs](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs) · [ToolFactory.cs](../../../../sdk/YuMes.Agentic/Tools/ToolFactory.cs)

**Current and target boundaries:** The existing runtime supports native and anonymous public MCP tools. Authenticated connectivity, resource-level authorization and operation-aware recovery are proposed M3 extensions, not verified capabilities. See Parts 7–10 and the Lab for constraints and verification criteria.

## Scenario-based architecture review

| Scenario | Decision |
|---|---|
| A server advertises read and delete tools, but Atlas is read-only | Expose permitted reads and recheck each invocation |
| YuMes needs a local calculation and reusable external access | Prefer native for local logic; evaluate MCP or REST for external access |
| Authorization is unavailable | Fail closed; do not execute the operation |

## Key takeaways

- The model requests; trusted software executes.
- Discovery, selection and authorization are different responsibilities.
- Schemas describe inputs, not permissions or successful outcomes.
- MAF manages agent execution; MCP standardizes external capability communication.
- Use the simplest appropriate integration and verify actual outcomes.

## Further reading and practice

- [Practical Lab and technical examples](Lab.md)
- [MCP architecture](https://modelcontextprotocol.io/docs/learn/architecture)
- [MCP specification](https://modelcontextprotocol.io/specification/)
- [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk)
