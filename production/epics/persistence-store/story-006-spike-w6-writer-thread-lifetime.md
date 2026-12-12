# Story 006: Spike W6 — a background writer thread runs under IL2CPP, never holds the process open, and is joined on Play Mode exit

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: One dedicated `System.Threading.Thread` with `IsBackground = true`, owned by the store, with no static state; joined (or abandoned within its bound) on Play Mode exit.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Threading and Play Mode exit behaviour are not covered by the engine reference. ADR-0003 Verification 3 is the same check.

**Control Manifest Rules (this layer)**:
- Required: one writer, a dedicated `Thread` with `IsBackground = true`.
- Forbidden: never run save work on pooled tasks (`Task.Run`, `ThreadPool`).
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W6 (and ADR-0003 Verification 3):*

- [ ] A dedicated `System.Threading.Thread` with `IsBackground = true` runs under IL2CPP and, while it is blocked (sleeping or waiting), the player process exits within 3 s of `Application.Quit()` (3 s is `quit_drain_timeout_s`'s default); and on `EditorApplication.playModeStateChanged` to `ExitingPlayMode` with domain reload off the thread is joined (or abandoned) within the same 3 s bound, leaving 0 threads named `StarHaul.SaveWriter` alive in the next Play Mode.

---

## Implementation Notes

*Derived from ADR-0015 D6, D8 and W6:*

Spike: start a thread that loops and sleeps; call `Application.Quit()` in the player and confirm the process exits; in the editor with domain reload skipped, stop the thread on `ExitingPlayMode`, re-enter Play Mode and count live threads (name the thread so it can be counted). Also confirm the thread makes no engine call. Record results in the shared spike record.


Bounds (2026-12-12 revision): the join bound is ADR-0015 D8's `quit_drain_timeout_s` (Session & Authority, default 3 s, range 1 to 10 s, `session-and-authority.md` Tuning Knobs); the editor join "blocks for at most `quit_drain_timeout_s`" and the player "proceeds" when the drain runs out and the background thread dies with the process. The spike blocks its thread on purpose so the exit time measures the background flag, not a thread that happened to finish. Thread name (2026-12-12): no ADR or GDD names the writer thread. Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc. The name is `StarHaul.SaveWriter`, set when the thread is created, so it can be counted by name.
---

## Out of Scope

- Story 021: the product writer thread.
- Story 048: the product join bound.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: W6 — a background `Thread` (`IsBackground = true`) runs under IL2CPP and, while blocked, the player exits within 3 s of `Application.Quit()`; in the editor with domain reload off, on `ExitingPlayMode` it is joined or abandoned within 3 s, leaving 0 threads named `StarHaul.SaveWriter` alive in the next Play Mode.
  Given: spike thread named `StarHaul.SaveWriter` (provisional name), `IsBackground = true`, blocked in a sleep/wait, making no engine call; bound 3 s (`quit_drain_timeout_s` default)
  When: player: `Application.Quit()` called, external timer measures until the process exits; editor: exit Play Mode, join with 3 s bound, re-enter Play Mode and count threads by name
  Then: player process exits <= 3 s after Quit; editor join returns <= 3 s; 0 `StarHaul.SaveWriter` threads alive in the next Play Mode; results in the shared spike record
  Edge cases: thread blocked for longer than the bound (abandon path still exits); several enter/exit cycles never accumulate threads

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W6 section) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
