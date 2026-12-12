# Story 005: Spike W5 — `persistentDataPath` is the same in editor and player, writable without admin, and works with a non-ASCII user name

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Saves live under `Application.persistentDataPath + "/Saves"`, read once on the main thread at store open; on Windows that is `LocalLow\TameOtter\StarHaul\Saves`, per-user and shared by editor and player.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `Application.persistentDataPath` on an IL2CPP Windows player is not covered by the engine reference; non-ASCII user-name behaviour is unverified.

**Control Manifest Rules (this layer)**:
- Required: save root is `Application.persistentDataPath + "/Saves"`, read once on the main thread at store open.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W5:*

- [ ] `Application.persistentDataPath` in an IL2CPP Windows player equals the editor's, is writable without administrator rights, and works under a Windows user name with non-ASCII characters (a file is created, flushed, replaced and read back there).

---

## Implementation Notes

*Derived from ADR-0015 D1 and W5:*

Spike: print the path from editor and player and compare. Run the player as a standard (non-admin) user. Create a second Windows user whose name has non-ASCII characters, run the spike's write/replace/read sequence there, and record the result. `companyName` is already `TameOtter` (designer, 2026-11-30); a `DefaultCompany` path in the output means the project setting was not applied.

---

## Out of Scope

- Story 011: the committed name constants and their EditMode test.
- Story 028: capturing the path on the main thread in product code.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Application.persistentDataPath in an IL2CPP Windows player equals the editor's, is writable without admin rights, and works under a non-ASCII Windows user name.
  Given: an IL2CPP Windows player and the editor with the committed companyName/productName; a standard (non-admin) Windows account; a second account whose name contains non-ASCII characters (e.g. "Zoë_Ünal")
  When: each prints persistentDataPath, and the player under each account creates a file there, flushes it, replaces it with File.Replace and reads it back
  Then: the editor and player paths are identical strings; every step succeeds without elevation; the bytes read back equal the bytes written under the non-ASCII account; both paths and results are recorded in W5
  Edge cases: folder absent on first run (created without admin); path containing spaces; UAC prompt appearing counts as a failure

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W5 section, with both paths and the non-ASCII user result) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
