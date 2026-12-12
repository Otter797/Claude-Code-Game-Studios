# Story 050: New game archives `current/` with one `Directory.Move` and starts from an empty `current/` (AC 18)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R8, AC 18)
**Requirement**: `TR-save-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: New game archives `current/` with one `Directory.Move(current, archive/<yyyy-MM-dd_HH-mm-ss>)` (same volume, a single rename), then creates an empty `current/`. The writer is idle and holds no handle inside `current/`; the lock sits outside `current/`. The Refused: unreadable screen's "Start a new game" uses the same move with the lock already held.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Rename behaviour per story 003. The confirmation dialog and the archived notice are Menus & Settings (UI) and `save-and-load`.

**Control Manifest Rules (this layer)**:
- Required: New game archives by one `Directory.Move` of `current/`.
- Required: the lock lives outside `current/`.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 18:*

- [ ] GIVEN a save with a home and stats, a recovered copy and a pre-migration copy, WHEN New game is confirmed, THEN an archive folder holds the main save, its backups, note and both copies, `current/` is empty and the lock file is untouched, the game starts as New with empty stats, and nothing from the old save is in the new model.

---

## Implementation Notes

*Derived from ADR-0015 D1 and D7:*

Use the real file system in a temp root (story 013). "Starts as New with empty stats" is the load after the move finding nothing (story 043's "none" result); the New profile itself is `save-and-load`. A crash after the move and before the new `current/` exists starts as New, which is what was asked.

---

## Out of Scope

- Story 051: the move failing.
- Story 052: two archives in one second.
- Story 053: the new profileSeed.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveArchive.cs`
- `StarHaul/Assets/Tests/PlayMode/Persistence/NewGameArchiveTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: New game moves current/ to an archive folder in one Directory.Move holding main, backups, note and both copies; current/ is empty, the lock untouched, the game starts New with empty stats and nothing from the old save.
  Given: a real temp save folder with save.json (home + stats), bak1..bak3, playtime.json, a recovered copy and a pre-migration copy, the store open and save.lock held
  When: New game is confirmed
  Then: exactly one MoveDirectory/Directory.Move of current/ occurred; archive/<timestamp>/ contains all seven files byte-identical; current/ exists and is empty; save.lock still held at the same path; the load result is New with empty stats and no id from the old save in the model
  Edge cases: archive/ absent beforehand (created); save with no backups

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/NewGameArchiveTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-003-spike-w3-move-and-directory-move-single-rename.md`, `production/epics/persistence-store/story-013-isavefiles-ntfs-implementation.md`, `production/epics/persistence-store/story-046-store-opens-only-by-load-and-wait.md`
- Unlocks: `production/epics/persistence-store/story-051-new-game-blocked-leaves-save-untouched.md`, `production/epics/persistence-store/story-052-new-game-twice-same-second.md`, `production/epics/persistence-store/story-053-new-game-draws-new-profile-seed.md`
