# Story 051: A New game blocked by a held file changes nothing and leaves no partial archive (AC 19)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R8, Edge Cases: Starting over, AC 19)
**Requirement**: `TR-save-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: If the move fails (a scanner holds a file) nothing has changed: it is retried within R9's budget, then reported as Save & Load's "new game could not be started". There is no half-archived state at all.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `Directory.Move` fails without moving anything when another process holds a file inside the folder (story 003).

**Control Manifest Rules (this layer)**:
- Required: New game archives by one `Directory.Move`; every file operation shares one retry budget.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 19:*

- [ ] GIVEN a file in the save folder held open by another program, WHEN New game is confirmed, THEN the old save is untouched, the player is told the new game could not start (the store reports the failure after the retry budget), and no partial archive is left.

---

## Implementation Notes

*Derived from ADR-0015 D7 and GDD Edge Cases (Starting over):*

Hold a file inside `current/` with a second handle in the test. Check there is no `archive/` entry afterwards and every old file is intact and readable. The message text is Menus & Settings'.

---

## Out of Scope

- The "could not start" screen text (UI).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveArchive.cs`
- `StarHaul/Assets/Tests/PlayMode/Persistence/NewGameBlockedTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A New game blocked by a held file leaves the old save untouched, the store reports the failure after the retry budget, and no partial archive is left.
  Given: a real temp save folder with a full save; a FileStream opened on save.json with FileShare.None held by the test (standing in for another program)
  When: New game is confirmed
  Then: every file in current/ is byte-identical to before; the store reports a new-game failure after replace_retry_count retries (attempt count recorded via the delay seam); no archive/<timestamp>/ folder exists or it is absent/empty
  Edge cases: hold released within the budget lets the archive succeed; held file is a backup rather than the main

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/NewGameBlockedTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-029-per-write-retry-budget.md`, `production/epics/persistence-store/story-050-new-game-archive-one-directory-move.md`
- Unlocks: None
