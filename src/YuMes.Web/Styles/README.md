# Tailwind in YuMes.Web

The shared Razor layout uses local Tailwind utilities for sidebar navigation. The rest of the interface still uses `site.css`. Preflight is intentionally omitted to avoid resetting existing styles.

From this web project directory, run `npm ci` and then `npm run css:watch` while editing Razor classes. For a one-time production build, run `npm run css:build`. Keep the generated `wwwroot/css/utilities.css` alongside the sources so a normal .NET build or publish does not require Node.js. Use complete utility class names in Razor so the scanner can find them.

## Compact dialogs

Use the shared native `dialog` styles and `--modal-*` tokens in `site.css` for form and confirmation dialogs. Default width is 460px, padding 16px, controls 34px (44px for coarse pointers), and gap 8px. Keep wide draft editors and the Playground workspace at their existing specialized dimensions. Avoid duplicating control sizing in individual features; keep feature CSS for layout and behavior only.

## Button loading

For same-profile integration connection tests and status confirmations, show progress inside the submitting button and prevent repeated submissions. JavaScript submits these forms using fetch with the existing antiforgery field, receives JSON, and updates the current profile without document navigation. Sync / Add tools and Import also use fetch, returning the shared server-rendered tools panel to preserve schema details, selection rules and delete dialogs. Non-JavaScript submissions retain the existing full-page fallback. Ordinary navigation retains the delayed workspace loader.

## Compact cards

Use the shared `studio-card-grid` and `studio-agent-card` catalog components. Card padding is 10px, grid gap 8px, icons 30px, and action controls 30px (44px on coarse pointers). The grid displays two columns at container widths of 600px or more and one column below 600px. Profile panels reuse the shared padding token. Specialized Office and organization chart layouts retain their own sizing.

## Icon palettes

Use the shared `_IconPicker.cshtml` partial with `IconPickerModel` for selectable avatar and integration icons. Common styling lives in `site.css`, and delegated interactions in `icon-picker.js` support dynamically loaded forms. The palette uses a native top-layer popover with viewport-aware positioning, so it can extend outside a modal without clipping or moving the form inputs. Maintain member avatars and integration icon IDs and labels in the `YuMes.Domain/Catalogs` folder (`TeamMemberAvatars` and `McpServerIcons`); do not introduce separate per-page lists or picker scripts.

Integration brand glyphs are locally served SVGs. Prefer original full-color artwork from [SVG Logos](https://github.com/gilbarbara/logos/tree/main/logos) ([CC0 1.0](https://github.com/gilbarbara/logos/blob/main/LICENSE.txt)); Google Docs, Google Sheets, HubSpot, Linear, Stripe and Zapier use compact [Simple Icons](https://github.com/simple-icons/simple-icons/tree/develop/icons) glyphs colored with their [catalogued brand hex values](https://github.com/simple-icons/simple-icons/blob/develop/data/simple-icons.json) ([CC0 1.0](https://github.com/simple-icons/simple-icons/blob/develop/LICENSE.md)). Preserve supplied brand colors (including genuine monochrome marks) rather than tinting brand artwork to the YuMes theme. Slack, Salesforce, Microsoft SQL Server, Microsoft Azure and Azure DevOps glyphs are from [Devicon](https://github.com/devicons/devicon/tree/master/icons) under its MIT license (included beside the assets as `DEVICON-LICENSE.txt`). Brand names and trademarks belong to their respective owners. Icons identify user-configured connections only; their inclusion does not imply integration support or affiliation. Add a stable ID and label with `IsBrandIcon: true` in `McpServerIcons` and a matching `wwwroot/images/connectors/{id}.svg` asset. Only brand IDs are selectable for new integration registration; legacy generic IDs remain valid for displaying existing integrations and compatibility with legacy import flows. The shared web model resolves a symbol in the same locally served, versioned `wwwroot/images/connectors/brands.svg` sprite for the picker, cards and profiles. Individual source SVGs remain editable. After adding or updating a brand, run `python src/YuMes.Web/Styles/generate-brand-sprite.py` from the repository root and commit the generated sprite. `--check` verifies that it is up to date. The generator namespaces internal SVG IDs and validates local references so gradients and other definitions cannot collide. Normal .NET build/publish does not require Python. No third-party image requests are made.

## Sidebar navigation

The [YuMes prototype](https://agent-crafts.github.io/YuMes-Prototype/) defines the approved sidebar group order: Workspace, Project Management, Agent Studio, Administration and Settings. Use production routes for existing pages, preserve their role visibility and active state, and represent planned destinations as disabled entries without links. The existing project selector and authenticated account footer remain live; the prototype's mock data and functionality are not part of the production layout.
