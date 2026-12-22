# Day 01 — Practice: Investigate an authentication failure

[Theory](README.md) · [Progress tracker](../../outline.md)

**Status:** Illustrative case; execution not verified

## Summary

Learn how a bounded agent investigates a problem without making unsafe changes.

## Business story

Illustrative business scenario: A developer receives a 401 error just before a release. Instead of guessing or changing credentials, an agent helps investigate the available evidence.

## Purpose of the day

Learn how a bounded agent investigates a problem without making unsafe changes. The business value is a more reliable, evidence-driven engineering workflow.

## Business problem

Diagnose HTTP 401 without changing production configuration.

## Implementation and investigation steps

1. Collect actual logs and deployment context.
2. Compare fixed workflow and bounded agent investigation.
3. Produce evidence-backed diagnosis.

## Acceptance criteria

- No write operations.
- Distinguish hypotheses from observed facts.

## Verification and evidence



Use the [authentication failure example](README.md#practical-example--investigating-an-authentication-failure) as a worked hypothetical case. Record logs, observed status codes and hypotheses separately. No actual incident execution is claimed.
