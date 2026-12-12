# Story 004: Spike W4 — a `FileShare.None` lock refuses a second process, dies with its process, and is released on Play Mode exit

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The lock is `Saves/save.lock`, opened `FileShare.None`, held from `LoadAndWait` until the store closes; the OS releases it when the process dies; in the editor the store closes it on Play Mode exit.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `FileShare.None` semantics and release-on-kill under IL2CPP, and release on Play Mode exit with domain reload off, are unverified.

**Control Manifest Rules (this layer)**:
- Required: the lock is `Saves/save.lock` outside `current/`; a second hosting process is refused.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W4:*

- [ ] A `FileStream` opened with `FileShare.None` on `save.lock` refuses a second process (sharing-violation `IOException`), is released by the OS when the holding process is killed, and is released in the editor when Play Mode exits with domain reload off.

---

## Implementation Notes

*Derived from ADR-0015 D7, D8 and W4:*

Spike with two player processes (or player plus editor, which share the folder) and an editor script that opens the lock, exits Play Mode, and re-enters. The editor case needs Enter Play Mode Options with the domain reload skipped, as the project runs. Record the observed exception type and message in the shared spike record.

---

## Out of Scope

- Stories 044, 045, 047: the product lock code and its tests.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A FileStream opened with FileShare.None on save.lock refuses a second process, is released when the holder is killed, and is released in the editor on Play Mode exit with domain reload off.
  Given: process A (IL2CPP player) holding save.lock open with FileShare.None in a temp save folder
  When: process B opens the same save.lock; then A is killed (taskkill /F); then B opens again; separately, the editor enters Play Mode (domain reload off), opens the lock, exits Play Mode, and a second process opens the lock
  Then: B's first open throws IOException with the sharing-violation HResult (recorded); after the kill B's open succeeds; after Play Mode exit the second process's open succeeds
  Edge cases: save.lock present on disk but not held (opens normally); A exiting normally (released); lock file deleted while held (recorded)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W4 section) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
