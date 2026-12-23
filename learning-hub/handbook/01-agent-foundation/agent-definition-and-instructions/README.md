# Agent Definition & Instructions

[Progress outline](../../outline.md) · [Handbook index](../../README.md) · [Lab](Lab.md)

![Cover diagram showing how an agent definition guides Atlas's review instructions and response, while runtime authorization remains separate.](images/agent-definition-and-instructions-cover.svg)

## Summary

An agent definition describes the behavior people expect from an agent. Instructions explain that behavior to the model, while constraints and authorization set boundaries around what the system permits.

## Business Story

A team asks Atlas to review a proposed change to a customer’s service. “Help with the change” sounds simple, but it leaves important questions open. Should Atlas inspect the repository, explain risks, or make edits? Should it ask before taking an action? What should its answer include?

The team needs to describe Atlas’s job clearly enough that people can predict what it will try to do. A name such as “Atlas” helps people identify it, but the name does not explain its work.

## Purpose of this topic

Learn what belongs in an **agent definition**, how **instructions** guide behavior, and why instructions cannot grant permissions. Part 1 introduces the distinction through Atlas. Part 2 shows how to make instructions clearer and more useful. The lab and assessment are planned and have not been completed.

## Contents

- [Part 1 — What does an agent definition describe?](#part-1--what-does-an-agent-definition-describe)
  - [A name does not describe a job](#a-name-does-not-describe-a-job)
  - [Instructions turn a purpose into guidance](#instructions-turn-a-purpose-into-guidance)
  - [Instructions do not grant access](#instructions-do-not-grant-access)
  - [A useful first definition for Atlas](#a-useful-first-definition-for-atlas)
- [Part 2 — Writing instructions Atlas can follow](#part-2--writing-instructions-atlas-can-follow)
  - [State the work](#state-the-work)
  - [Point to the available evidence](#point-to-the-available-evidence)
  - [Explain what to do when evidence is missing](#explain-what-to-do-when-evidence-is-missing)
  - [Ask for a response people can use](#ask-for-a-response-people-can-use)
  - [Add or change guidance](#add-or-change-guidance)
  - [Keep changes in a version](#keep-changes-in-a-version)
  - [Put the guidance together](#put-the-guidance-together)
- [Key takeaways](#key-takeaways)

## Part 1 — What does an agent definition describe?

### A name does not describe a job

Suppose a team has two agents:

| Name | What the team needs to know |
| --- | --- |
| Atlas | Which agent is this? |
| Atlas’s definition | What work should this agent do, and what behavior should people expect? |

The name helps a person find the agent. The **agent definition** explains its intended job and behavior.

For example, the team might define Atlas as an assistant that reviews proposed software changes, explains risks, and suggests next steps. That says more than “Atlas helps with software.” It gives the team a way to judge whether a response fits the agent’s purpose.

An agent definition is not necessarily one field or one prompt. It is the description of the agent’s intended behavior, expressed through the parts the product supports. Those parts can include its purpose, scope, instructions, constraints, and expected response.

![A definition describes purpose, scope, instructions, constraints, and expected response.](images/definition-parts.svg)

### Instructions turn a purpose into guidance

The **purpose** says what the agent is for. **Instructions** give the model guidance about how to act while serving that purpose.

A vague instruction such as “review this change” leaves many choices unclear. Atlas may not know whether to start with the diff, how to treat missing evidence, or how to present risks.

A clearer instruction could say:

> Review the proposed change for correctness and likely operational risks. Use only evidence available in the supplied repository context. If an important detail is missing, say what is missing instead of guessing. Summarize findings before giving recommendations.

This tells Atlas what to focus on and how to respond when it lacks evidence. It does not guarantee perfect results. Models can misunderstand or fail to follow instructions, so important behavior still needs evaluation.

Instructions are one part of a definition. They do not replace the purpose, available capabilities, constraints, or system rules around execution.

### Instructions do not grant access

The team may tell Atlas to inspect repository files. That sentence does not give Atlas repository access.

Access depends on the tools made available to the execution and the authorization checks applied to the current user and project. If Atlas has no permitted repository-reading capability, its instruction cannot create one. If a user lacks access, the instruction must not bypass that restriction.

![IMPORTANT: Instructions guide model behavior. Runtime authorization controls whether an action is allowed.](images/callouts/01-important.svg)

This distinction matters because an agent can be instructed to do something that the system must still refuse. For example, “read the customer’s production secrets” is not permission. The runtime must enforce the actual security boundary.

### A useful first definition for Atlas

A first description can answer a few plain questions:

| Question | Atlas’s answer |
| --- | --- |
| What is the purpose? | Review proposed software changes. |
| What is in scope? | Explain correctness concerns and operational risks visible in the supplied context. |
| How should it work? | Give evidence for each finding and state when information is missing. |
| What should it avoid? | Do not claim to have inspected files or systems it could not access. |
| What should a useful response contain? | Findings, evidence, uncertainty, and suggested next steps. |

These answers make Atlas easier to configure and evaluate. They do not define every runtime detail. Model selection, tool availability, authorization, budgets, and execution records have their own responsibilities.

In YuMes today, an agent version holds its instructions and model settings, while tool assignments are managed separately. That is why an agent definition is broader than its instructions alone.

## Part 2 — Writing instructions Atlas can follow

Atlas receives a proposed change with a short description and a diff. The team asks it to “find every problem.” That request sounds clear, but Atlas may not have test results, the full service context, or permission to inspect other files.

We will improve the instruction one piece at a time. Each section adds a sentence to the same draft, so you can see how a broad request becomes something Atlas can follow and the team can review.

![A clear instruction gives Atlas the work, evidence to use, guidance for missing evidence, and a useful response shape.](images/instruction-guidance.svg)

### State the work

Start with the job Atlas has been asked to do. “Find every problem” promises more than Atlas can guarantee and does not say what kind of problems matter.

The team narrows the request to the supplied change and names two concerns: correctness and operational risk. The first sentence is:

> Review the supplied software change for likely correctness and operational risks.

“Likely” keeps the request realistic: Atlas should look carefully, but the team should not treat its review as proof that every problem was found.

### Point to the available evidence

Now the team asks: what can Atlas use to support its findings? It has the diff, some file contents, and results from tools used during this review. It may not have the whole repository or access to other systems.

Add one sentence to the draft:

> Base findings on the diff, file contents, and tool results provided for this review.

This gives Atlas a clear basis for its review. Asking it to connect findings to that evidence makes them easier for the team to check. It does not make a finding automatically correct or provide access to anything that was not supplied and authorized.

### Explain what to do when evidence is missing

The diff does not show whether tests passed. Atlas should not fill that gap by guessing or imply that it ran tests.

Add guidance for uncertainty:

> For each finding, cite the available evidence and explain its impact. If key evidence is missing, name it and say how it affects confidence. Do not claim a test or action occurred unless its result is present.

Now Atlas has a way to report the limits of its review. The team can decide whether to provide more context, investigate further, or accept the uncertainty.

### Ask for a response people can use

The team also needs an answer it can act on. Findings should explain what Atlas noticed and why it matters; recommendations should make a possible next action clear.

Add a final expectation:

> Finish with concise recommended next steps.

The instruction now says what work to do, what evidence to use, how to handle missing information, and what the team should receive. The team can adjust it after comparing Atlas’s answers on real review examples.

### Add or change guidance

Later, the team may want Atlas to label findings by severity. If that adds a new expectation, append a sentence that explains it:

> If the team supplies a severity scale, label each finding with the matching level and explain the reason.

When a new requirement changes an older one, revise the earlier wording so Atlas is not left with two conflicting directions. Adding more text does not automatically make the instruction better; include guidance that helps Atlas do the assigned work. An added requirement can change what Atlas is asked to do, but it cannot give Atlas new tools or permissions; the runtime controls access.

### Keep changes in a version

The team should be able to tell which instructions are active and which revision they are reviewing. In YuMes today, an owner can copy an existing agent version into a new draft, edit the draft, and save it without changing the active version. Activating the draft archives the previously active version.

An [agent version](https://github.com/agent-crafts/YuMes-FDE/blob/main/src/YuMes.Domain/Entities/AgentVersion.cs) stores instructions, model, and temperature. The agent’s identity is held separately in [Agent](https://github.com/agent-crafts/YuMes-FDE/blob/main/src/YuMes.Domain/Entities/Agent.cs), and tool assignments are held separately in [AgentTool](https://github.com/agent-crafts/YuMes-FDE/blob/main/src/YuMes.Domain/Entities/AgentTool.cs). So the current version history preserves instruction and model changes, but it does not capture the full agent configuration, including tool assignments.

### Put the guidance together

Here is the complete instruction the team has built, including the new severity guidance:

> Review the supplied software change for likely correctness and operational risks. Base findings on the diff, file contents, and tool results provided for this review. For each finding, cite the available evidence and explain its impact. If key evidence is missing, name it and say how it affects confidence. Do not claim a test or action occurred unless its result is present. If the team supplies a severity scale, label each finding with the matching level and explain the reason. Finish with concise recommended next steps.

Try reading each sentence as a question the team answered: What work should Atlas do? What evidence can it use? What should it do when something is missing? What should the team receive?

Instructions guide model behavior; they do not ensure that Atlas follows every request. Tools, authorization, and other runtime controls remain responsible for what Atlas can access and do.

## Key takeaways

- **Identity** helps distinguish an agent; its **definition** describes the intended behavior.
- **Instructions** guide the model, but they are only one part of the definition.
- Instructions cannot grant access or replace runtime authorization.
- Clear purpose, scope, constraints, and response expectations make behavior easier to review.
- Useful instructions describe the work, evidence, uncertainty handling, and response people need.
- A written definition is guidance to evaluate, not proof that an agent will always behave correctly.
