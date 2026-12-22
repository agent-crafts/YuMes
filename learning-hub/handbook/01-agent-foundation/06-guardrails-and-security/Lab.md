# Day 06 — Practice: Protect tool execution

[Theory](README.md) · [Progress tracker](../../outline.md)

**Status:** Planned — not implemented or verified

## Summary

Protect tool execution against untrusted instructions and unauthorized operations.

## Business story

Illustrative business scenario: A repository file contains instructions telling an agent to ignore its permissions and modify protected resources.

## Purpose of the day

Protect tool execution against untrusted instructions and unauthorized operations. The goal is to make engineering decisions easier to explain and verify.

## Business problem

Prevent unauthorized operations and prompt injection.

## Implementation and investigation steps

1. Define threat model and least privilege.
2. Test malicious repository content and denied actions.

## Acceptance criteria

- Untrusted content cannot grant permissions.
- Denial enforced before execution.

## Verification and evidence

Pending. Record approved issue, affected files, runnable commands, observed results, negative tests and limitations when this lab is performed. Do not treat this plan as an implementation record.
