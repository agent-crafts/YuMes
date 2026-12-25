# YuMes Learning Hub — approved direction and implementation handoff

Status: initial implementation committed; dependency installation, lockfile, build, browser verification and deployment pending. Owner approved the UI skill exception for this hub only.

## Product intent
Build an independent static educational website in this repository, not a feature of the .NET agent runtime. The owner approved the interactive graph-first V2 direction: hover for a definition, click for deeper explanation and practical examples, and meaningful pictures and shapes to make difficult concepts easier. The hub connects scientific knowledge, architecture, engineering practice and mastery across the topic-based handbook. Keep learning-hub/handbook authoritative; do not fork the curriculum. Optionally add a navigation link from YuMes later, as a separately reviewed change.

## Architecture
Use learning-hub/ for Docusaurus, React and TypeScript; React Flow for interactive nodes/edges and ELK.js for automatic layout; MDX for embedded components, Mermaid and accessible SVG for diagrams. These are selected directions, not installed dependencies. Verify compatible supported versions, pin a lockfile, and keep Node tooling independent of normal .NET builds. Read existing Markdown directly or generate a build-time projection with stable routes and working relative assets; do not maintain duplicate prose. No database, LLM API, credentials or backend dependency in the first release. GitHub Pages is a candidate only: verify repository visibility, Pages eligibility, access policy and base URL before publishing. Never expose private handbook content without authorization.

## UX requirements
- Desktop: persistent topic navigation, central spacious graph canvas, selected concept detail panel; mobile: responsive canvas and accessible stacked details. Dark and light themes, consistent typography, semantic branch colors, visible focus and sufficient contrast.
- Use real graph nodes and labeled relationships, not a grid of buttons. Support expand/collapse, search, zoom, pan, fit view, minimap and selection. Avoid overlapping nodes and clipped text. Start with a readable overview; reveal details progressively.
- Hover/focus reveals concise definition without navigation; click/tap opens definition, practical example, key distinction, related concepts, diagrams and deep links to theory, lab, assessment and actual code when verified. Provide keyboard equivalent and accessible text/tree fallback.
- Tabs or equivalent navigation: Knowledge Map, Theory, Lab, Assessment. Preserve existing handbook content and distinguish planned lessons.
- Visual learning: reuse existing topic diagrams; add original architecture, process, comparison and sequence diagrams when they explain a concept. Include alt text, captions and accessible equivalents. Avoid decorative or misleading images.
- Interactive simulations: deterministic step-through Observe → Decide → Act → Evaluate → Adapt/Stop; use the illustrative HTTP 401 scenario, display simulated observations and approval boundaries. Never imply a real agent or production action executed.
- Do not equate self-checks, quiz scores or a merged PR with demonstrated mastery.

## Data contract
Each topic owns knowledge-map.json next to README.md, Lab.md, assessment.md and images/. Agentic AI Fundamentals is the pilot. schemaVersion, stable internal lesson identifier, title, groups (stable group id/title and concepts), relationships (from/to/type), visuals (relative file, concept IDs, alt). Each concept has stable unique id, title, definition, example, source (topic-relative file and optional anchor), status. Extend with keyDistinction, verified code references and assessment references as needed; validate references, IDs, source anchors, asset existence and schema at build time. Use typed relationships across branches, not only hierarchy. Preserve provenance and distinguish illustrative vs verified. Do not invent missing theory: the outline mentions GitHub Copilot fundamentals but Agentic AI Fundamentals theory does not currently explain it; reconcile with the owner before adding content.

## Delivery sequence and acceptance
1. Foundation (this change): durable requirements, pilot data and discoverable agent handoff.
2. UI foundation: apply the owner-approved hub-only UI skill exception. Scaffold Docusaurus, integrate handbook without copying content, establish navigation and independent build.
3. Knowledge Explorer: reusable graph, tooltip, detail panel, search, keyboard/touch and layout. Verify Agentic AI Fundamentals coverage, related edges, source links, responsive behavior and both themes.
4. Visual learning: render existing diagrams, add missing diagrams where helpful, validate assets and accessibility.
5. Agentic AI Fundamentals pilot: integrate theory, lab, assessment and deterministic simulation; review with owner before scaling.
6. CI: reproducible npm ci, type checking, data/link validation, static build, focused component tests and desktop/mobile browser smoke tests. Test deployment base path. Do not claim checks that did not run.
7. Scale to remaining topics incrementally; preserve planned status, link verified YuMes implementation, and track knowledge, engineering and mastery separately.

## Next-agent handoff
Read root AGENTS.md, learning-hub/handbook/AGENTS.md, outline.md and this file. Inspect current main and this feature branch/PR before changes. Next: generate and commit npm lockfile, run build and browser checks, fix findings, then review the Agentic AI Fundamentals pilot before expanding maps. Use English for repository artifacts. Do not merge or deploy without owner approval. Do not modify YuMes runtime, authentication or persistence for this feature. Record actual verification and update the handbook outline after meaningful milestones. Agentic AI Fundamentals lab remains illustrative; no new learner assessment or mastery evidence exists.

## Local development
From learning-hub run `npm install`, `npm run start`, and `npm run build`. Commit the generated lockfile before switching CI to npm ci. No deployment is authorized.

## Startup compatibility
Reported startup failure: Webpack ProgressPlugin rejects webpackbar options on Node 24.15.0. Pin webpack 5.99.9 as a compatibility mitigation pending verification. CI also reported missing Docusaurus ambient types and unknown React child; explicit type packages and boolean guard added. Verify clean install, typecheck, build and start; lockfile still pending.

## Learning Studio design revision
Owner requested a dedicated redesign. Use the YuMes application palette: a light workspace, dark-green navigation, and lime accents, with compact curriculum navigation, a full-size dotted canvas, balanced two-sided branch layout, progressive disclosure (collapsed by default), a concept inspector and theme-aware tokens. The handbook home introduces the Understand, Design, Implement, Validate and Demonstrate learning cycle and gives a direct starting point. The pilot now uses deterministic branch layout rather than ELK for the overview; retain React Flow and existing content. Browser review at desktop/mobile widths, keyboard interaction, theme contrast, graph fit and startup/build remain required. Do not treat authored CSS as visual verification.

## Unified lesson workspace
Owner approved in-place Knowledge Map, Theory, Lab and Assessment navigation. Query parameters topic/tab/anchor preserve deep links and browser history. Markdown is projected from the handbook at build time and loaded on demand with GFM and sanitized HTML; existing standalone Docusaurus routes remain available. The Agentic AI Fundamentals simulation belongs only to Lab. Verify Markdown parity (including diagrams, code and answer disclosure), links, refresh/back, mobile and both themes before merging. Mermaid fences in the embedded renderer currently display as code; standalone docs retain Mermaid support.
\n## In-workspace standalone navigation cleanup\nThe build-time handbook projection removes standalone navigation rows made solely of Theory/Lab/Handbook/Progress links, including rows immediately beneath document headings. The original Markdown remains untouched. Agentic AI Fundamentals theory, Lab and Assessment each validate that exactly one such row was removed. Other narrative and reference links are preserved.\n

## Interactive assessment
Build-time parser projects existing assessment.md questions and explicit answer keys into JSON. The reusable React exam supports single/multiple selection, progress, submission, exact-set scoring, explanations and retake. Up to 20 recent scores per lesson are stored in browser localStorage, not the handbook tracker. Static answer keys are inspectable; this is practice, not a secure exam or mastery certification. Planned content retains its provisional introduction. Build and browser verification pending.


## Reading design system
Theory, Lab and Assessment use scoped theme-aware reading tokens: muted body text, blue section headings, brighter subheadings and emphasis, violet inline code, amber quotations, and semantic green/red exam feedback. Preserve the existing workspace shell, first-heading spacing, source content and exam behavior. Limit prose line length, separate major sections, and style tables and code for readability. Embedded code blocks remain plain text without a syntax-highlighting integration. Browser and accessibility verification pending.


## Curriculum expansion
Agent Identity and Tool Calling & Environment have curated knowledge maps linked to existing theory headings and diagrams. Future topics remain planned; do not invent completed theory or mastery. Existing lesson and assessment projection applies to all listed topics. Expand curated maps when each chapter is authored. Browser/build verification pending.

Assessment history can be cleared per lesson with explicit confirmation. Only that lesson's browser-local saved attempts are removed; current answers and displayed results remain intact. Storage failures are reported.

Fenced Markdown code in Theory and Lab uses rehype-highlight after sanitization, with a reusable CodeBlock wrapper, theme-aware tokens, language labels and clipboard copying. Unknown languages remain plain text; no automatic language detection or line numbers. Browser/build verification pending.

Sidebar structure is configured in `learning-hub/handbook/sidebar.json`; preparation validates unique section IDs and exactly one membership per handbook topic. Sections are always expanded with static headings matching Learning path and indented lesson items. Internal IDs and total counts are intentionally hidden in the sidebar; progress statuses remain sourced from outline.md.

## Handbook image serving
The Handbook is the sole authored image source. Docusaurus serves `./handbook` as an external static directory; embedded lesson images and knowledge-map visuals use the same base-aware topic-relative URL (`<base>/<topic-slug>/images/...`). Preparation no longer copies images into `static/lesson-content` or `static/visuals`. The existing standalone Docusaurus documentation projection still includes images for its Markdown bundler. Docusaurus copies external static assets into the production output automatically. This configuration also serves other files in the handbook directory (including raw Markdown, JSON and authoring instructions); review the full published asset scope before any authorized deployment. Old local `static/visuals` output is obsolete and ignored; remove it manually if present. Do not author images in the hub. Build and browser verification pending.

## Handbook home
The default Studio route is the Handbook overview; the brand and first sidebar item return home. Existing topic/tab deep links and browser history remain supported. The introduction is projected from handbook README.md, sections from sidebar.json, and chapter status from outline.md. Shared Markdown resources open separately; the YuMes foundation links to main. Theory completion is not mastery. Build and browser verification pending.

## Global handbook search
Preparation generates static/search-index.json from projected Theory and Lab Markdown sections, chapter titles, curated map definitions/examples, glossary and references. Assessments are excluded entirely. MiniSearch runs locally in the browser with lazy loading, title boosting, prefix and fuzzy matching. Ctrl/Cmd+K opens a native modal with category filters, keyboard navigation and theme-aware styling. Concept results open their source Theory/Lab anchor; shared resources open separately as raw Markdown. Planned status is preserved. No service or API key is required. Run npm run test:search, validate, typecheck and build; verify same-page anchor navigation, keyboard and mobile behavior in browser.

## Context-aware Theory sidebar
Theory replaces the curriculum with an outline of the rendered lesson H2–H4 headings, preserving actual renderer-generated IDs (including duplicate heading suffixes). A MutationObserver synchronizes the outline when asynchronous Markdown renders; workspace scrolling highlights the current heading. Clicking a heading updates the existing anchor route and scrolls to it. Back to curriculum switches to the current topic's Knowledge Map. Other tabs and home retain curriculum navigation. No new dependency or authored outline is needed. Browser verification pending.

## Public tab routes
The workspace labels and query values are Explore (`tab=explore`), Learn (`tab=learn`), Lab (`tab=lab`) and Assessment (`tab=assessment`). Legacy `map` and `theory` query values remain readable for bookmarks. Generated Markdown filenames and standalone Docusaurus handbook routes retain their existing theory naming; the embedded renderer translates Learn to the theory content file. Search categories and navigation use the new public labels.

### Repository link projection
`prepare.mjs` resolves repository-only Markdown links against their original source location before generating standalone and embedded content. Published handbook links and images remain unchanged; missing relative link destinations fail validation. Repository references default to `main` (override with `HUB_REPOSITORY_REF` for previews). Strict Docusaurus broken-link checks remain enabled. Run `npm run test:links` to verify the resolver.

## Unified Learning Hub routes
Standalone Docusaurus docs are disabled. Preparation projects lessons directly from authoritative handbook Markdown without generating a second docs tree. Legacy lesson theory/lab/assessment routes render redirect-only pages into the unified workspace; the handbook root redirects home. Existing shared raw resources remain available. Browser and hosting verification pending.

## Handbook ownership
The authoritative curriculum now resides in `learning-hub/handbook/`. Its directory structure, published lesson routes and asset URLs are unchanged. The root `docs/` remains product documentation and the consolidated mastery record. No duplicate handbook is maintained. Verify preparation, link and search tests, type checking and the static build before merging.

## Learning Hub branding
The Learning Hub uses its own YuMes-palette version of the mark: `static/img/favicon.svg` uses dark green (`#13231d`) and lime (`#ceef90`), matching the main application's navigation and accent. Keep the existing mark geometry; regenerate the 192×192 and 512×512 PWA PNGs from this SVG when its colors change. These assets are local to the hub and do not replace YuMes product branding.

## Incremental discipline migration

Foundational topics are authored under `handbook/01-agent-foundation/`; Other topics remain in their original folders. The outline is authoritative for the source location. Preparation separates the source path (used for Markdown, map visuals and images) from the stable public topic slug (used for workspace URLs, generated lesson content, search results and browser-local assessment scores). The original legacy theory/lab/assessment routes remain valid, and nested paths are accepted as aliases. Raw handbook file URLs follow the new source locations. No lesson, assessment or progress data was rewritten.

## Roadmap-aligned curriculum

The handbook defines nine learning disciplines aligned with the product roadmap. Existing lesson IDs remain stable; sidebar groups represent disciplines rather than chronological order. Discipline indexes may include planned topics without projecting them as completed lessons. Knowledge & Context Engineering has no dedicated existing lesson yet; its index links related material. Physical migration remains incremental.
