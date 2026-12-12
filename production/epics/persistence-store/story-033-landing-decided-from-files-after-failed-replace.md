# Story 033: After a failed `File.Replace` the writer decides from the files present, never from the error code

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 1)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: If `File.Replace` throws, the writer does not branch on the error code: if `save.json` is now absent and `save.tmp` exists (the "unable to move replacement" case), it runs `File.Move(save.tmp, save.json)` within the same budget; otherwise nothing has changed and the operation is retried.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: The three exception cases and `HResult`s are recorded by story 001; they are diagnostic only.

**Control Manifest Rules (this layer)**:
- Required: after a failed `File.Replace` the writer decides from the files present, never from the exception's error code.
- Required: every file operation in one write shares one retry budget.

---

## Acceptance Criteria

*From ADR-0015 D2 step 4 and Implementation Guidelines:*

- [ ] With a fake whose `Replace` throws after leaving `save.json` absent, `save.bak0` holding the old main and `save.tmp` present, the writer moves `save.tmp` to `save.json` within the same budget and succeeds; with a fake whose `Replace` throws leaving every file unchanged, the writer retries the Replace; in both cases the same decision is made whichever exception type or `HResult` the fake throws.

---

## Implementation Notes

*Derived from ADR-0015 D2 step 4:*

Run each case with at least two different exception types to show the error code is ignored. Rotation after the recovered landing is the normal rotation (story 034).

---

## Out of Scope

- Story 038: the same state found after a crash, by reconcile.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveWriteOperation.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/ReplaceFailureLandingTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: After a failed Replace the writer decides from the files present: a missing main with bak0 and tmp present is finished by Move; unchanged files cause a Replace retry; same decision for every exception type.
  Given: a fake whose Replace throws after leaving (a) save.json absent, save.bak0 = old main, save.tmp present; or (b) every file unchanged
  When: a write runs, each case repeated with IOException(HResult 0x80070020), IOException(0x80070497), UnauthorizedAccessException and a generic IOException
  Then: (a) Move(save.tmp, save.json) is called within the same retry budget and the write succeeds; (b) Replace is retried; the call log is identical across exception types for each case
  Edge cases: in (a) a blocked Move draws on the same per-write budget (no fresh budget); tmp missing after the failure fails the write

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/ReplaceFailureLandingTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`, `production/epics/persistence-store/story-029-per-write-retry-budget.md`
- Unlocks: `production/epics/persistence-store/story-040-reconcile-every-crash-row-and-idempotence.md`
