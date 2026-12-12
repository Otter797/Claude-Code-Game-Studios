# Story 004: Spike S1-bis — record the whole Update phase order and confirm nothing the pipeline needs runs after the entry

> **Epic**: Tick & Determinism
> **Status**: Complete — satisfied by the S1-bis spike, 2026-11-30 (ADR-0005 Verification 1–3 PASS; evidence `docs/architecture/spikes/2026-11-30-engine-spikes.md`, section S1-bis). The production installer's own tests come in later stories.
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md`
**Requirement**: `TR-session-007` (entry after network receive; R6)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives
**ADR Decision Summary**: `StarHaulFrame` at the head of `Update` runs ahead of NGO's own `NetworkUpdate` stage, so nothing the pipeline needs in that frame (receive, NetworkTransform apply, RPC dispatch) may sit in that later `Update` stage.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1), NGO 2.14.0 | **Risk**: HIGH
**Engine Notes**: ADR-0005 Verification Required item 1, second sentence. The 2026-11-30 run recorded `Update` as `StarHaulFrame, NetworkUpdateLoop+NetworkUpdate, ScriptRunBehaviourUpdate, …` and found `NetworkManager` registers no work at NGO's `Update` stage; NetworkTransform's per-frame apply runs in `PreLateUpdate`, after the entry (ADR-0014 D2 makes it display-only; where it lands relative to P3 for co-op is ADR-0014 Verification 7, deferred to the co-op ADR).

**Control Manifest Rules (this layer)**:
- Required: One PlayerLoop system, `StarHaulFrame`, at the head of `Update` — ADR-0005 D1
- Required: `NetworkConfig.TickRate` is set to `tick_rate_hz` (30); it drives transport cadence only — ADR-0014 D1
- Forbidden: never read Netcode network time in rules — ADR-0005, ADR-0014 D1

---

## Acceptance Criteria

*Spike exit criterion (no GDD AC of its own; from ADR-0005 Verification Required 1, nothing invented beyond it):*

- [ ] The whole `Update` phase order as installed (every subsystem, with NGO's `NetworkUpdate` stage and `ScriptRunBehaviourUpdate` positions) is recorded in the dated spike record, and it states for NGO receive, NetworkTransform apply and RPC dispatch which phase each runs in and that none of them runs in the `Update` stage after the entry.

---

## Implementation Notes

*Derived from ADR-0005 Verification Required 1 and the 2026-11-30 record:*

Use the `loop.installed.*` and `loop.clean.*` output of the existing S1-bis harness (story 001's run); no new code unless the installed NGO or Unity version differs from the 2026-11-30 run. If a pipeline need is found in the later `Update` stage, record it as FAIL for that item and name the slot affected; do not move slots here.

---

## Out of Scope

- Story 001: the once-per-frame check itself.
- ADR-0014 Verification 7 (NetworkTransform apply order for co-op): deferred to the co-op ADR.

---

## Files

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

- Depends on: `production/epics/tick-and-determinism/story-001-spike-s1bis-editor-head-of-update.md`
- Unlocks: `production/epics/tick-and-determinism/story-026-frame-pipeline-slot-order.md`
