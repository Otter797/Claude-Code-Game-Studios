# Story 029: One retry budget per write: attempts, delays and a single reported failure (AC 22)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R9, F4, AC 22)
**Requirement**: `TR-save-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: One retry budget per write (`replace_retry_count` x `replace_retry_delay_s`) is shared by every file operation in it; a sharing-violation `IOException` waits and retries, any other error fails the write.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Delays are requested through an injected delay function so the test records them without sleeping.

**Control Manifest Rules (this layer)**:
- Required: every file operation in one write shares one retry budget; only sharing violations are retried.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 22:*

- [ ] GIVEN a file fake that blocks the replace on the first 2 attempts, with `replace_retry_count` 3 and `replace_retry_delay_s` 0.2, WHEN a home save runs, THEN there are 3 attempts, the delays requested are [0.2, 0.2], it succeeds and no failure is reported; AND GIVEN a fake that blocks every attempt, THEN there are exactly 4 attempts, the delays total 0.6 s and one failure goes to Session & Authority; AND GIVEN a fake that blocks one backup shift twice and then the replace twice, THEN the write fails after 3 retries in total (one budget per write).

---

## Implementation Notes

*Derived from ADR-0015 D2 and GDD R9, F4:*

A write that fails any non-sharing error fails at once with no retry. The same budget model applies to the note but with its own budget per note write (story 041). Opening the lock also draws on a budget (story 044).

---

## Out of Scope

- Story 030: reading the values from the tuning set.
- Story 031: the F4 constraint CI test.
- Session & Authority's slower retries.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/RetryBudget.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/RetryBudgetTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: One retry budget per write: 2 blocked replaces then success, all blocked, and blocks split across a backup shift and the replace.
  Given: replace_retry_count 3, replace_retry_delay_s 0.2, a fake recording attempts and requested delays (no real sleeping)
  When: a home save runs with (a) Replace blocked on the first 2 attempts; (b) Replace blocked on every attempt; (c) one backup shift blocked twice then Replace blocked twice
  Then: (a) 3 attempts, delays [0.2, 0.2], success, no failure reported; (b) 4 attempts, delays sum 0.6, exactly one failure to Session & Authority; (c) the write fails after 3 retries in total with one failure reported
  Edge cases: count 0 (one attempt, no delay); block cleared on the last allowed attempt succeeds

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/RetryBudgetTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-012-persistence-assembly-isavefiles-fake.md`, `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`, `production/epics/persistence-store/story-034-rotation-only-after-successful-landing.md`
- Unlocks: `production/epics/persistence-store/story-036-failed-write-retry-with-whole-model.md`
