# Handbook authoring instructions

These instructions apply to all files under learning-hub/handbook and supplement the repository root AGENTS.md.

## Audience and purpose

Write an English professional reference for engineers, architects, technical leads and Forward Deployed Engineers (FDEs). Teach how to design, implement, verify and govern agentic systems using C#, .NET, Microsoft Agent Framework and Microsoft.Extensions.AI. YuMes is the recurring practical business case, not the only applicable architecture.

## Roadmap alignment

Organize learning topics under the nine disciplines aligned with [ROADMAP.md](../../ROADMAP.md). Track learning competency independently of product status. Use Understand, Design, Implement, Validate and Demonstrate as the learning method. Preserve existing lesson identifiers, assessments and evidence during incremental migration. Planned topics are not completed lessons.

## Chapter structure

- Give each discipline topic a concise title and descriptive subtitle that communicates its learning scope. Keep folder names and stable lesson identifiers independent of display wording.

- Explain the business problem and why the concept matters.
- Provide the English term and precise definition, then explain internals, responsibilities, boundaries and execution flow.
- Include diagrams, comparison tables, relevant C# or protocol examples, alternatives and trade-offs where useful.
- Cover security, reliability, failure modes and verification as appropriate.
- Use realistic scenario-based architecture reviews with constraints, competing approaches, a recommended decision, reasoning and verification evidence. Prefer applied judgment over direct definition questions. Use original learning scenarios.
- Distinguish implemented and verified behavior from illustrative code, hypothetical scenarios and proposed architecture. Formal assessments remain separate; record scores in outline.md.

## GitHub Markdown formatting

Use actual SVG callout cards embedded as Markdown images, not native GitHub alerts. Store cards in the corresponding day folder under images/callouts/. Use a solid pale background, rounded border, accent stripe, clear severity label, bold heading and readable wrapped body text. Use red for CAUTION/DANGER, amber for WARNING, purple for IMPORTANT, blue for NOTE and green for TIP. Include the full message in image alt text and SVG title/description for accessibility; keep the text editable in the SVG source. Use CAUTION for critical security or irreversible risks, WARNING for operational hazards, IMPORTANT for essential principles, NOTE for clarifications and TIP for best practices. Do not rely on custom HTML/CSS or renderer-specific alerts. Check wrapping and contrast when rendering; avoid overuse. Use consistent heading levels, fenced code with language identifiers, blank lines between logical code blocks, descriptive links and accessible SVG diagrams. Keep assets inside the corresponding zero-padded lesson folder. During the incremental discipline migration, use the existing outline paths: Days 01–02 live under `01-agent-foundation/` as `01-agentic-ai-fundamentals/` and `02-agentic-ai-architecture/`; Days 03–21 retain their `dayNN-topic/` folders. Keep day numbers and existing public lesson identifiers stable when relocating content.

## Progress and verification

Update outline.md after every completed lesson, practical lab, assessment or verified milestone. Track theory, implementation, verification and assessment independently. Do not mark planned content complete. Verify relative links, table of contents anchors and diagrams when possible; report unverified results. Consult official versioned documentation for technical claims. Keep credentials out of examples and repository files. Do not merge before successful CI and explicit owner authorization.

## Daily practice chapters

Every day must contain Lab.md, separate from README.md theory. Include business problem, issue or case context, requirements, architecture decisions, implementation steps, relevant code and commands, acceptance criteria, failure scenarios, verification evidence and limitations. Link actual repository files and issues. Use the same SVG callout standard. Mark future labs as planned; never invent issue IDs, implementation or results. Keep the outline synchronized with practice status.

### Story-first lab introductions

Begin every Lab.md with Summary, Business story, and Purpose of the day, before technical requirements or code. Use short, plain English paragraphs. Introduce a person or team, a concrete problem, why it matters to the business, and the capability the learner will build or investigate. Explain the need before introducing framework terminology. Clearly label illustrative scenarios and distinguish planned work from actual project evidence. Avoid repeating the same wording across sections; keep introductions approachable and concise.

### Story-driven theory chapters

Every daily README.md and Lab.md must open with Summary, Business Story, and Purpose of the Day. Introduce the business need before terminology. Carry a concrete scenario through the chapter, using natural transitions that explain why the next section follows from the previous one. Teach the reader to reason rather than memorize: motivate each concept, define it precisely, explain how it works, show an example, discuss trade-offs and connect it to the next concept. Use short readable paragraphs, meaningful diagrams, selective SVG alerts and worked scenarios; avoid repetitive definitions, filler and abrupt topic changes. Preserve technical depth and verified evidence. Close with a natural link to the corresponding Lab.md. Planned chapters must remain explicitly marked as planned.

### Daily assessments

Each day must include assessment.md with original business scenarios and questions requiring architectural decisions, trade-offs, failure analysis and verification. Keep questions separate from theory and labs. Track Lab and Daily Assessment independently in outline.md using checkboxes without daily scores. Historical completion does not imply that newly authored questions have been answered.

### Scenario-based assessment format

Use original English scenario questions with single-choice and multiple-select options, explicit selection counts, realistic constraints and plausible distractors. Test decisions rather than definitions. Vary correct option positions. Place answers at the end of assessment.md in a collapsed details section, separate from the questions. Verify alignment with the lesson objectives before expanding each assessment.

Render every assessment option as a separate Markdown bullet with a bold letter (for example, `- **A.** Option text`). Never use consecutive plain-text lettered lines, which GitHub Markdown can collapse into one paragraph.

Each daily assessment must contain at least ten distinct scenario-based questions. Include single-choice and multiple-select items, vary answer positions, and use separate Markdown bullets for options. Review distractors for plausibility and align provisional questions with the completed lesson before use.

Every daily assessment must end with a Correct Answers and Explanations section inside a GitHub Markdown details/summary block. Include question number, correct option letters, and rationale; verify keys against the final option ordering.

### Assessment quality gate

Target intermediate-to-advanced application, analysis and architectural decisions. Give each question a realistic business situation, explicit constraints and a precise decision. Use plausible, distinct, parallel alternatives rather than obviously unsafe or unrelated choices. Explain why the keyed option meets all constraints and why each alternative does not. Independently review every item for ambiguity and answer-key correctness; map it to the lesson objectives. Treat unfinished-day assessments as provisional until reviewed.
