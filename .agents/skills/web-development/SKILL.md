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
