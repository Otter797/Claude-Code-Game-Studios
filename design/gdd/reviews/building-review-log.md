# Building — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L (multi-system integration, six formulas, one ADR-0001 amendment already pending; producer should verify before sprint planning)
Specialists: game-designer, systems-designer, economy-designer, level-designer, qa-lead, unity-specialist, ux-designer; senior: creative-director
Blocking items: 10 | Recommended: 14
Summary: The core matches the pillars: a home model on a socket grid that never consults physics, a shelter rule a player can check by walking round, a cap of one damage step per storm and a CI-enforced one-storm guarantee. Four gaps blocked implementation. Storms clears containers after the cascade while Building and Stash promise the opposite. Storms' preview had no defined interface. There was not enough geometry to build an overlap test. Amber repair broke the `per_storm` band, so amber cost more upkeep than stick. All of these, and the stale F6 and texts, were revised in this session under the designer's standing approval; a re-review decides Approved.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R7 / Edge Cases / AC 21: Storms R6 step 3 clears containers via `IsSheltered` after the cascade, contradicting "exposure fixed before damage" (Building, Stash). Fixed here: a start-of-storm snapshot returned as `StormResult.shelteredAtStart`; Storms must read it (cross-doc).
- [BLOCKING] R7 / Interactions: Storms' `Preview` wants a home-model copy that Building did not offer. Fixed here: a pure `SimulateStorm(strength)`; `ApplyStorm` = Simulate + commit; AC 31 checks they are equal.
- [BLOCKING] R1 / R2 / R4: no piece geometry, free anchors at any yaw, no same-structure overlap, no capsule definition. Fixed here: geometry table, anchors on a world-aligned 3 m lattice, one structure per lattice column, shared roof and floor plane, capsule test for every player.
- [BLOCKING] R3 / R4: stairwells left no headroom, and the check read the wrong socket (R4 vs AC 13). Fixed here: both ceilings open, reverse checks, inner and landing edges, no stairs at the top level.
- [BLOCKING] R2 / R8: an open-ground stash enclosed by another structure's roof read Not sheltered (a loss trap), and R2's "foundation later placed under it" contradicted the overlap check. Fixed here: refused placements, so a column belongs to one structure.
- [BLOCKING] F3: amber repair after a strong storm cost 0.33 to 1.28 runs (band 0.25). Fixed here: per-piece `repair_basis`; amber is repaired against its stick twin in valley materials.
- [BLOCKING] R9: inner walls were always exposed, so upkeep grew with every room (anti-pillar). Fixed here: an edge piece is exposed unless both of its cells are sheltered.
- [BLOCKING] R4 / States / UI: the ghost snapped only to sockets where the piece fit, yet showed refusals; cost was excluded from "fits"; refusal names mismatched ("Blocks the arrival point"); Remove had no targeting rule. Fixed here.
- [BLOCKING] F6 / AC 30: superseded by Home Valley F3 and F6. Fixed here: F6 publishes the reference shelter list (rock 18, stick 39).
- [BLOCKING] Acceptance Criteria: wrong story types (18, 19, 21, 25), untestable AC 31 and AC 29, bundled AC 32, and no coverage of check order, the session gate, Malformed, cascade order or stair shelter. Fixed here: rewritten as ACs 1 to 51.
- [RECOMMENDED] R10: all-or-nothing repair let one missing material block every repair. Fixed here: partial repair in a fixed order; this reverses logged decision 8 and is reported.
- [RECOMMENDED] R12: ready ignored amber's extra durability. Fixed here: ready means no piece would fall to a max-strength storm.
- [RECOMMENDED] F5: only the corners were sampled; per-structure tops; drop limit exactly at `step_offset`; stale 8° text. Fixed here: `H_ref` plus nominal, every sample under the footprint, max drop 0.40.
- [RECOMMENDED] R5: overhangs could step out a cell per level; locality was vaguely worded. Fixed here: overhang counted from the ground footprint, and a worklist fixpoint.
- [RECOMMENDED] Later tier: item-backed pieces could be destroyed or block repair. Fixed here: never damaged, always returned.
- [RECOMMENDED] R11 vs Input: Pause/Back, and "no panel opens from Build". Fixed here.
- [RECOMMENDED] Tuning: `max_damage_per_storm` was live, so F2 could be bypassed. Fixed here: restart, and F2 also checked at load.
- [RECOMMENDED] Summary / Dependencies / OQ 1: stale "valley's 3 m grid", downstream "not written", OQ 1 now answered. Fixed here.
- [RECOMMENDED] OQ 13 (scope, designer): upgrade in place. Not applied.
- [RECOMMENDED] OQ 16 (save shape, designer + Save & Load): `nextStructureId` and a canonical edge key. Not applied.
- [RECOMMENDED] OQ 14: refunds let a player "strike the tent" before a storm. Open.
- [RECOMMENDED] OQ 15: storm upkeep in valley time is unbounded (F7 check). Open.
- [RECOMMENDED] OQ 3: amber is about 0.33 runs per wall; publish a reference home for `ceiling_runs`. Open.
- [RECOMMENDED] OQ 17, 19, 20: decor sockets, trade post fragility, finding damaged pieces. Open.
Specialist disagreements and the senior calls:
- Roof falls in the same storm: emptying the stash vs start-of-storm protection. Creative director: protect (Pillar 2's readable choice). Applied.
- Enclosed open-ground stash: count cross-structure cover vs refuse. Creative director: refuse. Applied (one structure per lattice column).
- Amber repair: `repair_share_amber` vs valley-material basis. Creative director: valley-material basis, since rounding up would still charge gild. Applied.
- Upgrade in place: the game-designer called it BLOCKING; the creative director rated it a designer scope decision (walls can already be swapped one at a time). Left to the designer.
Note on the receipt: building.md is stamped with its reviewed version (git HEAD at review start), not the revised file, so the next run sees it CHANGED and re-reviews in full.
Reviewed-Content-Hash: design/gdd/building.md 70732ad6557a0fd58b5af8e9666413580ba21298
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/storms.md b8a752164a9e6df5d4ce308dc37edf74d4beae70
Reviewed-Content-Hash: design/gdd/stash.md 54af9cdc5163841f8432c17a3e9f9339e03c12b2
Reviewed-Content-Hash: design/gdd/home-valley.md 311d6647b0d28c792061af43e544a600ac6db5b7
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/player-controller.md dcb8b6eff049d9e5ccaeb0fe1b730a8b9441c6cc
Reviewed-Content-Hash: design/gdd/first-run-guidance.md b55b24445146559a9708db11c33951d442d4c138
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 08531e2c8175021401b5468060182876b1c39337
