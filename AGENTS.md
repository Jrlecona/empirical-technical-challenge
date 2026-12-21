# AGENTS.md — Repository Guidelines

## Role & Style
- Target stack: **.NET 8 (C#)**, standard library only for production code.
- Tests: **xUnit** in `tests/MedLogChecker.Tests`.
- Follow **Spec-Driven Development (SDD)**: always read `specs/med-log-checker.spec.md` before writing or modifying code.
- Keep code simple, readable, and idiomatic. Avoid unnecessary abstractions, design patterns, or extra NuGet packages in `src/`.

## Domain Rules
- Healthcare / residential treatment context: treat medication logs and resident notes as **PHI** (sensitive data).
- Never log resident identifiers or medications to console/telemetry in production-oriented recommendations.
- Time matching window is inclusive (`±60 minutes`).
- Preserve exact public signatures required by the challenge (`MedLogChecker.Check`, `ScheduledDose`, `Administration`, `Issue`).

## Workflow
1. Confirm understanding of the spec before coding.
2. Implement the minimal solution first.
3. Add or update unit tests covering all acceptance criteria and edge cases.
4. Explain trade-offs briefly in your final summary (time complexity, assumptions, tie-breaking).
