# Epic: Asteroid World

> **Layer**: Core
> **GDD**: design/gdd/asteroid-world.md
> **Architecture Module**: Asteroid World
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories asteroid-world`
> **Manifest Version**: 2026-12-05
> **Milestone**: B (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

This epic implements Asteroid World, the one hand-made asteroid the first game runs to: seven zones from a sunlit safe landing area where the ship stands, through mid zones of boulders and sun shafts, to a dark Deep where the richest ore is the only colour. The system decides where every ore seam is, which ore each holds and how many pieces, where every creature den is, where the ship and its exit are, the zones with their depth and light, the bounds, and the recovery points a stuck player is returned to. Mining, Creature AI, Run Flow and Hunter Escalation all ask it *where*. Per the architecture's Module Ownership it owns the baked `layout.asteroid` record (zones, seams, dens, route graph, recovery points) and exposes `IsSafe`, zone lookup, recovery-point choice and the seam and den data; it consumes the catalog and Creature AI's chasing set (as `CreatureFact` values for the recovery choice). Nothing about the asteroid is saved: every run starts on a fresh asteroid (TR-asteroid-007).

The shape is fixed by two ADRs. ADR-0004 makes the layout an ordinary JSON rules-data record produced by an explicit editor bake: `LayoutMarker` components in the scene (in `StarHaul.Data`, on `EditorOnly` objects) are read, geometry is sampled in Edit Mode after `Physics.SyncTransforms`, numbers are rounded to 3 decimals, the scene checks run (beacon line of sight, walkable edges, drops and traps, each seam's reach), then the same plain-C# record checks that run at start-up and in CI; the bake refuses to write on any failure and CI re-bakes and compares with the committed file. ADR-0011 adds navigation: one `NavMeshSurface` per creature agent kind with safe ground made Not Walkable, a bake-only player route agent from which the route graph (nodes on a 1.414 m grid, edges, one-way drop edges, `exit_distance_m` by Dijkstra from the exit) is written into the record, and runtime `RouteGraph` queries (`NearestNode`, `ChooseRecoveryPoint` implementing F4) in `StarHaul.Simulation`. The record types live in `StarHaul.Core`, the owner schema and `RouteGraph` in `StarHaul.Simulation` (`noEngineReferences`), the markers in `StarHaul.Data`, and the bake in `StarHaul.Data.Editor` (ADR-0001, ADR-0004 D4). Simulation systems are built by constructor injection by Session & Authority after the catalog is Ready (architecture initialisation order step 7).

Engine risk is HIGH overall (ADR-0004, ADR-0007, ADR-0012, ADR-0002), MEDIUM for navigation (ADR-0011). Verification still open for stories to run first: ADR-0011 N3, N4, N5, N7, N8, N10 and N11 (N1, N2, N6 and N9 passed before acceptance; N6 passed only after D2 changed to stripe volumes), each before the first story that uses it (the bake story, the `HostWorldQuery` navigation story, the first Creature AI movement story), with the verified facts recorded in `docs/engine-reference/unity/modules/navigation.md`; the bake story re-measures N2 on the real asteroid (ADR-0011 says the coarse proxy numbers are re-measured at the first bake); ADR-0004's layout bake runs in Edit Mode physics, which ADR-0008 Verification 4 repeats with the project's physics mode set to Script; ADR-0012 R2, R3 and R5 (the Deep grey-box budget capture) before the first asteroid lighting or art story, since TR-asteroid-008's rendering bar is measured there. All 8 requirements are covered by Accepted ADRs.

Dependencies: `game-data-and-tuning` (layout records, validator and CI re-bake), `ore-and-item-economy` (ore families and worth used by the seam checks) and `session-and-authority` (builds the system, owns `HostWorldQuery`, which implements the navigation members over the baked NavMesh). The systems index lists Game Data & Tuning and Ore & Item Economy as its Depends On; the architecture also lists Creature AI's chasing set as consumed, which the index does not. Built on it: `player-controller` (placement and unstuck use `ChooseRecoveryPoint` and the bounds), `perception` (`IsSafe`, den anchors), and the later Feature epics Mining, Creature AI, Run Flow and Hunter Escalation.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0004 | Rules data is strict JSON; layouts are baked by an explicit editor command ("Star Haul > Bake Layout") into JSON layout records (`layout.asteroid.<world>`), with scene checks at bake and the same plain-C# record checks at start-up and in CI; CI re-bakes and compares (floats within 0.001, threshold-derived fields exactly). Fixes the assemblies and the layout record slots (zones, seams, dens, ship, recovery points, route nodes and edges). | HIGH |
| ADR-0011 | Creatures path on Unity NavMesh (AI Navigation 2.0.16) baked per creature body with safe ground Not Walkable (Not Walkable `ModifierBox` stripes); no `NavMeshAgent` anywhere. The route graph is baked from a hand-defined player-sized agent into the layout record with walk distance to the exit (D5); `RouteGraph` runs the recovery-point choice (F4, D6) in plain C#. All bakes run in the editor only (N9). | MEDIUM |
| ADR-0007 | Names the reference machine and collects the frame and tick budgets; the source of the `IsSafe`/zone lookup bar (0.05 ms per player per frame) and the Deep frame bar (AC17). | HIGH |
| ADR-0002 | One versioned save written by the host at safe points; no asteroid or run layout data is saved, consistent with the asteroid loading fresh each run (TR-asteroid-007). | HIGH |
| ADR-0012 | Run scene lighting and budgets: one real-time sun, runtime SH ambient fill, helmet lamp; the Deep splits its GPU budget (world lighting at most 4.0 ms, run effects at most 3.0 ms) with a quality fallback. D2 and D8 cover TR-asteroid-008. | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-asteroid-001 | Baked layout record with zones, seams, dens, ship, recovery points, route graph (R9) | ADR-0004 ✅ |
| TR-asteroid-002 | Route graph with baked walk distance to exit (R6, R9) | ADR-0011 D5 ✅ |
| TR-asteroid-003 | NavMesh baked per creature body; safe ground non-walkable (R2, R9) | ADR-0011 D1, D2 ✅ |
| TR-asteroid-004 | Two-part validator: scene checks at bake, record checks in plain C# (R9) | ADR-0004 ✅ |
| TR-asteroid-005 | `IsSafe` and zone lookup <0.05 ms per player per frame (AC17) | ADR-0007 ✅ |
| TR-asteroid-006 | Recovery-point choice from walk distance and chasing set (R7) | ADR-0011 D6 ✅ |
| TR-asteroid-007 | Fresh load each run; nothing saved; no own randomness (R8) | ADR-0002 ✅ |
| TR-asteroid-008 | Deep at 60 fps on dev PC, all creatures awake; rendering ≤4 ms (AC17) | ADR-0007 (bar); ADR-0012 D2, D8 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/asteroid-world.md verified (20 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
