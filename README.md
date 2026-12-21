# Empirical Technical Challenge

This repository contains my solution for the two-part technical challenge, built using **Spec-Driven Development (SDD)**, **.NET 8**, and **AI-assisted engineering workflows (Codex)** with full traceability of prompts, decisions, and verification.

## Executive Summary

- **Part A — Live Coding (`MedLogChecker.Check`):** Implemented in C# (.NET 8, standard library only) across two clean iterations: a baseline many-to-many window check (`±60 min` inclusive), followed by a 1-to-1 greedy chronological matching stretch goal in $O(N \log N)$ time and $O(N)$ space. Verified with **25 passing xUnit tests**.
- **Part B — Blazor WebAssembly Code Review:** Documented security, privacy (PHI/HIPAA), compilation, lifecycle, and architecture findings in [`docs/02-blazor-code-review.md`](docs/02-blazor-code-review.md), including a refactored .NET 8 component that compiles with zero warnings or errors.
- **System Design — AI-Assisted Shift-Handoff Summary:** Designed an Azure-based, PHI-compliant, human-in-the-loop LLM workflow with Mermaid diagrams, audit provenance model, and quality evaluation strategy in [`docs/03-system-design.md`](docs/03-system-design.md).
- **AI Transparency & SDD:** Every prompt used with Codex and its engineering rationale is documented in [`docs/01-prompts-log.md`](docs/01-prompts-log.md), anchored by [`AGENTS.md`](AGENTS.md) and [`specs/med-log-checker.spec.md`](specs/med-log-checker.spec.md).

## Repository Structure

```text
empirical-technical-challenge/
├── AGENTS.md                          # Context and domain rules for AI coding agents
├── README.md                          # Project overview, how to run, and commit walkthrough
├── docs/
│   ├── 01-prompts-log.md              # Prompts used with Codex and engineering rationale
│   ├── 02-blazor-code-review.md       # Part B: Blazor WASM security & bug review + refactor
│   └── 03-system-design.md            # System Design: Mermaid diagrams, PHI compliance & evals
├── specs/
│   └── med-log-checker.spec.md        # SDD specification (contract, rules, edge cases, stretch)
├── src/
│   └── MedLogChecker/
│       ├── MedLogChecker.csproj       # .NET 8 console app
│       ├── MedLogChecker.cs           # Core records & matching logic (isolated for testability)
│       └── Program.cs                 # Exact starter Main() demo (Sample 1)
└── tests/
    └── MedLogChecker.Tests/
        ├── MedLogChecker.Tests.csproj # xUnit test project
        └── MedLogCheckerTests.cs      # 25 unit tests (Samples 1–3, boundaries, competition)
```

> **Note on `Program.cs`:** To keep the logic cleanly testable with xUnit while preserving 100% compatibility with the challenge starter, the records and `MedLogChecker` class were extracted into `MedLogChecker.cs`, and `Program.cs` retains the exact `Main()` method with Sample 1 data.

## How to Run & Test

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
# Run the Sample 1 demo
dotnet run --project src/MedLogChecker

# Run the full xUnit test suite (25 tests)
dotnet test
```

Expected console output for Sample 1:

```text
Missed R2 Naltrexone 50mg 09:00
Unscheduled R2 Naltrexone 50mg 11:30
Missed R1 Sertraline 50mg 20:00
```

## Commit Walkthrough

The git history intentionally reflects an incremental, spec-driven workflow:

1. `docs: add SDD spec, AGENTS.md, and initial repo structure`
2. `feat: implement baseline MedLogChecker.Check (Part A) with unit tests` *(17 passing tests)*
3. `feat: implement 1-to-1 dose matching stretch goal with edge case tests` *(25 passing tests, $O(N \log N)$)*
4. `docs: add Blazor WASM security & bug review (Part B)`
5. `docs: add shift-handoff LLM system design with Mermaid diagrams`
6. `docs: finalize README walkthrough`