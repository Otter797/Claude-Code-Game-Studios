# Story 001: Spike W1 — `File.Replace` swaps in one call on NTFS under IL2CPP and Mono

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-005`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: A save lands by `File.Replace(save.tmp, save.json, save.bak0)` (or `File.Move` when no main exists), and a state-based reconcile repairs every crash point. The Replace behaviour on NTFS under IL2CPP is unverified (spike item W1) and must be confirmed before the first save story.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `File.Replace` is .NET class library, not covered by `docs/engine-reference/unity/` for IL2CPP on 6000.3.29f1. Run in an IL2CPP release player on the reference machine (ADR-0007) and in the Mono editor.

**Control Manifest Rules (this layer)**:
- Required: W1–W9 pass before the first save story (ADR-0015 Status).
- Required: landing a save is `File.Replace(tmp, main, bak0)`, or `File.Move(tmp, main)` when no main exists.
- Forbidden: never write `save.json` in place.

---

## Acceptance Criteria

*From ADR-0015 Engine Compatibility, Verification Required item W1 (this epic has no GDD of its own):*

- [ ] On NTFS, under IL2CPP and under Mono, `File.Replace(tmp, main, bak0)` swaps in one call, leaves the old main as `bak0`, and throws (rather than succeeding) when `main` does not exist; the exception types and `HResult`s for "destination missing" and "file in use" are recorded in the spike record; the "unable to move replacement" state is either reproduced and its exception type and `HResult` recorded, or recorded as not reproduced, with the attempt described (what was tried, how many times, and the outcome).

---

## Implementation Notes

*Derived from ADR-0015 D2 and Verification Required (W1):*

Throwaway spike code in the Spikes folder, not product code. Build an IL2CPP release player (managed stripping `Minimal`, the project's setting) and also run it in the editor. Provoke each of the three failure modes on purpose (no destination; another handle open on the destination; the "unable to move replacement" state if it can be reproduced) and record exception type and `HResult` for each. The writer will not branch on error codes (D2 step 4 decides from the files present), so the record is for diagnosis, not logic. Report the result in the shared spike record `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md` (one section per W item).


Why the third mode may be "not reproduced" (2026-12-12 revision): the "unable to move replacement" state needs a failure between `File.Replace`'s two internal moves and may not be provokable on demand. The writer does not branch on it either way (ADR-0015 D2 step 4 decides from the files present), so a described failed attempt is a valid record, and reconcile's handling of that file state is tested separately on the fake (stories 033 and 040).
---

## Out of Scope

- Story 002: `Flush(true)` reaching `FlushFileBuffers`.
- Story 003: `File.Move` / `Directory.Move` rename behaviour.
- Story 033: the product code that decides from the files present after a failed Replace.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code, not shipped)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: W1 — on NTFS under IL2CPP and Mono, `File.Replace(tmp, main, bak0)` swaps in one call, leaves the old main as `bak0`, throws when `main` is missing; exception types and `HResult`s for "destination missing" and "file in use" recorded; "unable to move replacement" reproduced and recorded, or recorded as not reproduced with the attempt described.
  Given: spike code in the Spikes folder; an IL2CPP release player (stripping Minimal) and the editor (Mono); files `tmp` and `main` with distinct contents on an NTFS volume
  When: (1) Replace with both present; (2) Replace with `main` missing; (3) Replace while another handle holds `main`; (4) attempt the "unable to move replacement" state
  Then: (1) `main` has the tmp contents, `bak0` has the old main contents, `tmp` gone; (2) throws, type and HResult recorded, no file changed; (3) throws, type and HResult recorded; (4) type and HResult, or "not reproduced" with what was tried, how many times and the outcome; all in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md` per runtime
  Edge cases: `bak0` already existing before the call; results differing between IL2CPP and Mono recorded separately

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: a documented spike record `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md` (W1 section, IL2CPP and Mono, exception types and `HResult`s) in place of an automated test.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md` (and through it every later story)
