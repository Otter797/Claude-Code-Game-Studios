# Story 013: Real `ISaveFiles` over `System.IO` on NTFS

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: `WriteFlushed` opens `FileMode.Create`, `FileAccess.Write`, `FileShare.None`, writes, `Flush(true)` and closes; `Replace` is `File.Replace`; `Move` is `File.Move`; `MoveDirectory` is `Directory.Move`; `OpenLock` opens with `FileShare.None`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Behaviour is what stories 001 to 004 recorded. If story 002 chose a `WriteThrough` or P/Invoke fallback, `WriteFlushed` uses that instead.

**Control Manifest Rules (this layer)**:
- Required: `save.tmp` is flushed with `FileStream.Flush(true)` and closed before it is landed.
- Forbidden: never write `save.json` in place.
- Required: the writer makes no engine call.

---

## Acceptance Criteria

*From ADR-0015 D2 step 3 and Key Interfaces:*

- [ ] Against a real temporary folder, `WriteFlushed` leaves the exact bytes on disk with the stream flushed and closed (the file can be replaced immediately afterwards), `Replace` and `Move` behave as the W1 and W3 spike records describe, `MoveDirectory` moves a populated folder in one call, and `OpenLock` refuses a second open with a sharing violation.

---

## Implementation Notes

*Derived from ADR-0015 D2, D7:*

Use `FileOptions.None` plus `Flush(true)`; use `FileOptions.WriteThrough` only if story 002 found `Flush(true)` insufficient. Tests use a fresh temp directory per test and clean it up. No engine API in this class.

---

## Out of Scope

- Story 044: the lock lifetime rules.
- Story 029: retries (the implementation throws; the budget wraps it).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/FileSystemSaveFiles.cs`
- `StarHaul/Assets/Tests/PlayMode/Persistence/FileSystemSaveFilesTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Against a real temp folder, WriteFlushed leaves exact bytes and a closed stream, Replace and Move match the W1/W3 records, MoveDirectory moves a populated folder in one call, and OpenLock refuses a second open.
  Given: a fresh folder under Path.GetTempPath() created in SetUp and deleted in TearDown; FileSystemSaveFiles over it
  When: WriteFlushed("save.tmp", bytes) then Replace("save.tmp","save.json","save.bak0"); Move onto a missing target; Replace with no save.json; MoveDirectory of a folder with three files; OpenLock twice
  Then: save.json bytes equal the written bytes, the old main is in save.bak0 and save.tmp is gone; Replace with no main throws the exception type recorded in W1; Move leaves source absent and target complete; the moved folder has all three files and the source folder is gone; the second OpenLock throws IOException (sharing violation)
  Edge cases: Replace immediately after WriteFlushed (no lingering handle); zero-byte write; non-ASCII file content; MoveDirectory with a file held open fails and moves nothing (per W3)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/FileSystemSaveFilesTests.cs` (real files in a temp folder) — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-012-persistence-assembly-isavefiles-fake.md`
- Unlocks: `production/epics/persistence-store/story-044-lock-second-instance-refused.md`, `production/epics/persistence-store/story-050-new-game-archive-one-directory-move.md`
