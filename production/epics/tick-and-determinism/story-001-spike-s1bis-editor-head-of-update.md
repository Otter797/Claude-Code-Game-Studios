# Story 001: Spike S1-bis (editor) — StarHaulFrame at the head of Update, once per frame, across two Play Mode entries

> **Epic**: Tick & Determinism
> **Status**: Complete — satisfied by the S1-bis spike, 2026-11-30 (ADR-0005 Verification 1–3 PASS; evidence `docs/architecture/spikes/2026-11-30-engine-spikes.md`, section S1-bis). The production installer's own tests come in later stories.
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md`
**Requirement**: `TR-session-007` (fixed tick on real unscaled time, not FixedUpdate or the NGO tick; entry after network receive; R6, F1)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (amended by ADR-0014 D1, which records the entry as ADR-0001's tick-source answer)
**ADR Decision Summary**: One custom PlayerLoop system `StarHaulFrame` is the first subsystem of the `Update` phase, after Netcode's receive in `EarlyUpdate` and before every MonoBehaviour `Update`, and it runs the frame pipeline once per frame.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), NGO 2.14.0 | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 1 (S1-bis). The PlayerLoop is after the model's cutoff and `docs/engine-reference/unity/` has no page on it. S1-bis already passed once on 2026-11-30 (`docs/architecture/spikes/2026-11-30-engine-spikes.md`, section S1-bis, 301 of 301 frames in the editor ×3 entries); this story re-runs it on the pinned editor before any production story depends on the entry, and records the result as a new dated spike record. S1's caveat holds: with domain reload off a stale entry survives into the next Play Mode entry.

**Control Manifest Rules (this layer)**:
- Required: One PlayerLoop system, `StarHaulFrame`, at the head of `Update`, installed by `PlayerLoopInstaller` — ADR-0005 D1
- Forbidden: Never tick the Simulation from `FixedUpdate`, a state-changing coroutine, Netcode's network tick, or a second custom PlayerLoop entry — ADR-0005, ADR-0014 D1
- Guardrail: the driver allocates 0 B per frame and per tick — ADR-0005

---

## Acceptance Criteria

*Spike exit criterion (no GDD AC of its own; from the epic Overview and ADR-0005 Verification Required 1, nothing invented beyond them):*

- [ ] In the editor, across two Play Mode entries with domain reload off, an entry inserted at the head of `Update` runs exactly once per frame (no doubled or missed frame), after `NetworkUpdateLoop+NetworkEarlyUpdate` and before every MonoBehaviour `Update`; the result is written to a dated spike record under `docs/architecture/spikes/` stating PASS, PARTIAL or FAIL.

---

## Implementation Notes

*Derived from ADR-0005 D1, Risks and Verification Required:*

Re-run the existing harness unchanged before writing anything new: `StarHaul/Assets/Spikes/Runtime/S1bisSpike.cs`, test `Spikes/Tests/EditMode/S1bisTests.cs` (it enters Play Mode three times with `EnterPlayMode(false)`, domain reload off), gate `STARHAUL_S1BIS=1`. It is throwaway code under `StarHaul/Assets/Spikes/`; production code is written in later stories. On FAIL, ADR-0005 Risks names the fallback: Alternative 1's spot (right after `NetworkEarlyUpdate`) with Input polling unchanged; the slots and tick order do not move, but stories 023 and 031 would change.

---

## Out of Scope

- Story 002: the same check in an IL2CPP development and release player.
- Story 003: the installer's remove-then-insert result after three Play Mode entries.
- Story 004: the whole `Update` phase order.

---

## Files

- `StarHaul/Assets/Spikes/Runtime/S1bisSpike.cs` (existing throwaway spike, re-run)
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
- Unlocks: `production/epics/tick-and-determinism/story-004-spike-update-phase-order-recorded.md`, `production/epics/tick-and-determinism/story-023-installer-remove-then-insert-head-of-update.md`, `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`
