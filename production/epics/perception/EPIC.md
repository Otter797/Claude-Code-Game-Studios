# Epic: Perception

> **Layer**: Core
> **GDD**: design/gdd/perception.md
> **Architecture Module**: Perception
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories perception`
> **Manifest Version**: 2026-12-05
> **Milestone**: B (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

This epic implements Perception: the rules that decide when a sleeping creature notices the player. It owns noise and sight on the asteroid (what drilling, a piece breaking free and sprinting emit, how far noise carries and how fast it fades, what a creature can see) and each sleeping creature's alert, a number that rises with what it hears and sees and wakes the creature at the threshold. Mining and Player Controller report what the player does; Perception turns it into alert; Creature AI decides what a woken creature does. The player meets it as the bet in every seam: walking is silent, sprinting is heard nearby, stepping right next to a creature wakes it at once, and creatures show their rising alert in the world (`stir_step`) so the danger is read before it wakes (Pillar 2). The model is the browser prototype's, with one addition for Unity: rock blocks sight, so boulders are cover. Per the architecture's Module Ownership it owns per-sleeper alert, seen and stir, the noise queue and the sight cache; exposes `Emit` and `CanSee` and the events `Woke` and `Stirred`; and consumes player positions and flags, `IsSafe` and the `IWorldQuery` ray; it uses no engine API itself.

ADR-0005 places it at tick step T4 (after Mining's queued `Emit` calls, before Creature AI acts on `Woke`) with deterministic, host-only rules (ADR-0001). ADR-0014 D8 fixes what it may ask of the world: one static-geometry ray through `HasLineOfSight` every third tick per pair (TR-perception-003) and a ray-only, per-pair cached `CanSee` (TR-perception-005); hearing is straight distance from the den anchor through rock with no physics query. ADR-0008 D4's `Static` mask means only `World` rock blocks the ray. ADR-0014 D4 publishes `stir_step` continuously and `Woke` and `Stirred` as run events. Safe-ground silence uses Asteroid World's `IsSafe`. The rules live in `StarHaul.Simulation` (`noEngineReferences`), the ray is implemented on the host by `HostWorldQuery` in `StarHaul.Authority`, and the system is built by constructor injection by Session & Authority after the catalog is Ready (architecture initialisation order step 7).

Engine risk is HIGH through the governing ADRs (Physics HIGH in ADR-0008; networking HIGH in ADR-0014 and ADR-0001). The module has no engine calls of its own, so the open verification is in the seam: ADR-0008 Verifications 1, 3, 4 and 6 (the controller spike, IL2CPP script-mode repeat, bake physics at Script mode, triggers) before the first movement story, and ADR-0014's network spike items 1 to 6 before the first networked story, since Perception's events and `stir_step` ride on that path. ADR-0007's first budget measurement (Verification 2) must precede any claim on the 0.1 ms p95 bar, measured with a `Perception.Tick` marker over 1,800 ticks (AC21). One requirement, TR-perception-007 (safe-ground silence), is a pure rule the GDD fully specifies with no ADR (traceability ➖), so 8 of 9 are covered by Accepted ADRs.

Dependencies: `game-data-and-tuning`, `session-and-authority`, `player-controller` (position and sprinting flags) and `asteroid-world` (`IsSafe`, den anchors), as the systems index lists. Built on it: the Feature epics Creature AI (`Woke`, `Stirred`, `CanSee`), Mining (`Emit`) and later Audio and Stealth & Guard AI.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0005 | Tick T4 runs Perception after Mining and before Creature AI; `Emit` calls are queued and consumed in the same tick, a late emit counts next tick; determinism rules for tick code. | HIGH |
| ADR-0014 | Owns `IWorldQuery`: seven fact-only members with `HeardNoise` retired (Perception hears by straight 3D distance through rock, no query); sight is one `HasLineOfSight` call per due check. D4: `stir_step` is a continuous replicated value, `Woke` and `Stirred` are run events. | HIGH |
| ADR-0008 | D4: the `Static` mask (layer `World` only) used by `HasLineOfSight`; rock blocks sight, creatures and players do not; the host steps physics inside the tick after a sync at T0. | HIGH |
| ADR-0001 | Host-authoritative, deterministic rules in plain C#; Perception runs on the host only. | HIGH |
| ADR-0007 | Reference machine and tick budgets; supplies the `Perception.Tick` p95 under 0.1 ms bar for 26 sleepers in an IL2CPP release build (AC21). | HIGH |
| ADR-0004 | Catalog and typed tuning schema: Perception owns the `senses` block of the creature definitions through the listener view, plus the F5 tuning check run on load and in CI. | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-perception-001 | `Emit` queued and consumed in the same tick; late emits next tick (R1, R11) | ADR-0005 ✅ |
| TR-perception-002 | Hearing by distance from den anchor through rock; no physics (R2, F1) | ADR-0014 D8 (HeardNoise retired) ✅ |
| TR-perception-003 | Sight: one static-geometry ray via `IWorldQuery` every 3 ticks (R3, R4) | ADR-0014 D8 HasLineOfSight, ADR-0008 D4 Static mask, ADR-0005 T4 ✅ |
| TR-perception-004 | Per-sleeper alert/seen/stir; `stir_step` replicated (R6, R8) | ADR-0014 D4 (stir_step continuous) ✅ |
| TR-perception-005 | `CanSee` ray-only, cached per pair (R9) | ADR-0014 D8, ADR-0008 D4 ✅ |
| TR-perception-006 | Deterministic, host only (R10) | ADR-0001 ✅ |
| TR-perception-007 | Safe-ground silence (R7) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-perception-008 | `Perception.Tick` p95 <0.1 ms, 26 sleepers, IL2CPP, min spec (AC21) | ADR-0007 ✅ |
| TR-perception-009 | Owns `senses` block via listener view (R5) | ADR-0004 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/perception.md verified (21 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
