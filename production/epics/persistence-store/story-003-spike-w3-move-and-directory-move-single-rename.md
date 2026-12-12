# Story 003: Spike W3 — `File.Move` and `Directory.Move` are a single rename; a held file blocks the folder move

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3, R8)
**Requirement**: `TR-save-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: New game archives `current/` with one `Directory.Move`; rotation and promotion use `File.Move`. Both rely on a same-volume NTFS rename being a single operation, which is unverified under IL2CPP (W3).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `File.Move` and `Directory.Move` are .NET class library, not covered by the engine reference for IL2CPP.

**Control Manifest Rules (this layer)**:
- Required: New game archives by one `Directory.Move` of `current/`.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W3:*

- [ ] Under IL2CPP, `File.Move` and `Directory.Move` on one NTFS volume are a single rename: Process Monitor shows one rename operation (`SetRenameInformationFile`) for each and no copy read/write of the file or folder contents, and a second process polling during the move never sees a partial target; and `Directory.Move` fails without moving anything when another process holds a file inside the folder.

---

## Implementation Notes

*Derived from ADR-0015 D7 and W3:*

Spike: move a populated folder and a file on the persistent-data volume and observe (Process Monitor, or checking that no partial target ever exists while a second process polls). Then hold a file inside the folder from a second process and confirm the move throws and leaves the folder in place with every file. Record exception types in the shared spike record. A cross-volume move is outside this spike (saves and archive share `Saves/`).

---

## Out of Scope

- Story 050: the New game archive product code.
- Story 034: backup rotation product code.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: W3 — under IL2CPP, `File.Move` and `Directory.Move` on one NTFS volume are a single rename (Process Monitor shows one `SetRenameInformationFile` each, no content read/write), a polling second process never sees a partial target, and `Directory.Move` fails without moving anything when another process holds a file inside.
  Given: IL2CPP player; a file and a populated folder (several files, known total) under the persistent-data volume; Process Monitor capturing the player; a second process polling the target path
  When: the file and folder are moved; then the folder move is repeated while the second process holds a file inside it open
  Then: one `SetRenameInformationFile` per move and no ReadFile/WriteFile on the contents; every poll sees the target either absent or complete (all files, full sizes); the held-file move throws, the source folder still holds every file, no target exists; exception type recorded in the shared spike record
  Edge cases: empty folder; target already existing (record the exception); cross-volume move out of scope

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W3 section) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
