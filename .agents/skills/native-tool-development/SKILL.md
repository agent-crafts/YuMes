---
name: native-tool-development
description: Implement or modify YuMes application native tools, including provider contracts, naming, registration, CQRS dispatch and authorization.
---

# Native tool development

## Implementation conventions

Implement new application native tool providers using `IFunctionProvider` from `YuMes.Agentic.Tools`. Return the native tool metadata and handler through `GetDefinition()`. This contract does not grant tool access; authorization remains explicit.

Use singular native tool provider names ending in `Tool`; each provider returns one definition. Keep application native tool implementations in `Tools/Native`, grouped by business capability (for example, `AgentManagement`). Authorize tools through persisted direct agent assignments in `agent_tools`, shared across tool categories. Agent roles do not grant tool access. Reuse existing application use cases; do not duplicate business logic in tool adapters.

## Naming convention

Name each native tool provider after its business operation: `<Verb><Resource>Tool` in PascalCase, with a corresponding stable lower snake_case tool identifier. Use List for collections, Get for a single resource, Create/Update/Delete for mutations, and a precise domain verb for other actions. Use plural resources for collection operations and singular resources for individual operations. Avoid generic provider names that hide the operation.

| Operation | Provider class | Tool identifier |
| --- | --- | --- |
| Read collection | ListEngineeringAgentsTool | list_engineering_agents |
| Read individual | GetAgentProfileTool | get_agent_profile |
| Create | CreateAgentDraftTool | create_agent_draft |
| Update | UpdateAgentDraftTool | update_agent_draft |
| Delete | DeleteAgentTool | delete_agent |
| Business action | ActivateAgentVersionTool | activate_agent_version |

Examples other than ListEngineeringAgentsTool are naming examples, not approved or implemented capabilities. Match the file name to the provider class. Define the identifier once as a ToolName constant on the provider; reuse it in GetDefinition and permission mappings. Do not duplicate production identifier literals. Keep names and descriptions aligned with actual behavior; naming alone does not establish read-only semantics or authorization. Treat identifier changes as contract changes and update consumers, permissions, tests and documentation together. Do not rename published identifiers without reviewing compatibility.

## CQRS integration and validation

- Dispatch application commands and queries through Mediator's `ISender`; never invoke handlers directly.
- Verify provider registration, stable identifiers, explicit permissions and actual tool behavior. Add focused tests for changed application behavior and report validation results according to `AGENTS.md`.
