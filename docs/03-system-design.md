# System Design: AI-Assisted Shift-Handoff Summary

## Goals & Constraints
- **PHI Compliance:** Only services covered by our compliance agreements (e.g., Azure BAA / HIPAA) may process notes. Every access must be auditable.
- **Human-in-the-Loop:** Zero AI-generated text enters the official resident record without explicit staff approval.
- **Scale & Team:** Existing **.NET API + Blazor WASM on Azure**, small team, scaling from a few homes to ~50 homes.

## 1. Architecture & End-to-End Data Protection

All LLM calls execute exclusively on the **backend (.NET API)**—never from Blazor WASM.

```mermaid
flowchart LR
    U[Staff / Clinician<br/>Blazor WASM] -->|JWT / OIDC over TLS| API[.NET API<br/>Azure App Service]
    API -->|Private Endpoint + Managed Identity| AOAI[Azure OpenAI<br/>BAA + Zero Data Retention]
    API -->|Encrypted at rest| DB[(Azure SQL / Postgres<br/>Notes, Drafts, Records)]
    API -->|Append-only| AUDIT[(Immutable Audit Log<br/>Azure Monitor / SQL)]
```

### Key security decisions
- **Why Azure OpenAI:** Runs inside the existing Azure compliance boundary (Private Link, Managed Identity, no customer data used for model training).
- **Data minimization:** Send only the resident's shift notes for that window, stripped of unnecessary direct identifiers where possible.
- **No PHI in client logs or URLs:** Sensitive payloads stay server-side; frontend only fetches authorized drafts for the current shift.
- **Auditability:** Every note read, LLM generation request, draft edit, and approval writes an append-only event (`userId`, `residentId`, `action`, `timestamp`, `correlationId`).

## 2. Review-and-Approve Workflow & Data Model

Drafts live in a **separate lifecycle** from the official clinical record.

```mermaid
stateDiagram-v2
    [*] --> Generating
    Generating --> DraftReady: LLM succeeds
    Generating --> Failed: Timeout / API error
    DraftReady --> InReview: Staff opens draft
    InReview --> Edited: Staff modifies text
    Edited --> Approved: Staff approves
    DraftReady --> Approved: Staff approves as-is
    InReview --> Rejected: Staff discards
    Approved --> [*]
```

### What we store for audit & provenance (`ShiftSummaryDraft`)
| Column | Purpose |
| --- | --- |
| `Id`, `ResidentId`, `ShiftId` | Ownership and lookup |
| `Status` | `DraftReady`, `InReview`, `Edited`, `Approved`, `Rejected` |
| `SourceNoteIds` (JSON) | Exact notes used to generate the draft |
| `AiDraftText` | **Immutable** original text returned by the LLM |
| `FinalApprovedText` | Exact text approved by staff (null until approved) |
| `PromptVersion` / `ModelVersion` | Reproducibility when prompts or models change |
| `GeneratedAt`, `ApprovedByUserId`, `ApprovedAt` | Full human accountability |

When `Status` moves to `Approved`, the API copies `FinalApprovedText` into the official `ResidentRecord` table inside a single database transaction and logs the approval event.

## 3. Quality Evaluation (Before & After Prompt/Model Changes)

1. **Offline golden set (pre-release):** 30–50 **de-identified or synthetic** shift note sets curated by clinicians, covering normal shifts, medication incidents, and behavioral escalations.
2. **Evaluation rubric:**
   - *Faithfulness:* No fabricated events or doses (hard blocker).
   - *Completeness:* Critical events (meds, incidents, mood changes) are preserved.
   - *Tone & clarity:* Objective, concise, clinical handoff style.
3. **Deployment gate:** Run the golden set automatically when `PromptVersion` or `ModelVersion` changes; review diffs manually with a clinical lead before rolling out.
4. **Production feedback loop:** Track **edit distance** between `AiDraftText` and `FinalApprovedText`, rejection rate, and time-to-approve. Rising edits signal prompt drift or a regression.