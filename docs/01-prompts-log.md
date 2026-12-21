# AI Prompts & Engineering Rationale Log

This document tracks the prompts given to the AI coding agent (Codex), the rationale behind each step, and the verification performed. It demonstrates an intentional, spec-driven, and auditable AI-assisted workflow.

---

## Prompt 1 — Scaffolding & Baseline Implementation (Iteration 1)

**Context / Prerequisites:** `AGENTS.md` and `specs/med-log-checker.spec.md` were already in place before running this prompt.

### Prompt
> Read `AGENTS.md` and `specs/med-log-checker.spec.md`.
>
> Scaffold a .NET 8 console app in `src/MedLogChecker` and an xUnit test project in `tests/MedLogChecker.Tests` (with a project reference to `src/MedLogChecker`).
>
> Split the starter code cleanly into two files inside `src/MedLogChecker`:
> 1. `MedLogChecker.cs`: containing `ScheduledDose`, `Administration`, `Issue`, and `MedLogChecker` (with `Window` and `Check`).
> 2. `Program.cs`: containing `Program` with the exact `Main()` sample data from the challenge prompt so running `dotnet run --project src/MedLogChecker` executes Sample 1.
>
> Implement **Iteration 1 (Baseline)** of `MedLogChecker.Check` (many-to-many window check within ±60 minutes inclusive, ordered by `At`, then `ResidentId`).
> Add xUnit tests in `tests/MedLogChecker.Tests/MedLogCheckerTests.cs` for:
> - Sample 1 (data from `Main`)
> - Sample 2 (`Lithium 300mg` vs `Lithium 600mg`)
> - Empty schedule / empty log / both empty
> - Exact boundaries: `-60 min`, `0 min`, `+60 min` (matched) and `±61 min` (unmatched)
>
> Run `dotnet test` and `dotnet run --project src/MedLogChecker`, then briefly summarize your changes and any assumptions.

### Why (Engineering Rationale)
- **Spec-first anchoring:** Pointing Codex directly to `AGENTS.md` and `specs/med-log-checker.spec.md` reduces ambiguity and enforces repository conventions (.NET 8, standard library only, exact public contracts).
- **Testability without breaking the starter:** Separating `MedLogChecker.cs` from `Program.cs` lets xUnit test the domain logic cleanly while preserving the exact `Main()` demo requested in the prompt.
- **Incremental delivery (Baseline before Stretch):** Delivering a simple, verified many-to-many baseline first makes the commit history easy to review and provides a safe regression net before introducing the 1-to-1 matching logic.

### Outcome & Verification
- Files created/updated: `src/MedLogChecker/MedLogChecker.cs`, `src/MedLogChecker/Program.cs`, `tests/MedLogChecker.Tests/MedLogCheckerTests.cs` (removed unused `UnitTest1.cs`).
- `dotnet test`: **17 passed**.
- `dotnet run --project src/MedLogChecker`: produced the three expected Sample 1 issues.
- **Baseline complexity:** `O(S×L + I log I)` (with normalized strings and comparable timestamps; sorts by `At`, then ordinal `ResidentId`, preserving insertion order on full ties).
