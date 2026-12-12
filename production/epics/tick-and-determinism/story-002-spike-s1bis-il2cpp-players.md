# Story 002: Spike S1-bis (players) — StarHaulFrame once per frame in an IL2CPP development and release player

> **Epic**: Tick & Determinism
> **Status**: Complete — satisfied by the S1-bis spike, 2026-11-30 (ADR-0005 Verification 1–3 PASS; evidence `docs/architecture/spikes/2026-11-30-engine-spikes.md`, section S1-bis). The production installer's own tests come in later stories.
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md`
**Requirement**: `TR-session-007` (fixed tick on real unscaled time, not FixedUpdate or the NGO tick; R6, F1)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives
**ADR Decision Summary**: One custom PlayerLoop system `StarHaulFrame` at the head of `Update` runs the frame pipeline once per frame; the target player is Windows x64 IL2CPP.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), NGO 2.14.0 | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 1 (S1-bis), player part. The 2026-11-30 run passed in IL2CPP dev (199.6 s build) and release (213.3 s build, stripping `Minimal`) players, 301 of 301 frames each. IL2CPP builds are slow and rewrite `ProjectSettings.asset`, `GraphicsSettings.asset`, the URP asset and `DefaultVolumeProfile`; the earlier run restored them byte-for-byte from a snapshot and put the scripting backend back on Mono2x.

**Control Manifest Rules (this layer)**:
- Required: One PlayerLoop system, `StarHaulFrame`, at the head of `Update`, installed by `PlayerLoopInstaller` — ADR-0005 D1
- Forbidden: Never tick the Simulation from `FixedUpdate`, Netcode's network tick, or a second custom PlayerLoop entry — ADR-0005, ADR-0014 D1
- Guardrail: target player is Windows x64 IL2CPP, reference machine per ADR-0007

---

## Acceptance Criteria

*Spike exit criterion (no GDD AC of its own; from the epic Overview and ADR-0005 Verification Required 1, nothing invented beyond them):*

- [ ] In an IL2CPP development player and an IL2CPP release player, an entry at the head of `Update` runs exactly once per frame (no doubled or missed frame), after `NetworkUpdateLoop+NetworkEarlyUpdate` and before every MonoBehaviour `Update`; the result is recorded in the same dated spike record as story 001, stating PASS, PARTIAL or FAIL.

---

## Implementation Notes

*Derived from ADR-0005 Verification Required and the 2026-11-30 spike record:*

Use `SpikeCli.BuildS1bisPlayers -s1bisBackend il2cpp` and run each player with `-spikeS1bis -spikeOut <json> -logFile <log> -screen-fullscreen 0`. Snapshot the settings files named in Engine Notes before building and restore them afterwards; finish with the scripting backend back on Mono2x. Builds go under `StarHaul/Builds/Spikes/` (gitignored). Throwaway code only.

---

## Out of Scope

- Story 001: the editor check.
- Story 016: the primitives' reference vectors in an IL2CPP release player (a separate build and run).

---

## Files

- `StarHaul/Assets/Spikes/Runtime/S1bisSpike.cs`, `StarHaul/Assets/Spikes/Editor/` (existing throwaway spike code, re-run)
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
- Unlocks: `production/epics/tick-and-determinism/story-031-entry-runs-once-per-frame-playmode.md`, `production/epics/tick-and-determinism/story-036-driver-zero-allocation-600-frames.md`
