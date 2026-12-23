---
name: backend-coding-style
description: Mandatory C# coding style and readability guidelines for agents creating, modifying, or reviewing backend code in YuMes.
---

# Backend Coding Style

## Purpose

Write clean, readable, consistent, and maintainable C# code.

Apply these guidelines while writing code, not as a separate formatting step after implementation.

## Scope

These guidelines apply to all backend C# code, including Domain, Application, Infrastructure, Web controllers and backend services, Agentic SDK, and tests.

## General Rules

- Prioritize readability over compactness.
- Follow existing architectural and naming conventions.
- Use meaningful and descriptive names.
- Avoid unnecessarily long lines.
- Prefer explicit, readable code over clever expressions.
- Do not introduce unnecessary abstractions.
- Preserve existing behavior when improving code readability.

## Code Layout

- Use four spaces for indentation.
- Use file-scoped namespaces.
- Use Allman-style braces.
- Always use braces for control-flow statements.
- Separate logical operations with blank lines.
- Avoid unnecessary whitespace and blank lines.
- Prefer a maximum line length of 120 characters.

## Constructors and Method Signatures

- Keep short signatures on a single line.
- Place each parameter on a separate line when a signature becomes long.
- Apply the same convention to primary constructors, records, methods, and interface implementations.
- Indent continuation lines consistently.

## Method Calls

- Keep simple method calls compact.
- Place arguments on separate lines when calls become long or complex.
- Avoid deeply nested expressions.
- Introduce meaningful local variables when they improve readability.

## Conditions and Control Flow

- Break complex conditions across multiple lines.
- Prefer early returns and guard clauses.
- Avoid unnecessary nesting.
- Avoid nested ternary expressions.
- Use explicit braces even for single-statement conditions.

## LINQ and Collections

- Format complex LINQ chains vertically.
- Keep each operation readable and clearly separated.
- Use meaningful lambda parameter names.
- Avoid unnecessarily complex projections.
- Load required data before loops.
- Never execute repeated database queries inside loops when batch loading is possible.

## Class Organization

Organize class members logically: constants, fields, constructors, properties, public methods, and private methods.

Preserve logical grouping where it improves readability.

## Comments

- Write self-explanatory code.
- Avoid comments that merely repeat the implementation.
- Use comments to explain non-obvious decisions, constraints, and invariants.
- Remove outdated or misleading comments.

## Agent Responsibilities

Before writing or modifying backend code, read and apply this skill alongside the relevant implementation skills.

While implementing:

- Apply these conventions directly to every new or modified code block.
- Maintain consistency throughout the affected files.
- Do not rely on automated formatters to correct poorly written code.
- Do not introduce unrelated formatting changes.

Before committing:

- Review all changed C# files.
- Verify readability, consistency, and compliance with these guidelines.
- Ensure formatting changes do not alter behavior.
- Follow the repository validation requirements in AGENTS.md.

Compliance with this skill is mandatory for all coding agents.
