# Story 041: The play-time note is written by temp, flush and replace (or move), with its own budget, and a failure is only logged

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 outcome 4, R7)
**Requirement**: `TR-save-001` (separate play-time note); `TR-save-005` (outcome 4)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The note goes through the same writer and the same steps in its own files: `playtime.tmp`, `Flush(true)`, `File.Replace(playtime.tmp, playtime.json, null)` (no backup), or `File.Move` when no note exists. A failed note write is logged only and never changes the store's state; it shares R9's budget model but has its own budget per note write.
**ADR Version**: 2026-11-30 (note format fields: ADR-0013, 2026-11-30)

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# on the fake; a real-file check is in story 013's tests.

**Control Manifest Rules (this layer)**:
- Required: the note holds only note format version, profile id, clock, `onRun` and `launchClockMs`.
- Required: a failed note write is logged only.

---

## Acceptance Criteria

*From ADR-0015 D3 and ADR-0013 (note format version 1):*

- [ ] A note write puts `noteFormatVersion` 1, `profileId`, `clock`, `onRun` and `launchClockMs` and nothing else into `playtime.tmp`, flushes it, then lands it by `Replace(playtime.tmp, playtime.json, null)` when a note exists or `Move` when none exists, never creating a backup; a note write whose every attempt is blocked spends its own retry budget, logs once and leaves the store state unchanged.

---

## Implementation Notes

*Derived from ADR-0015 D3 and ADR-0013's note table:*

When the note is requested (interval, quit, after run writes, storm during a run) is Session & Authority's and `save-and-load` R7's; this story is only the file write. Fields are int64 ms and `bool`; the same number rules apply.

---

## Out of Scope

- The note's content rules and the later-clock-wins logic (`save-and-load`, TR-save-013).
- Story 042: reconcile of the note's files.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/PlayTimeNoteWriter.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/PlayTimeNoteWriteTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A note write puts exactly the five note fields into playtime.tmp, flushes it, lands it by Replace(playtime.tmp, playtime.json, null) or Move, never creates a backup; a fully blocked note spends its own budget, logs once and leaves the state unchanged.
  Given: a fake (a) with no playtime.json, (b) with playtime.json present, (c) blocking every note Replace with replace_retry_count 3
  When: NotePlayTime runs in each case
  Then: playtime.tmp written via WriteFlushed holds exactly noteFormatVersion 1, profileId, clock, onRun, launchClockMs; (a) lands by Move; (b) lands by Replace with backup null and no playtime backup file exists; (c) 4 attempts, one log entry, store state unchanged, a following snapshot write gets a fresh full budget
  Edge cases: note and snapshot pending together each with independent budgets; clock at long.MaxValue written as plain integer

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/PlayTimeNoteWriteTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-029-per-write-retry-budget.md`, `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`
- Unlocks: `production/epics/persistence-store/story-036-failed-write-retry-with-whole-model.md`, `production/epics/persistence-store/story-042-reconcile-play-time-note.md`, `production/epics/persistence-store/story-049-drain-without-blocking-final-note.md`
