---
name: backend-code-formatting
description: Format and review backend C# code consistently across YuMes, the Agentic SDK and tests without changing behavior.
---

# Backend code formatting

Apply this skill when creating, modifying or reviewing C# files in `src/`, `sdk/` and `tests/`. Follow the root [EditorConfig](../../../.editorconfig) and existing architectural skills.

## Layout

- Use four spaces, no tabs, UTF-8, LF line endings, a final newline and no trailing whitespace.
- Use file-scoped namespaces and Allman braces. Use explicit braces for control-flow bodies.
- Place System using directives first, sort imports alphabetically and remove unused imports.
- Prefer lines of at most 120 characters; do not split literals or identifiers merely to satisfy the limit.
- Keep short declarations on one line. For long constructors, primary constructors, records and method signatures, put one parameter per line with one additional indentation level.
- Wrap long argument lists similarly. Break complex conditions at logical operators and indent continuation lines consistently.
- Put each operation in a long LINQ chain on its own line. Keep simple expressions compact.
- Separate logical blocks and members with a single blank line. Group fields, constructors, properties and methods logically; preserve meaningful existing ordering.
- Preserve established naming, nullable annotations, async conventions and accessibility. Do not change behavior, public contracts or architecture as part of formatting.

## Example

```csharp
public sealed class GetAgentToolsHandler(
    IToolRepository tools,
    IProjectToolRepository projectTools,
    IMcpToolRepository mcpTools,
    IMcpServerRepository servers,
    IProjectMcpServerRepository projectIntegrations)
    : IQueryHandler<GetAgentToolsQuery, IReadOnlyList<AgentToolSummary>>
{
    // Implementation.
}
```

## Validation

From the repository root, use the .NET 10 SDK and scope formatting to changed C# files:

```sh
dotnet format whitespace YuMes.slnx --include path/to/ChangedFile.cs
dotnet format whitespace YuMes.slnx --verify-no-changes --include path/to/ChangedFile.cs
```

Replace the example path with the actual changed files. Review the diff and manually check wrapping, member layout and other conventions not enforced by the formatter. Do not reformat unrelated files, generated code or existing migrations. For behavior changes, follow the build and test requirements in [AGENTS.md](../../../AGENTS.md). Report actual validation results.
