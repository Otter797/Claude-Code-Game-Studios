# ADR-0011: Asteroid Navigation and Host World Queries

## Status
Accepted

> **Accepted 2026-12-01 by the designer** (`/architecture-decision accept ADR-0011`), after the technical director's review (2026-12-01; changes applied) and its before-acceptance engine spikes (results in its Status notes below). Designer choices confirmed 2026-12-01.

> **Amended 2026-12-03, designer approved, pre-production gate fix** (gate concern 1, review A3/A4). D4's grounding `SampleNav` ceiling is lowered from ≤ 0.01 ms to **≤ 0.005 ms** each (N2's target to match), so the split adds up: 6 × 0.05 + 26 × 0.005 = 0.43 ms inside Creature AI's 0.5 ms p95 (it was 0.56 ms). The N2 spike's IL2CPP `SamplePosition` p95 of 0.0005 ms still has ten times headroom. ADR-0007's row changed to match. D4's "ADR-0007 rows on acceptance" now points at the rows added 2026-12-03, and D8's `rise_sample_m` now has a value in Hunter Escalation (1.0 m). No other decision changed. The ADR stays Accepted.

> **Designer 2026-12-01:** design choices A–E confirmed as recommended; the GDD sync edits listed under "GDD Requirements Addressed" applied 2026-12-01.

> **Technical director's review 2026-12-01: APPROVE WITH CHANGES; changes applied** in this revision (D7's refusal queries capped per tick with a deterministic round-robin and reuse of Creature AI's fresh paths, plus a worst-tick row in ADR-0007; D2's safe-ground prism built with `NavMeshBuilder.BuildNavMeshData`; D3's fallback when `TryPath` returns false; the player route agent type defined by hand; N6 and N9 moved before acceptance; design choices sorted into designer and technical).

> **Spike results 2026-12-01** (`docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`; Unity 6000.3.29f1, AI Navigation 2.0.16, Mono and IL2CPP development players): **N1 PASS** — 0 B on 299 of 299 frames at 50 queries per frame, per API, in both players; the **editor allocates** (~1.1 KB per `CalculatePath`), so allocation is measured only in players. **N2 PASS** — IL2CPP p95: chase `CalculatePath` 0.0024 ms (≤ 0.05), longest path 0.034 ms (≤ 0.2), `SamplePosition` 0.0005 ms (≤ 0.01), 14 hunter samples 0.0048 ms (< 0.1), 6 `TryPath` per tick 0.016 ms chase / 0.196 ms all-longest (≤ 0.3), worst refusal tick of 4 `HasPathTo` 0.009–0.134 ms (≤ 0.35); single-call maxima under 0.4 ms (coarse proxy; re-measured at the first bake, AC15). **N6 FAIL as written** — the prism mesh source and the prism-collider fallback both left 889 of 889 inside probes on the NavMesh (Recast voxelises surfaces, so the ground inside stays an enclosed walkable island); Not Walkable `ModifierBox` volumes gave 0 of 889 and an edge at 34.6 m (34 m eroded by the 0.6 m radius), and the assigned, saved `navMeshData` survived reopen and loaded in both players. D2 now uses modifier volumes; the prism moved to Alternatives. **N9 PASS per backend** — two bakes identical in the editor, in Mono and in IL2CPP (12,979 nodes / 52,770 edges, NavMesh triangulation identical everywhere), but IL2CPP's route graph has one edge fewer (52,769) than the editor and Mono; bakes and the CI re-bake check therefore run in the editor only (D5). With N1, N2, N6 and N9 run and their findings folded in, the designer accepted it 2026-12-01.

## Date
2026-12-01

## Last Verified
2026-12-01

## Decision Makers
Designer (project owner), through the standing approval of 2026-11-30 (recommended option at each choice). Drafted with Claude (`/architecture-decision`, normal authoring). Engine-specialist validation (step 5.5): **NOT ASSESSED** — the before-acceptance spike (N1, N2, N6, N9) stands in for it. **TD review 2026-12-01: APPROVE WITH CHANGES; changes applied** (TD-ADR, step 5.6; spikes required before acceptance).

## Summary
Creatures need paths, the route graph needs a build, and `IWorldQuery`'s three navigation members (ADR-0014 D8) need an implementation that allocates nothing and fits 26 creatures into Creature AI's 0.5 ms tick budget. This ADR decides: **creatures path on Unity NavMesh data (AI Navigation 2.0.16) baked per creature body with safe ground non-walkable, queried on the host with the run scene loaded through the static `NavMesh` API behind `HostWorldQuery`** (no `NavMeshAgent` anywhere); path requests are capped per tick with a deterministic queue; the player's **route graph is baked from a player-sized NavMesh** into the asteroid layout record with walk distances to the exit, and recovery-point choice and the "has a path to the player" refusal run on top of it.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, **AI Navigation 2.0.16** (`com.unity.ai.navigation`, in `StarHaul/Packages/manifest.json`), PhysX; Windows x64 IL2CPP |
| **Domain** | Navigation |
| **Layer** | Core (architecture.md layer map: Asteroid World, which owns the layout record and route graph; the `HostWorldQuery` navigation members it backs sit in Session & Authority's Foundation implementation) |
| **Knowledge Risk** | MEDIUM — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); architecture.md rates Navigation MEDIUM. `docs/engine-reference/unity/modules/navigation.md` shows only `NavMeshAgent` patterns and `NavMeshSurface.BuildNavMesh()`; static `NavMesh.CalculatePath` / `SamplePosition` / `Raycast` with `NavMeshQueryFilter`, per-agent-type surfaces, `NavMeshLink` and `NavMeshBuilder` are not documented there. `breaking-changes.md` and `deprecated-apis.md` list nothing for navigation. No navigation API was exercised by the 2026-11-30 spikes. |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `modules/navigation.md`, `breaking-changes.md`, `deprecated-apis.md`, `current-best-practices.md`; `docs/architecture/spikes/2026-11-30-engine-spikes.md` (S2 script-mode physics, S6 measurement finding on allocation counters); `architecture.md` (Engine Knowledge Gap Summary, layer map, Module Ownership, Required ADRs row 11, QQ-07, LP-FEASIBILITY 4–5); `requirements-traceability.md`; `architecture-review-2026-12-01.md`; `tr-registry.yaml`; ADR-0004 (D4, D5, D6), ADR-0005 (D2, D3, D6, D7), ADR-0007 (budgets), ADR-0008 (D4 layers and masks), ADR-0014 (D5, D8) |
| **Post-Cutoff APIs Used** | AI Navigation 2.0.x components: `Unity.AI.Navigation.NavMeshSurface` (one per agent type; `agentTypeID`, `collectObjects`, `layerMask`, `useGeometry`, `navMeshData`), `NavMeshLink` (`agentTypeID`, `bidirectional`). Engine `UnityEngine.AI`: `NavMesh.CalculatePath(Vector3, Vector3, NavMeshQueryFilter, NavMeshPath)`, `NavMeshPath.GetCornersNonAlloc(Vector3[])`, `NavMeshPath.status`, `NavMesh.SamplePosition(Vector3, out NavMeshHit, float, NavMeshQueryFilter)`, `NavMesh.Raycast(…, NavMeshQueryFilter)` (bake only), `NavMeshQueryFilter` (`agentTypeID`, `areaMask`), `NavMesh.GetSettingsCount` / `GetSettingsByIndex` / `GetSettingsNameFromID`, `NavMeshBuilder.CollectSources` / `BuildNavMeshData`, `NavMeshBuildSource` (mesh shape, `area`), `NavMesh.AddNavMeshData` / `RemoveNavMeshData` (bake only). These APIs predate Unity 6 but **none was verified on 6000.3.29f1 / 2.0.16 in this project** before the 2026-12-01 navigation spike; N1, N2, N6 and N9 have since verified the query, sample and bake APIs they exercise (Status notes, `modules/navigation.md`); the rest stay Verification items. |
| **Verification Required** | **Navigation spike, N1, N2, N6 and N9 before acceptance** (N1–N2 decide NavMesh against an own graph, Alternative 1; N6 decides how the safe-ground exclusion is built; N9 decides whether the route graph's CI re-bake check can be exact); **N3–N5, N7, N8, N10 and N11 before the first story that uses them** (bake story, `HostWorldQuery` nav story, first Creature AI movement story). Run in the editor and an IL2CPP development player on the reference machine (ADR-0007), on a grey-box proxy scene about the asteroid's size (≈250 m route, stacked ground, a pit, a 34 m safe circle, one one-way drop): **(N1)** after warm-up, `NavMesh.CalculatePath` with a reused `NavMeshPath`, `GetCornersNonAlloc` into a preallocated array, and `NavMesh.SamplePosition` with a cached `NavMeshQueryFilter` allocate **0 bytes** per call (ProfilerRecorder "GC Allocated In Frame" or `GC.GetTotalMemory` deltas — not `GC.GetAllocatedBytesForCurrentThread`, which reads 0 on Unity's Mono, spike S6); **(N2)** cost: `CalculatePath` p95 ≤ 0.05 ms for a 55 m chase path and ≤ 0.2 ms for the longest proxy path; `SamplePosition` p95 ≤ 0.005 ms; 14 samples < 0.1 ms (Hunter budget); **(N3)** `GetCornersNonAlloc` returns the count written (≤ array length) and a path with more corners than the array returns exactly the array length (so `n == scratch.Length` detects truncation); **(N4)** `status` is `PathComplete` for a connected target, `PathPartial` for a target on a disconnected island (the pit), and the call returns false or `PathInvalid` for endpoints off the mesh; the longest proxy path (Deep to Landing) is `PathComplete` (Detour's node pool is not exhausted); **(N5)** one `NavMeshSurface` per agent type bakes in batch mode from World-layer physics colliders under the layout root, its data is live in the first tick after NGO's Single load completes (ADR-0014 D5), and agent types resolve by name in a player through `GetSettingsByIndex`/`GetSettingsNameFromID`; **(N6)** the chosen safe-ground build (D2): `NavMeshBuilder.CollectSources` from the surface's settings plus a generated prism mesh `NavMeshBuildSource` with area Not Walkable, built with `NavMeshBuilder.BuildNavMeshData` and assigned to `surface.navMeshData` (saved as the surface's asset), removes the safe circle so no sampled or path point lies inside `safe_radius`, the data survives a scene save/reload and loads in a player, and the result records whether the edge is eroded by the agent radius; if any of that fails, the fallback (a temporary prism `MeshCollider` on `World` under the layout root with a `NavMeshModifier` overriding its area to Not Walkable, `NavMeshSurface.BuildNavMesh()`, collider removed after) is tested the same way and becomes D2's mechanism *(run 2026-12-01: both prism forms FAIL, Not Walkable `ModifierBox` volumes PASS with the same assign-and-save path; D2 changed)*; **(N7)** a `NavMeshLink` with `bidirectional = false` per agent type is used downward only and its endpoints appear as corners; **(N8)** a fixed set of 1,000 queries gives bit-identical results in the editor (Mono) and the IL2CPP player; **(N9)** two bakes of the proxy on one machine give an identical route graph (node and edge lists exact; ADR-0004 D6 CI check) — before acceptance, because if the bake is not reproducible the CI re-bake check needs a tolerance rule and D5 changes *(run 2026-12-01: PASS on each backend; IL2CPP's route graph differs from the editor's and Mono's by one edge, so bakes and the CI check run in the editor only, D5)*; **(N10)** `NavMesh.Raycast` and `Physics.RaycastNonAlloc` work in Edit Mode batch mode on a temporarily added player NavMesh (as V7 did for physics); **(N11)** all three queries called from the tick (ADR-0005 P7, main thread) under script-mode physics behave identically to `Update`. The verified facts **must** be recorded in `docs/engine-reference/unity/modules/navigation.md`. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0014 (Accepted) — D8 owns `IWorldQuery`, `AgentKind`, `PathBuffer`; this ADR implements the three navigation members against that shape. ADR-0004 (Accepted) — layout record slots for the route graph (D6), the explicit bake and CI re-bake check, assemblies and `Vec3d` (D4), validation (D5). ADR-0005 (Accepted) — the tick (D3: T5 Creature AI, T6 Hunter, T9 Run Flow), determinism rules (D6, D7). ADR-0007 (Accepted) — reference machine and the 0.5 ms Creature AI budget. ADR-0008 (Accepted) — the `World` layer used as bake source. ADR-0001 (Accepted) — host authority, plain-C# rules. ADR-0002 (Accepted) — nothing about a run is saved. |
| **Enables** | Creature AI movement, chase and roam stories; Hunter Escalation rise stories; Run Flow's recovery stories; the asteroid layout bake story (route graph and nav data); `HostWorldQuery`'s navigation members. ADR-0012 (Accepted) is related, not dependent: creature views read published positions. |
| **Blocks** | The asteroid bake story (route graph, nav agents); the `HostWorldQuery` navigation story; every Creature AI story that moves a creature; Hunter Escalation R3; Run Flow R11's refusal; Asteroid World R7/F4 recovery choice |
| **Ordering Note** | Spike N1, N2, N6 and N9 before acceptance, results in `docs/engine-reference/unity/modules/navigation.md`. The first Creature AI story is in Milestone B (architecture.md row 11). ADR-0007's budget table carries this ADR's navigation rows (the refusal worst-tick row from 2026-12-01; the rest added 2026-12-03 by ADR-0007 amendment). |

## Context

### Problem Statement
Asteroid World OQ1, Creature AI OQ2, Perception OQ4 and architecture.md QQ-07 ask one question: does the host query Unity's navigation with the asteroid scene loaded, or baked data independent of the scene? ADR-0004 left the route graph's build and creature navigation to this ADR (it fixed only the record slots). ADR-0014 D8 fixed the shape of `TryPath`, `HasPathTo` and `SampleNav` and handed their implementation, `AgentKind`'s values, `PathBuffer`'s capacity and the path-request cadence here. LP-FEASIBILITY concern 4 asks for a cadence budget that makes zero-allocation `TryPath` for 26 creatures fit. Session & Authority OQ1's NavMeshAgent-drift item was moved here by ADR-0014. The first Creature AI story (Milestone B) cannot start without these answers.

### Constraints
- `StarHaul.Simulation` is engine-free (`noEngineReferences`, ADR-0004 D4); rules see navigation only through `IWorldQuery`, called only inside the tick, fact-only, allocation-free (ADR-0014 D8). Signatures may not change without amending ADR-0014.
- Host-authoritative (ADR-0001); clients never query navigation. In solo the host is the only peer; the host always has the run scene loaded during a run (ADR-0014 D5).
- Creature logic p95 < 0.5 ms per tick with 26 creatures awake (Creature AI AC15, ADR-0007), including navigation queries.
- Determinism: same seed, same player inputs → same creatures and hunters on the same build (ADR-0005; Creature AI R11; Hunter R8). Cross-machine bit-exactness is not promised for `Vec3d` maths (ADR-0004 D4).
- Hobby solo developer: prefer engine-provided pathfinding over an own A* and mesh pipeline.

### Requirements
- Creature paths on navigation baked per creature body, safe ground non-walkable (Creature AI R8; Asteroid World R9; TR-asteroid-003).
- Kinematic stepping in the tick; no agent moves anything; repath at most every `repath_interval_s` (staggered by id) or when the target moved > `repath_move_m` (TR-creature-003, TR-session-010).
- `HasPathTo` with safe ground excluded (TR-creature-004), read by Run Flow R11's refusal (TR-runflow-010).
- Rise and roam points on navigation, outside safe ground, ≤ 14 candidates per tick < 0.1 ms (TR-hunter-003).
- A player-sized route graph, nodes ≤ `route_node_spacing_m` (2 m) apart, one-way drops, baked walk distance to the exit (TR-asteroid-002), and F4's recovery choice from walk distance and the chasing set (TR-asteroid-006).
- 26 creatures within budget (TR-creature-009).

## Decision

### D1. Creature navigation is Unity NavMesh, queried on the host with the run scene loaded
Navigation data is Unity NavMesh data baked with AI Navigation 2.0.16 and **shipped in the asteroid scene** (one `NavMeshSurface` per creature agent kind, under the layout root). During a run the host has that scene loaded (ADR-0014 D5), so its NavMesh is live; `HostWorldQuery` (`StarHaul.Authority`) answers the navigation members with the **static `NavMesh` API**. This answers Asteroid World OQ1, Creature AI OQ2 and QQ-07 ("scene-loaded"), and Perception OQ4 (the run scene's physics and navigation are loaded on the host for the whole run). Co-op clients load the same scene (and its NavMesh data) for display but never query it.

**No navigation component moves or simulates anything:** `NavMeshAgent`, `NavMeshObstacle` and the legacy `OffMeshLink` are **not used anywhere** in the game, not even as a path helper, and nothing bakes at runtime. This **closes the NavMeshAgent-drift item** (S&A OQ1, moved here by ADR-0014) by removing the agent rather than testing it, and narrows S&A R9's "a NavMeshAgent may be used only as a path helper" to "none is used" (GDD sync). The NavMesh is static for the whole run (no carving; creatures and players block each other in Creature AI's own geometry, R8).

### D2. Agent kinds and the creature bake (TR-asteroid-003)
- **`AgentKind` values.** The asteroid layout record gains a `nav_agents` list (Asteroid World's schema in `Simulation`; ADR-0004 D6 makes the owner's schema the authority for fields): each entry `{ name, radius_m, height_m, step_m, slope_deg }`. **`AgentKind.Value` is the entry's index** (byte). Unity agent types of the same `name` are created in the project's Navigation settings by hand; `HostWorldQuery` resolves each name to its `agentTypeID` once per run start. The player's route agent (D5) is a bake-only entry kept outside `nav_agents`.
- **Which creatures get a kind.** Every creature definition that moves (`move_speed_mps` > 0 or `roam_speed_mps` > 0) and is held by a den or raised as a hunter maps to the entry whose `radius_m` and `height_m` equal its `body_radius_m` and `body_height_m` exactly (scaled decimals, ADR-0004 D1). A record check refuses the catalog if any has no entry. MVP: one kind, `burrower` (0.6 / 1.0); hunters are burrower definitions (Hunter R2, Creature AI R9) and share it. A rooted creature (the spitter, speed 0) has **no kind** (design choice A below, confirmed by the designer 2026-12-01). Body sizes are `restart` (Creature AI Tuning Knobs), so a kind never changes under a running world.
- **Step and slope.** Each creature kind's `step_m` and `slope_deg` are the player's `step_offset` (0.45 m) and `slope_limit_deg` (45°) (design choice B below, confirmed by the designer 2026-12-01).
- **Surfaces.** One `NavMeshSurface` per kind: `agentTypeID` of its name, `collectObjects` = children of the layout root, `layerMask` = `World` (ADR-0008 D4), `useGeometry` = physics colliders, default area Walkable. One-way drops (Asteroid World R6) are authored as `DropMarker` (a `LayoutMarker` subtype) and baked as one `NavMeshLink` per kind with `bidirectional = false` (design choice C below, confirmed by the designer 2026-12-01).
- **Safe ground is non-walkable** (Creature AI R8): for creature bakes only, the bake tool covers the circle of radius `tuning.run_flow.safe_radius` around the ship with **Not Walkable modifier volumes** (`NavMeshBuildSource` of shape `ModifierBox`, the build-source form of a `NavMeshModifierVolume`): parallel stripes `safe_stripe_width_m` (1 m) wide across the circle, each as long as the circle's widest chord within its stripe (so the union **circumscribes** the circle), spanning the whole height band. A modifier volume marks the area of every span inside it at all heights, so the ground inside the circle becomes Not Walkable and the walkable edge is eroded by the agent radius (N6, 2026-12-01: 0 of 889 inside probes on the NavMesh, edge 34.60–35.19 m for a 34 m circle and radius 0.6). **How it is built:** `NavMeshSurface.BuildNavMesh()` collects its own sources and cannot take a generated `NavMeshBuildSource`, so the bake tool builds each creature surface itself: `NavMeshBuilder.CollectSources` with the surface's settings (root, `World` mask, physics colliders, the surface's markups), appends the stripe sources, calls `NavMeshBuilder.BuildNavMeshData` with the surface's agent-type build settings and bounds, **saves the result as an asset (`AssetDatabase.CreateAsset`) and assigns it to `surface.navMeshData`**, then saves the scene (N6: the data survives reopening the scene in a new editor process and loads in both Mono and IL2CPP players). A solid prism, as a mesh source or as a collider, does **not** work (Alternative 6). No creature path, sample or roam point can lie inside safe ground; the authoritative test stays Asteroid World's `IsSafe` (plain C#), and Creature AI still stops lunges at the edge (R4). The record stores `nav_safe_radius_m` (the value baked); a record check refuses the catalog when it differs from `tuning.run_flow.safe_radius` (`restart`), so a radius change cannot ship without a re-bake (N6).
- **Bake checks** (scene checks, ADR-0004 D6 step 3): each den's position samples onto its creature's kind within 0.5 m; the arch's opening passes the largest kind (Asteroid World R2) — a path through the arch exists for every kind; the longest of a sampled set of creature paths (every den to every zone entrance, and the Deep's far node to the Landing's edge) has at most `path_corners_max` ÷ 2 corners, so `PathBuffer` has headroom.

### D3. `HostWorldQuery`'s navigation members (TR-session-010, TR-creature-004)
Implemented in `StarHaul.Authority`, against ADR-0014 D8's signatures unchanged. At run start (`BeginRun`, after NGO's load completed) it builds, once, per kind: a `NavMeshQueryFilter` (`agentTypeID` resolved by name, `areaMask` = all areas but Not Walkable); and one shared `NavMeshPath` and one `Vector3[]` corner scratch of length `path_corners_max + 1`. A kind whose agent type or data is missing fails the run start (S&A R12's failed start). Outside a run the members return false and log once in development builds (callers never call them at home).

```text
TryPath(from, to, agent, into):
  f = filter[agent]
  if !SamplePosition(from → a, nav.from_snap_m, f)   return false   // creature's own position
  if !SamplePosition(to   → b, nav.target_snap_m, f) return false   // target (player, roam point, edge point)
  if !CalculatePath(a, b, f, path) or path.status != PathComplete  return false
  n = path.GetCornersNonAlloc(scratch)
  if n > into.Capacity (i.e. n == scratch.Length)   return false   // D8: "buffer too small"
  into ← corners[0..n) as Vec3d (corner 0 = a)                       return true
HasPathTo(from, to, agent):  the same three queries, no corner copy
SampleNav(point, maxDistance, agent, out onNav):  SamplePosition(point → onNav, maxDistance, f)
```
- **Snapping is part of the fact.** "A path from `from` to `to`" means from `from` snapped within `from_snap_m` to `to` snapped within `target_snap_m` on that kind's navigation. A player standing where no creature fits within `target_snap_m` has no path (Creature AI's "path blocked" edge case; Run Flow R11's pit case: the pit floor is either unreachable island → `PathPartial` → false, or not creature navigation at all → false). `target_snap_m` is design choice D below (1.0 m, confirmed by the designer 2026-12-01).
- **When `TryPath` returns false (Creature AI's fallback; contract here, rule in Creature AI's Edge Cases "path blocked").** `PathPartial` is reported as false and `into` is not written (D8's fact-only shape is unchanged; partial corners are never handed to the rules). Creature AI then does this, deterministically, without any other navigation call: (1) if it holds a path to **this same target** from an earlier successful `TryPath`, it keeps following that path to its last corner and **holds** there — that corner is the last point known reachable toward the target, which is the GDD's "nearest reachable point" (for the pit case it is the pit's edge, where the player stood before dropping in); (2) if it holds no such path (the target was never reachable, or the path was for another target), it **holds where it stands**, facing the target. In both cases it stays due and retries at its next due tick (D4), and the chase timer keeps running, so it gives up as the GDD says. A `false` caused by "buffer too small" is treated the same way (the bake check keeps sampled paths at half the capacity, so this is a bake defect, logged once in development builds). *GDD sync (wording only; applied 2026-12-01):* Creature AI's "path blocked" edge case reads "moves to the nearest reachable point" → "follows its last path to that target to its end, or holds where it stands if it has none".
- **`PathBuffer` writes** are `internal` to `StarHaul.Simulation` with `InternalsVisibleTo("StarHaul.Authority")` and the test assemblies, so D8's public shape (`Count`, indexer, constructor) is unchanged. `AgentKind` gains a constructor `AgentKind(byte value)`; no `IWorldQuery` member changes.
- **Conversions.** `Vec3d` → `Vector3` through `VecBridge` (ADR-0004 D4); results back to `Vec3d` exactly (float → double is exact). NavMesh queries are native code, so Mono and IL2CPP give the same results for the same inputs (N8); replays on one build are deterministic. The inputs themselves may differ by float evaluation between backends (N9 found one borderline `NavMesh.Raycast` edge differ in the C# bake stage), which is why bakes stay in the editor (D5).
- **Allocation and threading.** No allocation per call (N1, verified 2026-12-01 in Mono and IL2CPP players; the editor allocates per query, so allocation is measured only in a development player, never in the editor or EditMode); main thread only, inside the tick (ADR-0014 D8). NavMesh queries do not read physics, so ADR-0005 T0's sync does not affect them.

### D4. Path-request cadence and budget (TR-creature-003, TR-creature-009; LP-FEASIBILITY 4)
- **When a creature asks** (Creature AI R8): a moving creature with a target is *due* when (a) `(tickIndex + creatureId) mod interval_ticks == 0`, with `interval_ticks = max(1, round_half_away(repath_interval_s × tick_rate_hz))` (8 at 0.25 s and 30 Hz), (b) its target has moved more than `repath_move_m` since its last path, or (c) it has no path or has reached its last corner.
- **Cap.** At most **`path_requests_per_tick_max` (6) `TryPath` calls per tick** across all creatures. Due creatures are served in order of **ticks since their last path (largest first), then creature id ascending**; the rest keep following their current path and stay due next tick. The order uses only integers and ids, so it is deterministic. With 26 chasers the worst extra wait is ⌈26 ÷ 6⌉ − 1 = 4 ticks (0.13 s); the steady state is 26 ÷ 8 ≈ 3.3 requests per tick.
- **Stepping** (Creature AI's, contract here): each tick a creature moves `speed × tick_dt_s` along its corners in `Vec3d` (straight segments between corners, which lie on the navigation surface's polygons), shortened by Creature AI's blocking rule; after the move its height and position are re-grounded with `SampleNav(position, ground_snap_m)` (this also implements "pushed off navigation → placed back at once"). Corner 0 is the creature's own snapped position; stepping starts at corner 1.
- **Budget split inside Creature AI's 0.5 ms p95 (AC15):** ≤ 6 `TryPath` at the N2 target (≤ 0.05 ms each, ≤ 0.3 ms); ≤ 26 grounding samples (≤ 0.005 ms each, ≤ 0.13 ms); together ≤ 0.43 ms, and the rest (≥ 0.07 ms) is state logic. Roam-point samples count at the same ≤ 0.005 ms ceiling. If N2 or AC15 measurement misses, `path_requests_per_tick_max` is lowered (data) before anything else changes; grounding every other tick is the second lever.
- **Other callers, own budgets (rows in ADR-0007's tick table, added 2026-12-03):** Hunter Escalation ≤ 14 `SampleNav` in one due tick < 0.1 ms (Hunter, Game Feel); Run Flow's refusal check < 0.05 ms p95 per tick and ≤ 0.35 ms in its worst tick (D7); recovery choice < 1 ms per call (D6). Roam points: ≤ 5 `SampleNav` per draw (Creature AI Edge Cases), inside AC15.
- **Markers** (ADR-0007): `Nav.TryPath`, `Nav.HasPathTo`, `Nav.SampleNav`, `CreatureAI.Tick`, `RunFlow.RecoveryCheck`, `AsteroidWorld.ChooseRecovery`.

### D5. The route graph and its bake (TR-asteroid-002; hand-over from ADR-0004)
Built by the same explicit command that bakes the layout ("Star Haul ▸ Bake Layout", ADR-0004 D6), after the creature surfaces:
1. **Player NavMesh, bake-only.** The player route agent type (`player_route`: `capsule_radius` 0.35, `capsule_height` 1.8, `step_offset`, `slope_limit_deg` from `tuning.player_controller`) is **defined by hand in the project's Navigation settings**, like the creature kinds (not created at bake time with `NavMesh.CreateSettings`, so its id is stable across bakes, N9); the bake fails if its radius, height, step or slope differs from `tuning.player_controller`. Build NavMesh data in memory for that agent type from the same `World` sources plus the drop links; add it with `NavMesh.AddNavMeshData` for the bake's queries; remove it after. It is not saved or shipped.
2. **Nodes.** A horizontal grid with spacing `s = route_node_spacing_m ÷ √2` (1.414 m), so every edge including diagonals is ≤ 2 m. For each column, `Physics.RaycastNonAlloc` straight down on `World` collects surfaces (stacked ground gives several); a hit becomes a node if `SamplePosition` on the player NavMesh lands within 0.25 m. Node order is column-major (grid x, then z), then height ascending — so a re-bake gives the same indices (N9).
3. **Edges.** Between 8-neighbours (any layer) when `NavMesh.Raycast` on the player NavMesh between them hits nothing; two-way; weight = 3D length. Each `DropMarker` adds a **one-way** edge from the nearest node at its top to the nearest at its foot, weight = 3D length. No other edges exist, so validation's zone-adjacency rule (Asteroid World R2) reads the graph directly.
4. **Exit distance.** Dijkstra on the reversed graph from the nodes inside the exit volume (or, if none, the nearest node to its centre); each node stores `exit_distance_m`. A node with no finite distance fails the bake (a trap or an island, Asteroid World R6).
5. **Joins.** Seam drilling points, dens, recovery points, zone entrances and the exit volume each record their `route_node`: the nearest node by 3D distance with a clear player-NavMesh line (for a seam, among nodes that pass the reach scene check).
6. **Record.** `route_nodes` (position, `exit_distance_m`), `route_edges` (`a`, `b`, `one_way`) as ADR-0004 D6 fixed, plus `route_grid` (origin `Vec2d`, `spacing_m`) for O(1) lookup. Numbers rounded to 3 decimals; CI re-bake compares nodes and edges by ADR-0004's rules (edges and counts exactly). `limits.layout.route_nodes_max` (proposed 20,000) bounds the record.

**Where bakes run (N9, 2026-12-01).** Every bake — the creature surfaces, the route graph, and ADR-0004 D6's CI re-bake check — runs **in the Unity editor only** (batch mode in CI). The editor's results match a Mono player exactly; an IL2CPP player's route graph differed by one edge (52,769 vs 52,770) with identical NavMesh triangulation, so an editor bake compared against an IL2CPP bake would fail. The player **loads** the baked NavMesh data and the route graph from the record and **never bakes**; ADR-0004 D6's exact compare stays valid because both sides of it are editor bakes.

**Record checks** (plain C#, start-up and CI, ADR-0004 D5): edge lengths ≤ `route_node_spacing_m` except drops; `exit_distance_m` equals a Dijkstra recomputed from the record within 0.001 per hop; every node reaches the exit; R7's coverage (every node within `recovery_spacing_max_m` ÷ 2 walk of a recovery point, multi-source on the reversed graph); F1 from `exit_distance_m`.

### D6. Runtime route queries and the recovery choice (TR-asteroid-006)
Asteroid World builds a `RouteGraph` (`StarHaul.Simulation`) at catalog load: compressed adjacency arrays (forward and reverse), exit distances, and a column index from `route_grid`. All queries are plain C#, zero-allocation, with preallocated arrays.
- **`NearestNode(in Vec3d p)`**: the 3 × 3 grid columns around `p`, nearest by 3D distance, ties to the lower index.
- **`ChooseRecoveryPoint(in Vec3d lastGrounded, ReadOnlySpan<CreatureFact> creatures, int playerId)`** implements F4 exactly. `CreatureFact` (`Simulation` value type: id, position, awake, chasing-this-player) is filled by Creature AI (its chasing set: Noticing, Chasing, Winding up, Stunned or Rising with this player as target, or an awake spitter with the player in range — Asteroid World R7); hunters are included. `walk(p, ship)` is the baked `exit_distance_m` of `p`'s node. `walk(p, n)` is a **Dijkstra from `n` on the forward graph** (the way the player would walk), run with a stamp-reset distance array and a preallocated binary heap, **stopping at the first settled point that satisfies the branch** (both nearest-point branches); the fallback branches use only exit distances and straight distances, so they need no search. Ties to the lower point id.
- Callers: Player Controller's stuck/out-of-bounds placement and Run Flow R11's request, both inside the tick or the request's owner `Try…`; neither calls `IWorldQuery` (F4 uses straight distances to creatures, not paths).

### D7. "Has a path to the player" for Run Flow R11 (TR-runflow-010)
- **Where it runs.** `IWorldQuery` may be called only inside the tick (ADR-0014 D8), and in solo the pause menu is open while the tick is stopped (S&A R9). So **Run Flow computes `recoveryRefused[playerId]` inside its own T9 step, every in-run tick** (at its existing position; no new tick step), and publishes it. The recovery request's owner `Try…` (P6) and the pause menu read that value; because nothing moves while paused, it is exactly the state at the moment of pausing.
- **Candidates.** For each player: awake creatures **with an agent kind** whose horizontal distance to the player is ≤ `recovery_refuse_m` (20 m). Each (player, creature) pair has a cached answer — `HasPath`, `NoPath` or `Unknown` — with the creature's and the player's positions when it was set. An answer is **fresh** while neither has moved more than `nav.fact_reuse_m` (0.5 m) since; otherwise it is stale. A pair that has just become a candidate starts `Unknown`.
- **Reuse of Creature AI's paths (no query).** Creature AI (T5) runs before Run Flow (T9) in the same tick. A creature whose target is this player and whose **latest `TryPath` to this player succeeded** sets the pair to `HasPath` with the positions of that call; it stays fresh under the same 0.5 m rule. This is the same fact `HasPathTo` computes (same snaps, same filter, D3), so chasing burrowers — the common case and the costly one, since the player keeps moving — cost Run Flow nothing. A failed `TryPath` is not reused (it may be "buffer too small").
- **Capped queries, deterministic round-robin.** The 0.5 m cache alone is invalidated every few ticks by the player's own movement, and a cold tick with 26 candidates would cost about 1.5–2 ms. So Run Flow makes at most **`refusal_queries_per_tick_max` (4) `HasPathTo` calls per tick across all players**. The pairs that need one (stale or `Unknown`, not covered by reuse) are served in **round-robin order over (player id, creature id)**, starting just after the last pair served in the previous tick and wrapping; the order uses only ids and a stored cursor, so it is deterministic. Unserved pairs keep their stale answer (or `Unknown`) and are served in a later tick; with 26 pairs needing a query the worst wait is ⌈26 ÷ 4⌉ − 1 = 6 ticks (0.2 s).
- **The refusal.** `recoveryRefused[playerId]` is true if any candidate pair's answer is `HasPath` (fresh or stale) or `Unknown`; it is false only when every candidate's answer is `NoPath`. Unknown counts as refused because a creature that has just come within 20 m almost always has a path; the error lasts at most the round-robin wait. Player Controller's automatic stuck placement is never refused (Run Flow R11). In solo, pausing freezes the answers (nothing moves, no tick runs); a pair still `Unknown` at the pause shows as refused until play resumes.
- **Budget:** < 0.05 ms p95 per tick; **worst tick ≤ 0.35 ms** (4 cold `HasPathTo` calls, 26 candidates, nothing reusable). The worst tick is a row in ADR-0007's tick table (added 2026-12-01) and is measured and reported with AC15. If it misses, `refusal_queries_per_tick_max` is lowered (data) first.

### D8. Hunter rise points and roam points (TR-hunter-003)
Hunter Escalation draws candidates from its own stream (ADR-0005 D6) with integer or correctly rounded geometry only, and for each calls `SampleNav(candidate, rise_sample_m, burrowerKind)`; validity (arc, distance, `rise_safe_margin_m` beyond `IsSafe`, `rise_clear_m` from creatures, "not inside rock" as a horizontal offset limit on the sample) is Hunter Escalation's. Safe ground is never returned because it is not creature navigation (D2). Roam points work the same way with each den's stream (Creature AI R2, Edge Cases). The rise point's `rise_sample_m` is Hunter Escalation's knob (GDD sync).

### D9. Data
A new tuning set **`tuning.navigation`** (owner: Asteroid World; GDD sync), all `restart` unless marked:

| Key | Value | Meaning |
|---|---|---|
| `path_corners_max` | 64 | `PathBuffer` capacity; bake check keeps sampled paths ≤ half |
| `path_requests_per_tick_max` | 6 (`live`) | D4 cap |
| `from_snap_m` | 0.75 | Snap of a creature's own position |
| `target_snap_m` | 1.0 | Snap of a path target (design choice D) |
| `ground_snap_m` | 0.75 | Creature re-grounding after a step |
| `fact_reuse_m` | 0.5 | D7 per-pair cache |
| `refusal_queries_per_tick_max` | 4 (`live`) | D7 cap on `HasPathTo` calls per tick, all players |
| `safe_stripe_width_m` | 1.0 | D2 safe-ground modifier-volume stripe width (replaces `safe_prism_sides` 2026-12-01, N6; Asteroid World Tuning Knobs and Game Data & Tuning still name `safe_prism_sides`: GDD sync pending) |

### Choices taken under standing approval (recommended option each time)
Choices 1–6 are **technical choices** (TD review 2026-12-01): the technical director's review stands for them and they need no designer answer. Choice 7 is player-facing and was **moved to the designer** as design choice E below (confirmed by the designer 2026-12-01).

1. **Scene-loaded Unity NavMesh behind `IWorldQuery`** over own baked graph data (Alternative 1).
2. **No `NavMeshAgent` at all** (closes S&A OQ1's drift item) over a helper agent with `updatePosition` off (Alternative 3).
3. **Safe ground as generated Not-Walkable modifier volumes (`ModifierBox` stripes) in creature bakes** (revised 2026-12-01 after N6: the original prism failed), plus a load check tying it to `safe_radius`, over a runtime area filter or post-checking paths (Alternative 4).
4. **A per-tick cap with an oldest-first deterministic queue** on top of the GDD's stagger.
5. **Route graph on a √2-spaced 8-connected grid from a bake-only player NavMesh**, exit distances by Dijkstra.
6. **Refusal computed in Run Flow's tick step and published**, with a movement-bounded per-pair cache, reuse of Creature AI's fresh paths and a capped round-robin of queries.
7. *(Designer choice — see E below.)* **`walk(p, n)` measured from the player's node to the point** along one-way edges (F4 does not say the direction).

### Design choices (confirmed by the designer 2026-12-01)
Each is player-facing, not settled by a GDD; the recommended option is what this ADR implements. Designer choices (TD review 2026-12-01): A, B, C, D and E (standing-approval choice 7). **All five were confirmed by the designer 2026-12-01 as recommended**; their GDD syncs were applied the same day.
- **A. Rooted creatures and the recovery refusal.** A spitter cannot move, so it has no navigation path to anyone and never refuses Return to a recovery point. *Recommended:* yes (it cannot follow; walking away also escapes it). Alternative: count any awake creature within 20 m. *Confirmed by the designer 2026-12-01.*
- **B. Where creatures can climb.** Creature step height and slope equal the player's (0.45 m, 45°): a creature can follow anywhere the player can walk if its body fits; no "climb a slope it cannot" escape. *Recommended:* equal. *Confirmed by the designer 2026-12-01.*
- **C. One-way drops.** Creatures use the same one-way drops as the player (a drop is not an escape from a chaser). *Recommended:* yes. *Confirmed by the designer 2026-12-01.*
- **D. `target_snap_m` (1.0 m).** How far a player may stand from creature-walkable ground and still count as reachable — it decides when a player on a ledge or in a narrow pit is "unreachable" (the creature follows its last path to the player to its end, or holds where it stands, D3; recovery allowed). *Recommended:* 1.0 m. *Confirmed by the designer 2026-12-01.*
- **E. F4's walk direction (was standing-approval choice 7).** Asteroid World F4's `walk(p, n)` is measured from the player's position to the recovery point, the way the player would walk, so a one-way drop counts only downward: a point the player could reach only by climbing back up a drop is far, however close it looks. *Recommended:* the player's walking direction (D6). Alternative: from the point to the player (the way a rescuer would come). *GDD sync:* Asteroid World F4 names the direction (applied 2026-12-01). *Confirmed by the designer 2026-12-01.*

### Architecture Diagram
```
 EDITOR  Star Haul ▸ Bake Layout (ADR-0004 D6)
   World colliders under layout root ─┬─► NavMeshSurface[burrower] (+ safe ModifierBox stripes Not Walkable, drop links) ─► NavMeshData in scene
                                      └─► player NavMesh (memory only) ─► grid nodes, edges, drops ─► Dijkstra to exit
                                                                        ─► layout.asteroid: nav_agents, nav_safe_radius_m,
                                                                           route_nodes/edges/grid, joins ─► record checks
 RUN (host)  NGO Single load completes ─► HostWorldQuery.BeginRun: filters, NavMeshPath, scratch per kind
   tick T5 Creature AI ── due queue (≤6/tick) ── IWorldQuery.TryPath ──► NavMesh.CalculatePath ─► PathBuffer
                       └─ step corners (Vec3d) ── SampleNav ground snap
   tick T6 Hunter ────── SampleNav ×≤14
   tick T9 Run Flow ──── HasPathTo (≤20 m, cached, T5 paths reused, ≤4/tick round-robin) ─► recoveryRefused (published)
   tick / P6 Try… ────── RouteGraph.ChooseRecoveryPoint (plain C#, no IWorldQuery)
```

### Key Interfaces
```csharp
// StarHaul.Simulation (D8 shapes unchanged; additions marked)
public readonly struct AgentKind { public readonly byte Value; public AgentKind(byte value); }   // ctor added
public sealed class PathBuffer {
    public PathBuffer(int capacity); public int Count { get; } public Vec3d this[int i] { get; }
    internal int Capacity { get; } internal void Clear(); internal void Add(in Vec3d corner);       // added, internal
}
public readonly struct CreatureFact { public readonly long Id; public readonly Vec3d Position;
                                      public readonly bool Awake; public readonly bool ChasingPlayer; }
public sealed class RouteGraph {                       // Asteroid World, built at catalog load
    public int NearestNode(in Vec3d p);
    public double ExitDistance(int node);
    public int ChooseRecoveryPoint(in Vec3d lastGrounded, ReadOnlySpan<CreatureFact> creatures, int playerId);
}
// StarHaul.Authority
public sealed class HostWorldQuery : IWorldQuery {     // nav members per D3
    public void BeginRun(AsteroidLayout layout, in NavigationTuning nav);   // resolves kinds; throws → failed start
    public void EndRun();
}
```

### Implementation Guidelines
- `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink`, runtime `BuildNavMesh`/`UpdateNavMesh` and `UnityEngine.Experimental.AI` **must never** be referenced by a `StarHaul.*` runtime assembly; an EditMode architecture test scans for them.
- Rules **must** reach navigation only through `IWorldQuery`, inside the tick; `NavMesh.*` **must** be called only by `HostWorldQuery` and the editor bake.
- `HostWorldQuery`'s navigation members **must** allocate 0 bytes per call after `BeginRun`; filters, the `NavMeshPath` and the corner scratch **must** be created once per run.
- Creature AI **must** issue at most `path_requests_per_tick_max` `TryPath` calls per tick, ordered by D4's queue; an EditMode test with `FakeWorldQuery` counts calls and checks the order. Run Flow **must** issue at most `refusal_queries_per_tick_max` `HasPathTo` calls per tick in D7's round-robin order.
- When `TryPath` returns false, Creature AI **must** apply D3's fallback (last path to the same target, else hold) and **must never** read partial corners.
- Creatures **must** move only by the Simulation's stepping along `PathBuffer` corners; no transform is moved by a navigation component.
- The route graph **must** be read only from the layout record at run time; the bake-only player NavMesh **must never** ship.
- A changed `safe_radius`, body size or player capsule value **must** be followed by a re-bake; the record checks refuse a mismatch.
- Safe ground **must** be baked with Not Walkable modifier volumes (`ModifierBox` sources), never a closed prism mesh or collider; the built `NavMeshData` **must** be saved as an asset and assigned to `surface.navMeshData`.
- Bakes and the CI re-bake check **must** run in the editor only; a player **must never** bake navigation data or the route graph.
- Navigation allocation **must** be measured in a development player, never in the editor or an EditMode test (the editor allocates per query).
- `FakeWorldQuery` **must** offer a deterministic grid navigation (blocked cells, safe cells, islands, 8-connected A*) so Creature AI, Hunter (AC5–6) and Run Flow (AC12) logic tests run without a scene; `HostWorldQuery` is covered by PlayMode tests on a small navigation test scene.

## Alternatives Considered

### Alternative 1: Own baked navigation data in plain C# (scene-independent)
- **Description**: Export the NavMesh triangulation (or a creature-sized graph) into the layout record and run an own A* with string pulling in `StarHaul.Simulation`.
- **Pros**: Engine-free, testable without a scene, bit-reproducible across machines, no engine-API risk.
- **Cons**: An own A*, funnel algorithm, sampling and per-kind graph pipeline to write, test and keep fast; a much larger record; duplicates what Detour already does.
- **Rejection Reason**: The host always has the scene loaded (ADR-0014 D5), `IWorldQuery` already isolates the rules, and the cost lands on a hobby solo developer. Kept as the **fallback if N1 or N2 fails**.

### Alternative 2: Creatures path on the route graph
- **Description**: Use the player route graph for creatures too.
- **Pros**: One graph, plain C#.
- **Cons**: Sized for the player's body, not a creature's (the arch rule needs both); no Not-Walkable safe ground per kind; corners every 2 m make jagged movement.
- **Rejection Reason**: Violates Creature AI R8 ("baked per creature body") and Asteroid World R9 (the route graph is player walking, "not a creature's navigation").

### Alternative 3: A `NavMeshAgent` per creature as a path helper (`updatePosition`/`updateRotation` off)
- **Description**: S&A R9's permitted helper; call `CalculatePath`/`SetPath` on agents.
- **Pros**: Familiar API (the engine reference's only pattern).
- **Cons**: Agents run their own simulation and avoidance each frame outside the tick, can drift from the Simulation's position (S&A OQ1), and add components and cost for nothing the static API lacks.
- **Rejection Reason**: The static API does everything needed with no agent; removing agents closes the drift question outright.

### Alternative 4: Safe ground excluded at query time
- **Description**: Bake safe ground as walkable and reject paths whose segments cross the circle, or mark it as its own area excluded by the filter.
- **Pros**: `safe_radius` changes need no re-bake.
- **Cons**: Rejecting a crossing path does not find the detour; an area still needs a shape at bake (modifier boxes only); both differ from Creature AI R8's "baked as a non-walkable area".
- **Rejection Reason**: Wrong paths near the safe edge; the GDD names the baked approach and `safe_radius` is `restart`.

### Alternative 5: A run-wide path budget in milliseconds instead of a call cap
- **Description**: Serve due creatures until a `Stopwatch` budget is spent.
- **Pros**: Adapts to machine speed.
- **Cons**: Time-dependent results break determinism (ADR-0005 D7 bans `Stopwatch` in rules).
- **Rejection Reason**: Determinism.

### Alternative 6: Safe ground as a closed Not Walkable prism (tested and failed, N6 2026-12-01)
- **Description**: The original D2: a generated 64-sided prism `Mesh` source circumscribing `safe_radius`, area Not Walkable, added through `NavMeshBuilder.BuildNavMeshData`; fallback a temporary prism `MeshCollider` with a Not Walkable `NavMeshModifier` and `surface.BuildNavMesh()`.
- **Pros**: One source per bake; a smooth polygon edge.
- **Cons**: Recast voxelises surfaces, not solids: the prism's walls and roof become Not Walkable geometry, but the ground inside keeps a walkable top with clearance up to the roof. N6 found 889 of 889 inside probes still on the NavMesh with both the mesh source and the collider fallback — an enclosed walkable island that `SamplePosition` lands on.
- **Rejection Reason**: Does not make safe ground non-walkable. Replaced by Not Walkable `ModifierBox` volumes (D2).

## Consequences

### Positive
- Detour does the pathfinding; the project writes a thin adapter, a queue and a graph bake.
- The Simulation stays engine-free and testable with a fake navigation.
- No agent, obstacle or runtime bake: nothing navigational runs outside the tick.
- The route graph's walk distances are lookups at run time; F4 is a bounded search.

### Negative
- Rules depend on engine navigation data that lives in a scene, not in the fingerprinted record; a stale NavMesh is caught by the bake's staleness hash and CI re-bake, not by the fingerprint (clients never query it, so co-op is unaffected).
- Cross-machine bit-exact replays of creature movement are not promised (same as `Vec3d`, ADR-0004 D4).
- The route graph can be large (≈ walkable area ÷ 2 m² nodes; ~10,000 for 20,000 m²), adding to the record's size and the catalog's load time.
- Unity agent types are project settings edited by hand; a mismatch surfaces at bake or run start, not at compile.

## Risks
- **NavMesh calls allocate or cost more than budget (N1, N2).** Mitigation: Alternative 1 before acceptance; after acceptance, the cap and grounding cadence are the levers (D4).
- **Long paths come back Partial (Detour node pool, N4).** Mitigation: hunters chase toward the player; a Partial long path is `false` and falls back to D3's rule (follow the last path to its end, or hold); the bake check samples the longest paths.
- **Safe ground leaves a sliver or erodes unexpectedly (N6).** *Spike 2026-12-01:* the prism failed (enclosed walkable island); Not Walkable `ModifierBox` stripes passed (0 inside, edge eroded by the agent radius) with assigned, saved `navMeshData` loading in both players. Remaining mitigation: the stripes circumscribe the circle; a coplanar flat Not Walkable mesh per level (also 0 inside in N6, one height only) is the fallback if a level's geometry defeats the volumes; `IsSafe` remains authoritative in rules.
- **Refusal cost (D7).** The 0.5 m cache is invalidated by player movement every few ticks; mitigation is the per-tick cap with round-robin and the reuse of Creature AI's paths; the worst tick is budgeted in ADR-0007.
- **The route graph bake is not reproducible (N9).** *Spike 2026-12-01:* two bakes on one backend are identical (editor, Mono, IL2CPP each), but IL2CPP gives one edge fewer than the editor and Mono (float evaluation reaching a borderline `NavMesh.Raycast`). Mitigation: the hand-defined player agent type and fixed node order; the record bake and the CI re-bake run **in the editor only** (D5), where an exact compare holds; if a check ever has to run under IL2CPP it needs a tolerance rule (positions within a tolerance, edges after node matching) and this ADR is revised.
- **Route graph too large for the catalog load budget (ADR-0007: median ≤ 0.5 s).** Mitigation: `route_nodes_max`; measure at the first bake; fallback to a sparser graph that covers routes only, with nearest-node error documented in F1/F4.
- **Run Flow's sub-step in T9 is read as a tick-order change.** Mitigation: it is Run Flow's own work at its existing position; if the TD disagrees, ADR-0005 D3 gets a one-line amendment.
- **Hunters grow visually with threat level (Hunter R2).** This ADR assumes their collider and navigation body stay the burrower's; a bigger body would need its own kind and bake.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| session-and-authority.md | R9: creatures move by NavMesh path/sample queries; no agent moves; root motion off (TR-session-010); OQ1's NavMeshAgent-drift item | D1 (no agent at all; drift item closed), D3 (static `NavMesh` queries in `HostWorldQuery`); root motion off stays ADR-0008/Presentation's |
| asteroid-world.md | R6, R9: route graph with baked walk distance to the exit; one-way drops; node spacing (TR-asteroid-002) | D5 |
| asteroid-world.md | R2, R9: navigation baked per creature body; safe ground non-walkable; OQ1 scene-loaded vs baked (TR-asteroid-003) | D1, D2 |
| asteroid-world.md | R7, F4: recovery-point choice from walk distance and the chasing set (TR-asteroid-006) | D6 |
| creature-ai.md | R8: kinematic path stepping inside the tick; no agent movement; repath rules (TR-creature-003) | D3, D4 |
| creature-ai.md | R8: `HasPathTo` with safe ground excluded (TR-creature-004); OQ2 | D2, D3 |
| creature-ai.md | AC15: 26 creatures, logic p95 < 0.5 ms per tick; path-request cadence (TR-creature-009) | D4 (cap, queue, budget split, markers) |
| run-flow.md | R11: refusal while an awake creature ≤ 20 m has a path to the player; pit-stuck may return (TR-runflow-010) | D7 |
| hunter-escalation.md | R3: seeded rise point on navigation, outside safe ground, ≤ 14 candidates per tick (TR-hunter-003) | D8, D4 budget |
| perception.md | OQ4: the asteroid scene's physics is loaded on the host during a run (context; TR-perception-003/005 are covered by ADR-0014/0008) | D1 |

**9 TRs covered** (TR-session-010, TR-asteroid-002, -003, -006, TR-creature-003, -004, -009, TR-runflow-010, TR-hunter-003). architecture.md row 11 also lists TR-perception-003/005; the traceability index already marks both Covered by ADR-0014 D8 and ADR-0008 D4, so this ADR only answers Perception OQ4.

**GDD sync:** checked 6 referenced GDDs; no member of `IWorldQuery` is renamed. **GDD sync applied 2026-12-01** (after the designer confirmed A–E; all but the Hunter Escalation item): **session-and-authority.md** R9 "a NavMeshAgent may be used only as a path helper" → no NavMeshAgent is used; OQ1's drift item → closed by ADR-0011 D1. **asteroid-world.md** OQ1 and R9 "how the graph is built is the ADR's" → ADR-0011 D1, D2, D5; R9's record list gains `nav_agents`, `nav_safe_radius_m`, `route_grid`; Tuning Knobs gains `tuning.navigation` (D9). **creature-ai.md** OQ2 → answered; R8 gains the per-tick cap; Tuning Knobs points to `tuning.navigation`; the "path blocked" edge case names D3's fallback (wording only). **asteroid-world.md** F4 names the walk direction (design choice E). **hunter-escalation.md** R3 names `rise_sample_m` (*not yet applied*: this ADR gives no value for it). **run-flow.md** R11: the refusal is computed each tick and published (D7). **perception.md** OQ4 → answered by D1. Design choices A–E were confirmed by the designer 2026-12-01.

## Performance Implications
- **CPU**: Creature AI ≤ 6 `TryPath` + ≤ 26 grounding samples per tick inside its 0.5 ms p95; Hunter ≤ 14 samples < 0.1 ms per due tick; Run Flow refusal < 0.05 ms p95 per tick, ≤ 0.35 ms worst tick (≤ 4 `HasPathTo`); recovery choice < 1 ms per call (rare). All to be measured with D4's markers on the reference machine.
- **Memory**: NavMesh data for one creature kind (expected a few MB at most); route graph arrays (~10,000 nodes: < 1 MB); per-run scratch (64 corners, one path object, one filter per kind). No per-tick allocation.
- **Load Time**: The route graph is parsed with the catalog (ADR-0007: median ≤ 0.5 s) — measured at the first bake. NavMesh data loads with the run scene.
- **Network**: None. Navigation is host-only; creature positions are published data (ADR-0014 D4).

## Migration Plan
No navigation code exists. Record each N1–N11 result in `docs/engine-reference/unity/modules/navigation.md` as it runs (N1, N2, N6, N9 before acceptance). On acceptance: add the remaining ADR-0007 rows (Hunter rise check, Run Flow refusal p95, recovery choice, `Nav.*` markers) by ADR-0007 amendment note — the refusal's worst-tick row was added 2026-12-01 and loses its "Proposed" mark (both done 2026-12-03); mark QQ-07 answered in architecture.md and point its API Boundaries `IWorldQuery` row to this ADR for the navigation members; the GDD sync edits above were applied 2026-12-01; create the burrower and `player_route` agent types in the project's Navigation settings by hand; update `docs/registry/architecture.yaml` (no NavMeshAgent rule, `tuning.navigation`, path cap) with the user's approval; regenerate the control manifest.

## Validation Criteria
- Spike N1, N2, N6 and N9 run 2026-12-01 (`docs/architecture/spikes/2026-12-01-ui-nav-spikes.md`: N1, N2 PASS; N6 FAIL as written, PASS with modifier volumes, folded into D2; N9 PASS per backend, folded into D5); accepted 2026-12-01. The others before the first story that uses each; all recorded in `docs/engine-reference/unity/modules/navigation.md`.
- EditMode: Creature AI with `FakeWorldQuery` never exceeds 6 `TryPath` per tick with 26 due creatures and serves them in D4's order; Creature AI's D3 fallback (follows its last path to the same target to its end, holds without one, retries when due); Run Flow AC12 (15 m refused with a path, allowed without; 25 m allowed); Run Flow's refusal never makes more than 4 `HasPathTo` per tick, serves pairs in round-robin order, reuses a chasing creature's successful `TryPath` without a query, and counts `Unknown` as refused; Hunter AC5–6; F4 examples (Asteroid World AC14) on a fixture graph, including one-way drops and the chased branch; record checks reject a graph with an unreachable node, a long edge, or `nav_safe_radius_m` ≠ `safe_radius`.
- PlayMode (navigation test scene): `TryPath` complete/partial/too-small cases, safe ground never in a corner or sample, a one-way link used only downward; 0 bytes allocated over 10,000 calls **measured in a development player** (the editor allocates per query, N1).
- Creature AI AC15 in the Deep on the reference machine (IL2CPP), with `Nav.*` markers reported.
- CI re-bake of the asteroid, run in the editor (batch mode), matches the committed route graph exactly (ADR-0004 D6; D5 "Where bakes run").
- An architecture test finds no banned navigation type in `StarHaul.*` runtime assemblies.

## Related
- ADR-0014 (Accepted) — D8 owns `IWorldQuery`; this ADR implements its navigation members without changing them
- ADR-0004 (Accepted) — layout record slots, bake command, CI re-bake check; this ADR fills the route graph and navigation build it handed over
- ADR-0005 (Accepted) — tick steps T5, T6, T9 and determinism rules
- ADR-0007 (Accepted) — reference machine and Creature AI's 0.5 ms budget
- ADR-0008 (Accepted) — `World` layer as the bake source; no new layer added
- ADR-0012 (Accepted) — run scene presentation; creature views
- `design/gdd/asteroid-world.md` R2, R6, R7, R9, F1, F4, OQ1; `creature-ai.md` R2, R4, R8, R9, R11, AC15, OQ2; `run-flow.md` R11, AC12; `hunter-escalation.md` R3, AC5–6; `session-and-authority.md` R9, OQ1; `perception.md` OQ4
