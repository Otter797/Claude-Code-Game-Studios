# Epic: Home Valley

> **Layer**: Core
> **GDD**: design/gdd/home-valley.md
> **Architecture Module**: Home Valley
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories home-valley`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

Home Valley is the place the player lives in: one small, hand-made valley, a sunlit grassy floor ringed by wooded slopes and a high rim. Every session starts there and every run returns to it. Under the place sits a small piece of Simulation data: the valley's layout (where the building ground is, where the player arrives, where the gather spots are and where the world ends) and the state of each gather spot, which empties when picked up and fills again after a set amount of play time. Building asks it whether a piece may stand somewhere, Gathering asks it what a spot holds, and Save & Load keeps the spots' state. The valley changes on its own in no other way: no day and night, no creatures, no decay. It supports Pillar 5 (ground a home can be built on), Pillar 2 (the readable horizon a storm crosses) and Pillar 3 (rocks and sticks always come back, so a disaster stings but never ends a save).

From architecture.md's Module Ownership table the module owns the baked `layout.valley` record and the gather-spot state. It exposes `CheckFootprint`, `PlacementFor`, `TakeFromSpot` and `RegrowTo`, and consumes the catalog and the play-time clock in milliseconds. The only engine API is the bake tool, which is editor-only. The model is plain C# Simulation state living for the whole session, like the home (ADR-0001, ADR-0003 Decision 1), with the lifecycle Not loaded, At home and Dormant, and its spot state is kept in the session during a run (TR-valley-008).

The ADR rationale that shapes it. ADR-0004 D6 fixes the layout as a baked JSON record, `layout.valley.json`, whose fields (ground outline and height grid, arrivals, spots, bounds, slope samples, storm horizon, menu view, ground types, `d_hop_m` and `d_home_m`) come from Home Valley R1 to R9. The host never reads the scene. An explicit editor bake samples geometry, rounds half away from zero to three decimals, runs the scene checks and then the record checks (the same plain-C# layout checks that run at start-up), and writes the record. A CI job re-bakes and compares it with the committed file: floats within 0.001, threshold-derived fields exactly. The authoring-time validator names the rule and the id (TR-valley-002). ADR-0005 D6 supplies the deterministic regrow jitter `spotjitter32/1`, the FNV-1a 32 of the spot id and then murmur3 `fmix32` (TR-valley-007), and places `RegrowTo(clock)` at the start of the tick, on load and on return, with no Storms dependency (TR-valley-006). ADR-0003 and ADR-0013 put the non-Full spots in format v1 (TR-valley-009). ADR-0010 D3 fixes the live menu view at 60° vertical FOV, whose framing the bake checks at 16:9 and 4:3 (the field `menu_view.fov_vertical_deg` is in the layout schema); D4 and D5 fix the Unity Terrain ground and the one-horizon storm look, with the host never reading the terrain. ADR-0007 budgets `RegrowTo` (48 spots) and `CheckFootprint` (8 boxes) at a median under 0.05 ms (TR-valley-012).

Engine risk is HIGH through the ADRs. The simulation half is pure C#. The verification items still open sit in the bake: ADR-0004 V7 (`Physics.Raycast` against scene colliders in Edit Mode in a batch-mode editor after `Physics.SyncTransforms()`), V9 (the `EditorOnly` tag strips layout markers from player builds) and V5 (the import-time validator runs), all to be confirmed on 6000.3.29f1 before the bake story is relied on. The Presentation half (Terrain, grass, lighting, the storm show) is ADR-0010's and belongs to the rendering epics, not this one. The Performance criterion after AC 39 is pending until first measured on the reference machine.

Dependencies: `game-data-and-tuning` (the catalog, the `layout.*` record handling, `limits.layout`, the validator and the bake pipeline in `StarHaul.Data.Editor`) and `session-and-authority` (the tick that calls `RegrowTo`, the play-time clock). The determinism primitive `spotjitter32/1` lives in `StarHaul.Core` per ADR-0005 D6. Epics that build on it: `save-and-load` (the Valley mapper and part `valley`), and the Feature epics Building (footprints), Gathering (spots) and Storms, plus Presentation for the menu view and storm horizon.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0003 | Valley and home state are session-level Simulation state; lifecycle and save points; footprint checks run on model data | HIGH |
| ADR-0004 | Rules data as strict JSON; baked `layout.valley` record checked in two parts, re-baked in CI; host never reads a scene | HIGH |
| ADR-0005 | Fixed tick order; `RegrowTo` at tick start; determinism primitive `spotjitter32/1` for regrow jitter | HIGH |
| ADR-0007 | Reference machine and budgets: `RegrowTo` and `CheckFootprint` median under 0.05 ms | HIGH |
| ADR-0010 | Home rendering: menu view at 60° FOV; Unity Terrain valley; one-horizon storm look and lighting | HIGH |
| ADR-0013 | Save format v1 includes the gather spots (`valley`), only non-Full spots saved | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-valley-001 | Baked `layout.valley` record; host never reads the scene (R7) | ADR-0004 ✅ |
| TR-valley-002 | Authoring-time validator naming rule and id (R7, AC1–3, AC39) | ADR-0004 ✅ |
| TR-valley-003 | `CheckFootprint` from baked data: oriented box vs clearance cylinder (R2) | ADR-0003, ADR-0004 ✅ |
| TR-valley-004 | `PlacementFor(position, reason)` with fallback to nearest clear arrival point (R3) | ADR-0004 ✅ |
| TR-valley-005 | Gather-spot model and `TakeFromSpot` (R4, R5) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-valley-006 | `RegrowTo(clock)` at tick start, on load and on return; no Storms dependency (R5) | ADR-0005 ✅ |
| TR-valley-007 | Deterministic regrow jitter: FNV-1a + murmur3 fmix32 (F5) | ADR-0005 D6 `spotjitter32/1` (amended 2026-12-01) ✅ |
| TR-valley-008 | Lifecycle Not loaded / At home / Dormant; state kept in session during a run | ADR-0003 ✅ |
| TR-valley-009 | Save only non-Full spots in format v1 (R8) | ADR-0013 ✅ |
| TR-valley-010 | Bounds box, kill height, rim-wall collider, steep slopes (R6) | ➖ No ADR needed (pure rule; traceability ➖) |
| TR-valley-011 | Live menu view camera at 60° FOV, framing at 16:9 and 4:3 (R9) | ADR-0010 D3 ✅ |
| TR-valley-012 | `RegrowTo` (48 spots) and `CheckFootprint` (8 boxes) <0.05 ms median, min spec | ADR-0007 ✅ |
| TR-valley-013 | No day/night; storm look on one horizon; terrain vs meshes open (R1, OQ8) | ADR-0010 D4, D5 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/home-valley.md verified (39 ACs, plus the Performance criterion after AC 39)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
