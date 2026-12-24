# Agent Identity

[Progress outline](../../outline.md) · [Handbook index](../../README.md) · [Lab](Lab.md)

## Summary

A managed agent needs a recognizable identity that can survive changes to its behavior and runtime instances.

## Business Story

Atlas helps an engineer review solution designs. Over time, its model changes and its instructions improve. The engineer still needs to find Atlas and associate previous work with the right agent. Stable identity makes this possible without assuming its behavior remains unchanged.

## Purpose of this topic

Understand identity before designing configuration, versioning and execution contracts. All five theory parts are authored for review; learner mastery, lab and assessment remain pending.

## Contents

- [Part 1 — Agent identity fundamentals](#part-1--agent-identity-fundamentals)
  - [Agent as an independent entity](#agent-as-an-independent-entity)
  - [Agent identity](#agent-identity)
  - [Identity versus definition](#identity-versus-definition)
  - [Logical identity versus runtime instance](#logical-identity-versus-runtime-instance)
- [Part 2 — Identity and configuration boundaries](#part-2--identity-and-configuration-boundaries)
  - [Identity versus version](#identity-versus-version)
  - [Metadata versus behavioral configuration](#metadata-versus-behavioral-configuration)
  - [Identity persistence and stability](#identity-persistence-and-stability)
- [Part 3 — Ownership, scope and trust](#part-3--ownership-scope-and-trust)
  - [Agent ownership](#agent-ownership)
  - [Agent scope](#agent-scope)
  - [Identity versus trust](#identity-versus-trust)
- [Part 4 — Identity modeling and anti-patterns](#part-4--identity-modeling-and-anti-patterns)
  - [Choosing an agent identifier](#choosing-an-agent-identifier)
  - [Modeling identity relationships](#modeling-identity-relationships)
  - [Identity anti-patterns](#identity-anti-patterns)
- [Part 5 — YuMes architecture](#part-5--yumes-architecture-verification-and-mastery)
  - [From catalog identity to execution](#from-catalog-identity-to-execution)
  - [Execution traceability](#execution-traceability)
- [Key takeaways](#key-takeaways)

## Part 1 — Agent identity fundamentals

### Agent as an independent entity

Can two AI agents use the same AI model and still be different agents?

An AI model receives input and generates a response, a process called **inference**. The model provides capabilities such as language understanding and reasoning, but it does not define a particular agent.

Imagine two agents, Atlas and Sentinel, using the same model. Atlas reviews software architectures, while Sentinel identifies security risks.

![One shared model supports Atlas and a security reviewer as separate agents.](images/shared-model.svg)

Each agent has its own purpose and instructions. Updating Atlas's instructions does not require changing Sentinel.

This is called **logical independence**: the ability to identify and manage an agent separately from other agents and its underlying model.

An agent uses model-driven decisions to pursue a goal within defined capabilities and constraints. The runtime coordinates its work, invokes the model and controls access to tools, such as a repository-reading function. Tools and persistent memory are optional capabilities.

| Component | Responsibility |
| --- | --- |
| Model | Provides inference. |
| Agent | Applies intelligence toward a purpose. |
| Runtime | Coordinates execution and enforces host constraints. |

Logical independence differs from operational autonomy, which describes how much freedom an agent has to choose actions. An independently managed agent can still require human approval for sensitive actions.

In YuMes, Atlas and Sentinel could be managed as separate agents in Agent Studio without requiring separate models or processes. These are illustrative agents; temporary agents may also exist without permanent catalog records.

### Agent identity

Suppose Atlas uses Model A on Monday. On Tuesday, the engineer switches it to Model B and renames it Atlas Architect. The engineer still needs to find the same agent and associate earlier reviews with it.

Using the model name or display name as the agent's identifier would make those references unstable. Instead, give Atlas a stable identifier, such as A-001.

| Property | Before | After |
| --- | --- | --- |
| Identifier | A-001 | A-001 |
| Display name | Atlas | Atlas Architect |
| Model | Model A | Model B |

**Agent identity** is the stable logical identity that distinguishes a managed agent from other agents as its properties and behavior change.

In domain modeling, an entity is something whose identity matters even when its attributes change. Two independently created agents can have identical instructions and model settings while retaining different identities.

A stable identifier allows project assignments and historical records to reference the same agent. Editing an agent normally preserves its identity; cloning it for independent management creates a new identity. A GUID is one possible identifier format, not a universal requirement.

![IMPORTANT: Identity stability: An identifier identifies the managed agent; it does not grant execution permission.](images/callouts/01-important.svg)

The YuMes [Agent entity](../../../../src/YuMes.Domain/Entities/Agent.cs) inherits its identifier and exposes mutable descriptive properties through domain operations. This illustrates the distinction in the current source code.

### Identity versus definition

Knowing that Atlas is A-001 tells us which agent we are referring to, but not how it is intended to work.

Imagine that Atlas overlooks deployment constraints during an architecture review. The engineer improves its instructions and changes its model. Atlas remains the same managed agent, but its intended behavior changes.

We call the description of that intended behavior its **definition**. Instructions and model configuration are examples of definition properties. Frameworks may use different terminology for these boundaries.

![One persistent agent identity is associated with two evolving definitions.](images/identity-definition.svg)

| Identity | Definition |
| --- | --- |
| Which agent is this? | How is it intended to work? |
| A-001 | Instructions and model configuration |
| Remains stable during ordinary edits | Evolves as requirements change |

If an engineer wants to understand yesterday's review, the agent identifier alone is insufficient. Recording the definition revision used during execution helps explain past behavior. A revision is a recorded state of the definition. Other inputs, tools and model behavior also affect results, so recording a revision does not guarantee identical output.

YuMes already separates [AgentVersion](../../../../src/YuMes.Domain/Entities/AgentVersion.cs) from Agent. AgentVersion stores instructions, model and temperature, a sampling setting where supported by the model. Whether all relevant dependencies are versioned remains a separate investigation.

### Logical identity versus runtime instance

What happens when two engineers ask Atlas to review different solutions at the same time?

The saved Atlas record is not necessarily a continuously running process. When a request arrives, the application retrieves the agent and its configuration and prepares the software objects needed to perform the work.

A **runtime instance** is an execution-time realization of the agent's definition. A **run** is an individual execution attempt.

![One logical agent can be realized by separate runtime instances.](images/runtime-instances.svg)

| Reference | Engineer A | Engineer B |
| --- | --- | --- |
| Logical agent | A-001 | A-001 |
| Illustrative runtime instance | Instance A | Instance B |
| Execution attempt | Run-101 | Run-102 |
| Request | Review order service | Review billing service |

Both engineers reference the same logical agent, but their requests, conversation data and permissions may differ. The host must establish a trusted execution context for each request, including the caller and applicable authorization boundaries.

Runtime lifetime depends on the host and framework. An instance may serve one or multiple runs, provided its design preserves the required isolation. Sharing an agent identity does not mean sharing mutable conversation state or credentials.

The distinction can be expressed in C# with two simple references:

```csharp
public sealed record AgentReference(Guid AgentId);
public sealed record RunReference(Guid RunId, Guid AgentId);
```

These illustrative records distinguish the managed agent from an execution attempt; they are not a complete runtime contract.

In YuMes, two authorized Playground requests targeting Atlas should retain the same logical agent reference while respecting their respective execution boundaries. This is a design expectation to investigate in the lab, not verified concurrent execution evidence.

## Part 2 — Identity and configuration boundaries

### Identity versus version

Atlas completed a design review yesterday. Today, the engineer improves its instructions so that future reviews also consider deployment constraints.

Tomorrow, another engineer asks why yesterday's review missed a deployment risk. Looking at Atlas's current instructions would give a misleading explanation: those were not the instructions used yesterday.

We need to distinguish Atlas from the specific definition used for a review. That definition revision is called **an agent version**.

![Atlas retains A-001 while version 1 is archived and version 2 becomes active; the earlier review references version 1 and a new review references version 2.](images/version-history.svg)

| | Yesterday's review | Today's review |
| --- | --- | --- |
| Agent ID | A-001 | A-001 |
| Version | 1 | 2 |
| Instructions | Review the architecture | Review architecture and deployment constraints |

The agent identifier answers *which agent?* The version answers *which revision of its definition?*

A draft lets us prepare changes without replacing the version currently selected for new executions. Activating a version makes it the current choice. Keeping previous versions allows us to investigate earlier work.

In YuMes, [Agent](../../../../src/YuMes.Domain/Entities/Agent.cs) adds numbered drafts. [AgentVersion](../../../../src/YuMes.Domain/Entities/AgentVersion.cs) permits editing only while a version is a draft. In the domain model, activating a configured version archives the active one, and an archived version can be reactivated. The agent identifier does not change.

Recording the version used by each run is a useful design requirement, not evidence that YuMes currently records every execution dependency. Even with the version known, changes in model behavior, tools, input or retrieved data may produce different results.

### Metadata versus behavioral configuration

The engineer now wants to rename Atlas to Atlas Architect and improve its description. Should these changes require a new agent version?

A name helps engineers find the agent. Instructions, on the other hand, tell the agent how to approach its work. These properties have different responsibilities.

Information describing a resource for identification, discovery or management is called **metadata**. Settings intended to shape how the agent works are called **behavioral configuration**.

| Property | Example | Responsibility |
| --- | --- | --- |
| Name | Atlas Architect | Recognize the agent |
| Description | Reviews solution designs | Understand its purpose in the catalog |
| Instructions | Identify deployment risks | Guide its behavior |
| Model | Model B | Select an inference dependency |
| Temperature | 0.2 | Configure sampling where supported |

In the current YuMes domain, name, description and discipline belong to the Agent entity. Instructions, model and temperature belong to AgentVersion. Renaming Atlas uses a different domain operation from editing a draft version.

This separation is a design choice, not a universal rule. If a runtime includes the agent's name or description in its model input, that metadata can also influence behavior. And if a field participates in access control, changing it must respect the applicable authorization policy.

Version what needs to be tracked for behavioral changes; manage descriptive properties separately when they do not affect execution.

### Identity persistence and stability

Imagine the engineer stores a project assignment using the name Atlas. After the rename to Atlas Architect, the assignment may no longer resolve. If a different agent later takes the old name, the assignment could even point to the wrong agent.

Instead, store the stable agent identifier. Look up the current name when displaying the assignment.

![A project assignment references A-001 across a rename; a separately created Atlas has its own identifier, A-002.](images/persistent-identity.svg)

**Identity persistence** means retaining the agent's logical reference beyond the lifetime of a runtime instance or process. **Identity stability** means ordinary changes do not replace that reference.

In YuMes, [Base](../../../../src/YuMes.Domain/Entities/Base.cs) supplies a GUID identifier, and the Agent domain operations change its properties without assigning a new ID. A persistent catalog can therefore retain the reference across application restarts.

| Change | Identity decision |
| --- | --- |
| Rename Atlas | Keep A-001 |
| Activate a new definition version | Keep A-001 |
| Restart the application | Resolve the persisted A-001 |
| Create a separately managed copy | Assign a different ID |

A reference should not silently be reassigned to another agent when the original is retired. YuMes currently exposes a soft-delete operation that makes the catalog agent inactive. Historical references and retention requirements still need explicit design and verification.

Consider a project with an existing Atlas assignment. The engineer needs new reviews to use improved instructions, but yesterday's review must remain attributable to its original version. Keep the project reference tied to A-001 and, as a design recommendation, record the selected version with each run. Verify that renaming Atlas leaves the assignment intact and publishing a revision does not rewrite historical references.

Knowing which agent and revision to use is still not enough to authorize execution. The host must check who is allowed to use the agent and what it may access under current policies. That is the next boundary to explore.

## Part 3 — Ownership, scope and trust

### Agent ownership

Atlas is working well, and another engineering team wants to use it. The team should be able to request reviews without necessarily being able to change Atlas's instructions.

Someone must remain responsible for deciding what Atlas is intended to do, who can manage it and when a change should be approved. That responsibility is called **agent ownership**.

Ownership is different from identity. A-001 identifies Atlas; an ownership policy determines who is accountable for managing it. A user who creates, uses or maintains an agent is not necessarily its owner.

| Responsibility | Example |
| --- | --- |
| Owner | Accountable for the agent and its approved use. |
| Authorized maintainer | Can make permitted configuration changes. |
| Authorized user | Can request reviews within granted access. |

These responsibilities may belong to the same person or different people. They do not require three separate application roles.

In YuMes, the [AgentsController](../../../../src/YuMes.Web/Controllers/AgentsController.cs) applies the application's Owner policy to catalog management operations. That is evidence of a management boundary, not a per-agent ownership model. The [Agent entity](../../../../src/YuMes.Domain/Entities/Agent.cs) has a discipline reference, and [Base](../../../../src/YuMes.Domain/Entities/Base.cs) has creation and update attribution fields. Neither a discipline nor a recorded creator establishes ownership by itself.

The exact ownership and delegation model for YuMes agents remains a design decision. For now, distinguish responsibility for managing Atlas from permission to use it.

### Agent scope

The two engineering teams work on different customer projects. Atlas may be useful to both, but a review for one project should not expose the other project's information.

The boundaries within which an agent is available or permitted to operate are called **agent scope**.

![The same Atlas identity A-001 is enabled for Project A and disabled for Project B. Availability is evaluated within each project; identity stays unchanged.](images/project-scope.svg)

In this example, Atlas is enabled for Project A and disabled for Project B. There is no need to create a second Atlas merely to express different availability.

YuMes represents this relationship through [ProjectAgent](../../../../src/YuMes.Domain/Entities/ProjectAgent.cs), which stores a ProjectId, an AgentId and an availability status. The assignment is disabled by default. The [Playground handler](../../../../src/YuMes.Application/Agents/Commands/RunAgentPlaygroundCommand.cs) checks the project, caller and agent availability before preparing a run.

Project availability is only one boundary. Enabling Atlas for a project does not grant every user access to the project, or authorize every tool and resource within it. The application must also establish the caller's access to the specific operation.

### Identity versus trust

An engineer asks Atlas to review a design using the project's repository. Atlas requests a repository-reading tool, but the requested repository belongs to another customer.

Atlas has a valid identity and the tool may be technically capable of reading that repository. Should the host allow the request? Not unless the operation and target resource are authorized.

A **trust boundary** is a point where information or requests cross between components or contexts with different security assumptions. The host must verify a request rather than treating the model's instructions or claimed identity as proof of permission.

![A caller requests a review using Atlas A-001. The host checks caller and project access before starting a run, then checks action and resource authorization before a tool reads data. A denied request does not reach the resource.](images/agent-trust-boundary.svg)

| Question | What answers it? |
| --- | --- |
| Which agent is this? | Agent identity |
| Who is making the request? | Authenticated caller identity |
| Is Atlas available in this project? | Project assignment |
| May this caller perform this action on this resource? | Current authorization policy |

A catalog identifier is not an authentication credential. If a deployed agent also needs its own workload identity, that is a separate security identity used to authenticate software to other systems. It should not be confused with the catalog ID.

Instructions can tell Atlas not to read another customer's repository. They cannot enforce that restriction. The host and external service must enforce the applicable access rules. Permissions can change after a version is published, so an older version must not restore access that has since been revoked.

In YuMes, the [AuthorizedToolProvider](../../../../src/YuMes.Application/Tools/AuthorizedToolProvider.cs) resolves tools for an agent and user and supplies invocation-time authorization callbacks. The SDK's [FunctionAccessGuard](../../../../sdk/YuMes.Agentic/Tools/FunctionAccessGuard.cs) checks authorization and, where configured, argument authorization before invoking a function. These are existing enforcement mechanisms; they are not proof that every external resource and cross-project access path has been verified.

![IMPORTANT: Identity is not authorization: Knowing an AgentId does not grant permission to manage the agent, run it or use its tools.](images/callouts/02-important.svg)

Suppose Project A must continue using Atlas while Project B loses access. Keep A-001 unchanged and disable its Project B assignment rather than deleting Atlas or changing its instructions. To verify the boundary, test that an authorized Project A request still succeeds, a Project B request is rejected before execution, and a tool request outside the caller's authorized resources is denied before invocation. These are proposed verification cases, not completed lab results.

We can now distinguish what identifies an agent, who manages it, where it is available and what it may do. Next, we will use these distinctions to evaluate agent identity models and common design mistakes.

## Part 4 — Identity modeling and anti-patterns

### Choosing an agent identifier

Imagine building the first version of an agent catalog. Atlas needs to be selected from a list, assigned to projects and referenced by previous reviews.

The simplest option is to identify it by its name. Atlas is unique in the catalog today, so why introduce another identifier?

Uniqueness and stability are different properties. A name can be unique at a particular moment, yet change tomorrow or be reused after retirement.

A key taken from meaningful business data is called **a natural key**. A separately generated identifier with no business meaning is called **a surrogate key**.

| Identifier | Trade-off |
| --- | --- |
| Name | Easy to recognize, but can change or be reused. |
| Stable business code | Useful when the business guarantees uniqueness and immutability. |
| Generated ID | Independent of business attributes, but users need a name or label to recognize it. |

The choice depends on the business requirements. A managed agent that can be renamed, reclassified and versioned benefits from a generated ID. It should be assigned when the agent is created, not whenever the definition is loaded or a run starts.

YuMes uses a GUID generated by [Base](../../../../src/YuMes.Domain/Entities/Base.cs). Its [Agent configuration](../../../../src/YuMes.Infrastructure/Persistence/Configurations/AgentConfiguration.cs) uses Id as the primary key and separately enforces a unique lowercase name among active agents. The name restriction prevents catalog ambiguity; it does not make the name the identity.

### Modeling identity relationships

Now Atlas has two versions and is available to two projects. Storing everything in a single record would make it difficult to retain versions or represent independent project availability.

We need separate records for things that have different identities or lifetimes. A **primary key (PK)** identifies a record; a **foreign key (FK)** references a record in another table.

![One Agent has many AgentVersion records and many ProjectAgent assignments. Each assignment references exactly one Project and one Agent; each version references its owning Agent.](images/identity-data-model.svg)

| Entity | What its identifier represents | Example |
| --- | --- | --- |
| Agent | A managed catalog agent | A-001 |
| AgentVersion | A particular version record | V-021, version number 2 |
| ProjectAgent | Availability assignment record | Assignment PA-101 (Project A + A-001) |

Version number 2 alone is ambiguous: Sentinel can also have a version 2. An AgentId and VersionNumber together identify a version record within an agent; a separate version ID can reference that specific record directly.

A rule that must remain true as the system changes is called **an invariant**. For example, a version must belong to an agent, and the same project-agent pair should not have two contradictory availability records.

YuMes already expresses these boundaries in the domain and persistence configuration:

- [AgentVersion configuration](../../../../src/YuMes.Infrastructure/Persistence/Configurations/AgentVersionConfiguration.cs) enforces unique version numbers within each agent and at most one active version per agent.
- [ProjectAgent configuration](../../../../src/YuMes.Infrastructure/Persistence/Configurations/ProjectAgentConfiguration.cs) references the agent and project and enforces a unique pair of their IDs.

The domain controls valid operations, while database constraints protect persisted relationships, including when concurrent requests compete. These constraints do not replace authorization or guarantee that every workflow is verified.

An execution record, if persisted, should distinguish the agent, selected version, project and run rather than treating them as interchangeable. The exact run-record contract remains a separate design investigation.

### Identity anti-patterns

A design choice may seem convenient at first but repeatedly cause problems as the system grows. Such a recurring poor solution is called **an anti-pattern**.

Consider what happens when the team evolves Atlas using these shortcuts:

| Anti-pattern | Failure scenario | Better approach |
| --- | --- | --- |
| Name as the persistent identity | Renaming Atlas breaks an assignment. Reusing the name can misattribute history. | Store AgentId; display the current name separately. |
| Model or instruction hash as identity | Atlas and Sentinel with identical configuration appear to be the same agent, or an edit changes Atlas's ID. | Use a stable agent ID; use hashes only when useful for comparing content. |
| Version number as a global ID | Atlas version 2 and Sentinel version 2 become ambiguous. | Use a version ID or the agent ID and version number together. |

Imagine the team wants to rename Atlas, improve its instructions and make it available to another project.

Atlas is still the same agent. Keep its ID (A-001), publish a new version for the improved instructions, and enable it for the second project if authorized. This preserves its history.

We should verify that:

- Renaming Atlas does not change its ID.
- Publishing a new version keeps the previous version.
- Enabling or disabling Atlas in one project does not affect the other.
- Two independently created agents have different IDs, even if they use the same configuration.

These checks are planned, not executed yet.

Next, we will trace these concepts through the actual YuMes architecture and determine which behaviors already have evidence and which still require verification.

## Part 5 — YuMes architecture

### From catalog identity to execution

An engineer selects Atlas in YuMes Playground and asks it to review a solution. We now know that the identifier, definition, project assignment and runtime instance have different responsibilities.

Where do these responsibilities meet in the application?

![The YuMes Web controller dispatches an AgentId to the Application handler. The handler loads the Agent and active version, verifies caller and project availability, resolves authorized tools and passes execution configuration to the reusable SDK. The SDK creates an execution-time agent and returns a result; the handler returns the active version ID with the result.](images/catalog-to-runtime.svg)

The [AgentsController](../../../../src/YuMes.Web/Controllers/AgentsController.cs) dispatches Playground selection and execution through Mediator. The [selection query](../../../../src/YuMes.Application/Agents/Queries/GetAgentPlaygroundQuery.cs) requires a manageable current project and checks that any selected test version is a draft in that project. The [execution handler](../../../../src/YuMes.Application/Agents/Commands/RunAgentPlaygroundCommand.cs) revalidates the submitted project and runs only an explicitly selected project draft. Published versions run through saved conversations.

The handler then resolves authorized tools and builds an execution request. This is the relevant excerpt from the existing source:

```csharp
var result = await runtime.RunAsync(new AgentRunRequest
{
    Agent = new AgentDefinition(
        agent.Name, instructions, version.Model,
        (float)version.Temperature),
    Input = prompt,
    History = history,
    Tools = tools
}, token);

return new(PlaygroundResultStatus.Completed, result.Output, version.Id);
```

Notice that the SDK's [AgentDefinition](../../../../sdk/YuMes.Agentic.Abstractions/Core/AgentDefinition.cs) contains the name, instructions and model settings, not the catalog AgentId. The [AgentRunRequest](../../../../sdk/YuMes.Agentic.Abstractions/Core/AgentRunRequest.cs) also carries the input, history and resolved tools.

The application owns the product-specific identity and authorization decisions. The reusable SDK receives what it needs for execution without depending on the YuMes catalog or project entities.

The [AgentRunner](../../../../sdk/YuMes.Agentic/Core/AgentRunner.cs) creates a run scope, prepares the execution-time agent using Microsoft Agent Framework and disposes scoped resources after execution. This is how a saved Atlas definition becomes executable without making its logical identity dependent on the runtime object.

### Execution traceability

Atlas returns a design review. Later, the engineer needs to investigate how it was produced.

The ability to connect an execution to its relevant identities, configuration and outcome is called **execution traceability**.

| Reference | What it explains | Current source evidence |
| --- | --- | --- |
| AgentId | Which catalog agent was selected? | Accepted by the Playground command. |
| VersionId | Which definition version was selected? | Returned with a successful Playground result. |
| ProjectId and UserId | Under whose project and caller context did the request run? | Read and checked by the handler. |
| RunId | Which execution attempt occurred? | Generated inside AgentRunner and used in logs when logging is enabled. |

These references exist at different boundaries. They are not yet demonstrated as a single durable execution record. In particular, the current [AgentRunResponse](../../../../sdk/YuMes.Agentic.Abstractions/Core/AgentRunResponse.cs) returns output, not the SDK's RunId. The Playground handler's return value does not prove that the full identity and configuration history is persisted.

There is already a useful version consistency check: if a request includes previous conversation turns but the supplied conversation version differs from the active version, the handler returns VersionChanged before calling the runtime. This prevents that request from silently replaying its history with a different active version. It does not establish durable conversation storage or guarantee reproducible output.

We should therefore verify and agree on the required correlation and retention semantics before introducing a new run record or changing the SDK contract.

## Key takeaways

The model is a dependency, not the managed agent's identity. Identity can persist while definitions change. Logical independence differs from operational autonomy. Runtime instances and runs have different lifetimes from logical identity. A version identifies a particular definition revision, metadata describes the agent, and stable identifiers keep references intact. Ownership establishes accountability, scope defines boundaries, and authorization must be enforced independently of identity. Choose stable keys and model version and project relationships explicitly to avoid ambiguous or broken references. Keep product identity separate from reusable execution contracts and verify the boundaries with observable evidence.

Continue to the [planned practical lab](Lab.md) after theory review.
