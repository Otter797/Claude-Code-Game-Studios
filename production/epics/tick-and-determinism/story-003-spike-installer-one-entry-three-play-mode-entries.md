# Story 003: Spike — remove-then-insert leaves exactly one StarHaulFrame entry after three Play Mode entries

> **Epic**: Tick & Determinism
> **Status**: Complete — satisfied by the S1-bis spike, 2026-11-30 (ADR-0005 Verification 1–3 PASS; evidence `docs/architecture/spikes/2026-11-30-engine-spikes.md`, section S1-bis). The production installer's own tests come in later stories.
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md`
**Requirement**: `TR-session-007` (fixed tick entered through one PlayerLoop entry; R6)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives
**ADR Decision Summary**: `PlayerLoopInstaller` removes every existing `StarHaulFrame` entry from every phase before inserting one, resets its statics at `SubsystemRegistration`, and in the editor removes the entry on `ExitingPlayMode`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 3. S1's caveat: with domain reload off a custom loop entry survives into the next Play Mode entry. The 2026-11-30 run found 1 entry after each of three entries and 0 in Edit Mode only when the `ExitingPlayMode` hook was on; removing from `EditorApplication.playModeStateChanged` works from a runtime assembly under `#if UNITY_EDITOR`; a stale entry was not called in Edit Mode.

**Control Manifest Rules (this layer)**:
- Required: `PlayerLoopInstaller` resets statics at `SubsystemRegistration`; at `BeforeSceneLoad` removes every existing `StarHaulFrame` entry from every phase, inserts one, checks `NetworkEarlyUpdate` is present; removes on `ExitingPlayMode` in the editor — ADR-0005 D1
- Forbidden: a second custom PlayerLoop entry — ADR-0005, ADR-0014 D1
- Required: every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` (domain reload is off) — ADR-0004, ADR-0005 D1

---

## Acceptance Criteria

*Spike exit criterion (no GDD AC of its own; from the epic Overview and ADR-0005 Verification Required 3, nothing invented beyond them):*

- [ ] After three consecutive Play Mode entries with domain reload off, the current player loop holds exactly one `StarHaulFrame` entry, and holds none in Edit Mode after exiting Play Mode; the result is written to a dated spike record under `docs/architecture/spikes/` stating PASS, PARTIAL or FAIL.

---

## Implementation Notes

*Derived from ADR-0005 D1 and the 2026-11-30 spike record:*

Re-run `Spikes/Tests/EditMode/S1bisTests.cs` (three entries via `EnterPlayMode(false)`; entries 1 and 2 without the exit hook, 3 with it). Throwaway code; the production `PlayerLoopInstaller` is story 023 and its exit hook story 025, which repeat this check against the real installer.

---

## Out of Scope

- Story 023: the production installer's remove-then-insert.
- Story 025: the production editor exit hook.

---

## Files

- `StarHaul/Assets/Spikes/Tests/EditMode/S1bisTests.cs` (existing throwaway spike test, re-run)
- `docs/architecture/spikes/2026-12-XX-tick-entry-reverify.md` (spike record; date set when run)

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration (engine verification spike)
**Required evidence**: the dated spike record under `docs/architecture/spikes/` (a documented check).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/tick-and-determinism/story-023-installer-remove-then-insert-head-of-update.md`, `production/epics/tick-and-determinism/story-025-installer-exit-play-mode-removal.md`
