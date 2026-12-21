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

---

## Prompt 2 — Stretch Goal: 1-to-1 Greedy Chronological Matching (Iteration 2)

**Context / Prerequisites:** Baseline (Iteration 1) committed with 17 passing tests.

### Prompt
> Read `AGENTS.md` and `specs/med-log-checker.spec.md`.
>
> Now implement **Iteration 2 (Stretch: 1-to-1 matching)** of `MedLogChecker.Check`:
> - One administration can cover **at most one** scheduled dose (and vice versa).
> - Group by `(ResidentId, Medication)`, sort chronologically by `ScheduledAt` / `GivenAt`, and apply greedy chronological matching within ±60 minutes inclusive.
> - Keep the exact public signatures and ordering (`At`, then ordinal `ResidentId`).
>
> Update `tests/MedLogChecker.Tests/MedLogCheckerTests.cs` without breaking existing Iteration 1 tests, and add tests for:
> - Sample 3 (R4 Buprenorphine 8mg scheduled 08:00, given 08:00 and 08:10 -> `Unscheduled` at 08:10)
> - Two close scheduled doses covered by a single administration (verify only one dose is matched)
> - Multiple administrations competing for one dose at the boundary (±60 min)
>
> Run `dotnet test` and `dotnet run --project src/MedLogChecker`, then summarize the matching strategy, time complexity, and trade-offs.

### Why (Engineering Rationale)
- **Clean evolution:** Implementing the 1-to-1 stretch goal in a separate commit proves how the codebase evolves cleanly without breaking public contracts or unrelated tests.
- **Explicit algorithm & trade-offs:** Specifying grouped chronological greedy matching yields predictable, auditable behavior in `O(N log N)` time and `O(N)` space while transparently documenting the trade-off versus closest-distance matching.

### Outcome & Verification
- Files updated: `src/MedLogChecker/MedLogChecker.cs` (+39/-12), `tests/MedLogChecker.Tests/MedLogCheckerTests.cs` (+102/-1).
- `dotnet test`: **25 passed** (added Sample 3, duplicate, and competition tests; updated only the two baseline expectations that relied on many-to-many matching).
- `dotnet run --project src/MedLogChecker`: Sample 1 output remains exact.
- **Complexity & behavior:** `O(N log N)` time, `O(N)` space; favors chronology over closest distance and preserves input order on equal timestamps.

---

## Prompt 3 — Blazor WebAssembly Security & Code Review (Part B)

**Context / Prerequisites:** Part A (Baseline + Stretch) committed with 25 passing tests.

### Prompt
> Read `AGENTS.md`.
>
> Create `docs/02-blazor-code-review.md` reviewing the Part B Blazor WebAssembly component (`@page "/residents/{ResidentId}/med-alerts"`).
> Categorize every issue into:
> 1. Critical Security & Privacy (exposed API key in WASM client, PHI logged to browser console)
> 2. Compilation & Runtime Bugs (`@onclick="Acknowledge(issue)"` invoking during render, null-forgiving `issues!`)
> 3. Lifecycle & HTTP Best Practices (`async void OnInitialized`, mutating shared `Http.DefaultRequestHeaders`, `OnParametersSetAsync`, `Uri.EscapeDataString`, error handling)
> 4. Architecture & UX (client-only `Acknowledge` without backend persistence or audit log, missing error/empty states)
>
> Include a brief "Why it matters" explanation and concrete corrected code snippets for each category, plus a clean refactored version of the component at the end.

### Why (Engineering Rationale)
- **Complete context:** Since the Part B snippet is not part of the repository, embedding it directly in the prompt ensures accurate, grounded analysis.
- **Security-first framing:** Treating client-side credentials and browser console PHI logs as critical defects reflects healthcare/compliance standards (HIPAA/PHI).
- **Verified refactor:** Producing a refactored `.NET 8` Razor component with zero warnings/errors confirms that the proposed fixes are practical and idiomatic, not just theoretical.

### Outcome & Verification
- File created: `docs/02-blazor-code-review.md` (+311 lines)[span_1](start_span)[span_1](end_span).
- All four issue categories documented with "Why it matters" explanations, targeted fixes, and a complete refactored component covering cancellation, idempotent backend acknowledgement contracts, and accessible UI states.
- The refactored Razor example compiled under .NET 8 with **zero warnings or errors**[span_2](start_span)[span_2](end_span).
