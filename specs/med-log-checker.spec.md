# Specification: MedLogChecker

## Objective
Compare a shift's scheduled medication doses against logged administrations and return `Missed` and `Unscheduled` issues ordered by time (`At`), then `ResidentId`.

## Public Contract
- `ScheduledDose(string ResidentId, string Medication, DateTime ScheduledAt)`
- `Administration(string ResidentId, string Medication, DateTime GivenAt, string StaffId)`
- `Issue(string Type, string ResidentId, string Medication, DateTime At)`
- `MedLogChecker.Window = TimeSpan.FromMinutes(60)`
- `MedLogChecker.Check(IEnumerable<ScheduledDose> schedule, IEnumerable<Administration> log) -> List<Issue>`

## Functional Rules
1. **Matching key**: Exact match on `ResidentId` and `Medication` (assumed normalized in v1; see edge cases).
2. **Time window**: `|ScheduledAt - GivenAt| <= 60 minutes` (inclusive).
3. **Missed**: A scheduled dose with no matching administration within the window. Reported at `ScheduledAt`.
4. **Unscheduled**: An administration with no matching scheduled dose within the window. Reported at `GivenAt`.
5. **Ordering**: Sort output ascending by `At`, then `ResidentId` (using `StringComparer.Ordinal`).

## Iterations
- **Iteration 1 (Baseline):** Many-to-many window check (an administration can satisfy multiple scheduled doses and vice versa).
- **Iteration 2 (Stretch — 1:1 matching):** One administration can cover **at most one** scheduled dose.

### Matching strategy for Iteration 2
Group by `(ResidentId, Medication)`. Sort both lists chronologically (`ScheduledAt` / `GivenAt`) and apply a greedy chronological matching: each scheduled dose matches the earliest unused administration within `±60 min`.
- Complexity: $O(N \log N)$ per group.
- Trade-off note: Closest-distance matching can differ when two doses are tightly spaced; chronological greedy is predictable, fast, and easy to audit.

## Edge Cases to Cover
- Empty schedule or empty log (or both).
- Exact boundary match: `-60 min`, `0 min`, `+60 min` (matched) vs `±61 min` (not matched).
- Multiple administrations for a single dose (stretch reports extra as `Unscheduled`).
- Same medication, different dosage string (e.g., `Lithium 300mg` vs `Lithium 600mg` must NOT match).
- Same resident, different medications at the same timestamp.
