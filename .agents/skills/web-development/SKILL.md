---
name: web-development
description: Implement or modify the YuMes Web layer using ASP.NET Core MVC, Razor, existing UI components, responsive design, CSS, JavaScript and Tailwind conventions.
---

# Web development

Follow the global architecture and security rules in [AGENTS.md](../../../AGENTS.md). For UI and UX changes, also read and apply the [ui-ux-pro-max skill](../ui-ux-pro-max/SKILL.md).

## UI and UX

- Follow the existing design system, Razor layouts, shared components, navigation, view models, CSS and JavaScript conventions.
- Maintain consistent, responsive, accessible and mobile-first interfaces.
- Reuse existing UI components before introducing new ones.
- Keep business logic and application workflows out of the presentation layer.
- Connect functional UI features to real application use cases and server-backed data.
- Follow the [styles guide](../../../src/YuMes.Web/Styles/README.md). Preserve the existing Tailwind configuration without Preflight.
- Run `npm ci` and `npm run css:build` in `src/YuMes.Web` when changing Tailwind inputs or utility classes. Include updated generated CSS when applicable.
- Do not introduce a Node.js dependency into normal .NET builds or publishing.

## Validation

Follow the validation requirements in AGENTS.md and verify affected UI behavior, responsive layouts and accessibility. Run the CSS build when required by the conventions above.

## Rich content validation

No agent tools are required. Ask an active agent to return each fenced block.

| Format | Prompt | Expected |
| --- | --- | --- |
| C# | Return a fenced csharp implementation of a record | Syntax colors |
| Mermaid | Draw a flowchart of API to database in a mermaid fence | Diagram |
| Chart | Return a chart fence with {"type":"bar","labels":["A","B"],"values":[10,20]} | Bar chart |
| Math | Return a math fence with E=mc^2 | Typeset formula |
| UI | Return a ui fence with {"title":"Login","fields":[{"label":"Email","type":"email"},{"label":"Password","type":"password"}]} | Local interactive fields |
| Invalid | Return a chart fence with invalid JSON | Source remains visible |
| Security | Return raw script HTML and a mermaid click directive | No execution |
| Regression | Send another message, copy response, reset and close | Existing behavior preserved |

The renderer currently loads version-pinned CDN modules. Browser network access is required. Review dependencies and migrate to locally bundled packages before production. No image generation or external agent tools. UI is a limited form preview, not a full design editor.

### Diagram lightbox QA

Click a rendered Mermaid diagram to open the enlarged preview. Verify Minimize, clicking the enlarged image, and Escape each close only the preview, restore focus to the diagram, and preserve the conversation. Verify keyboard activation with Enter/Space, multiple diagrams, and mobile viewport sizing. No additional dependency is required.

### Instruction ownership

`YuMes.Application.Agents.Playground.PlaygroundInstructions` composes the active agent version's instructions with the Playground's shared presentation instructions at execution time. Agent definitions remain unchanged. Other consumers can define their own presentation instructions; `YuMes.Agentic` and its abstractions remain independent of presentation formats. The browser renderer remains responsible for validation and display.
