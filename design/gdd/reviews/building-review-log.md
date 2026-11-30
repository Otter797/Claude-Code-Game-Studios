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

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L (multi-system integration, six formulas, ADR-0003 and ADR-0001 amendments pending; producer should verify before sprint planning)
Specialists: game-designer, systems-designer, economy-designer, level-designer, qa-lead, unity-specialist, ux-designer; senior: creative-director
Blocking items: 8 | Recommended: 24
Summary: Second review. All ten blockers of the first review are resolved and every number checked (F3 examples, F6 18 / 39, Home Valley 24 / 47 and 28 / 55, step 0.45 less skin 0.035, storms 50 min). What remained were rules that were undefined or contradicted themselves, each with a fix inside the design, so no pillar reopened: the box-based column rule refused the first wall between two structures, R9 read cell shelter that R8 never defined, the overhang footprint was not part of support, the repair refusal contradicted its skip rule, the panel never showed what a partial repair costs, a furnishing could block a doorway, `TryUpgrade` was missing from the Overview, change list, states and ACs, and AC 34 had no oracle. All were revised in this session under the designer's standing approval; a third review decides Approved.
Prior verdict resolved: Yes (all ten prior blockers confirmed fixed by every specialist who checked)
Findings:
- [BLOCKING] R1 / R2 / R4 check 9 / Edge Cases: walls are 0.2 m thick on the edge, so the box-based "one structure per lattice column" refused the first wall on any edge shared with another structure (or a lone stash). Fixed: ownership by socket cells; edge pieces own no column; check 9's overlap refuses a second wall on the same world edge; AC 57. [level-designer, unity-specialist, systems-designer, qa-lead]
- [BLOCKING] R1 geometry: "a doorway always has a clear path" was false; a furnishing could back onto a doorway or stair edge. Fixed: new refusal **Blocks the doorway** (creative director's ruling), stair foot edge takes no wall; AC 58. [level-designer]
- [BLOCKING] R5: the overhang footprint read as a placement check, and the worklist missed upper pieces when a foundation leaves. Fixed: part of support; a leaving foundation re-tests every level of five columns; AC 59. [systems-designer]
- [BLOCKING] R10 / F3: "refused if the first piece can't be paid" contradicted "skip and go on". Fixed: refused only when S is empty. [systems-designer]
- [BLOCKING] R10 / UI: the Repair panel showed the whole repair's cost, not what a partial repair takes. Fixed with ruling 5: instant repair when fully payable (the fantasy's one swing), the panel only for a partial repair with "This repair: [cost], fixes N of M"; AC 33, 48. [ux-designer, game-designer, creative-director]
- [BLOCKING] R8 / R9: R9 asked whether a cell is sheltered; R8 defined shelter for pieces only. Fixed: `IsCellCovered`, edge pieces sheltered only with both cells covered, eaves allowed as intended mastery (ruling 1); AC 60. [game-designer, systems-designer]
- [BLOCKING] Overview / R6a / R13 / States / ACs: `TryUpgrade` was not named in the Overview ("exactly what ADR-0003 names"), had no Malformed step, no *type changed* change-list entry, no state row, no shared-AC coverage. Fixed in-doc (signature `TryUpgrade(pieceId, type)`); ADR-0003 and Session & Authority are cross-doc. [game-designer, qa-lead, main review]
- [BLOCKING] Acceptance Criteria: AC 34 restated the rule with no oracle and never hit skip-and-continue; the hammer rack's container had no AC. Fixed: AC 34 with fixture ids and three cases, 34b repair order, AC 21 and 40 cover the rack. [qa-lead]
- [RECOMMENDED] R12: readiness counted unexposed pieces. Fixed: `IsHomeReady` = `SimulateStorm(max_storm_strength).fallen` empty (ruling 3); container pieces in Storms' ready line. [systems-designer, game-designer]
- [RECOMMENDED] R2: "the save shape is unchanged" was false; ADR-0003 lacks `nextStructureId`, the edge field and lattice anchors. Sentence struck; amendment is OQ 21 (cross-doc, save schema: not applied). [unity-specialist]
- [RECOMMENDED] R1 / R2: structure frame, axes (local y = world z), negative indices, only N and E stored, S / W normalised on load, edge rotation 0 or 2. Fixed; AC 55. [level-designer, unity-specialist, game-designer]
- [RECOMMENDED] F3 / R10: float `repair_share` with ceil and a float ratio sort. Fixed: integer percentage and LCM denominator, cross-multiplied order; AC 62. [unity-specialist, systems-designer]
- [RECOMMENDED] R7: StormResult lists in ascending id; `SimulateStorm` reads through one read-only view. Fixed. [unity-specialist]
- [RECOMMENDED] R4: an Upgrade target only when the ray hits the stick piece; guest ghost waits on the ADR-0001 amendment. Fixed. [game-designer, unity-specialist]
- [RECOMMENDED] R6a: "Stick piece not refunded" on the ghost; no-refund kept (ruling 4); remove-and-replace loophole logged as OQ 22. [ux-designer, economy-designer, game-designer]
- [RECOMMENDED] Edge Cases / F4: repair-then-remove gets amber's full ore back; stated as intended. OQ 14 closed as accepted (ruling 6). OQ 13 stale text fixed. [economy-designer]
- [RECOMMENDED] Hammer rack on open ground is emptied by every storm: ghost warns Not sheltered, not refused (ruling 7; a hammer is always craftable, Crafting R3); AC 61. [game-designer]
- [RECOMMENDED] F5 constraint needs Home Valley's ±0.10 margin; `level_height_m` minimum 2.8 for a lintel; `build_reach_m` note corrected; `step_offset` live re-check; `max_home_pieces` below a saved count; foundation box thickness; wall corner post; furnishing inset. Fixed. [systems-designer, level-designer, unity-specialist]
- [RECOMMENDED] UI: Upgrade ghost and event row, held-pieces outline pattern, asset count 16, Build-mode refusal at home shown, Repair panel sources and fallen count, rubble clearing rule. Fixed. [ux-designer]
- [RECOMMENDED] AC hygiene: AC 8 lower bound, 18 / 19 with upgrade and Paused, 37 with upgrade, 45 typed Integration, 52 split, 54 split, 56 Config/Data. Fixed. [qa-lead]
- [RECOMMENDED] OQ 23: split `fallen` into by-damage and by-support (changes Storms). Open. [game-designer]
- [RECOMMENDED] OQ 5: rubble saved (save schema). Open, not applied. [game-designer]
- [RECOMMENDED] OQ 15 (upkeep bound F7) and OQ 3 (reference home) are real Milestone B gates (a 3 × 3 three-level stick home's strong-storm repair is about 56% of the valley's sticks). Open. [economy-designer]
- [RECOMMENDED] Not applied: AC 49 as a table, cost-sourcing order and same-tick double-place ACs, 45° facing tie AC, damaged-piece outline (OQ 20). [qa-lead, ux-designer]
Specialist disagreements and the senior calls:
- Save shape: unity-specialist BLOCKING; creative director downgraded to a gate on the ADR-0003 amendment (only the false sentence was in-doc).
- Eaves: allowed as mastery (an exposed roof replaces an exposed wall).
- Doorway refusal: new string Blocks the doorway over reusing Something is in the way.
- Upgrade refund: game-designer and ux-designer suggested refunding the stick piece; creative director kept the designer's no-refund decision.
- Repair panel: game-designer's instant repair adopted, which also shrank ux-designer's panel-cost blocker to the partial panel.
Note on the receipt: building.md is stamped with its reviewed version (git HEAD at review start), not the revised file, so the next run sees it CHANGED and re-reviews in full.
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/stash.md f792abfdd3ea568c45e5366be760c5c3aa98beb7
Reviewed-Content-Hash: design/gdd/home-valley.md a74bada785b566666db6657e6b7441930a63b4b5
Reviewed-Content-Hash: design/gdd/input.md 82f87971d6c90c60a050e5f510633edd1019c4c3
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/player-controller.md 0f85e7494d31467a284d6b812ab01953d8bb14f5
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 8664f4f4dbdbd727b4352c77dae3bbba2c14239e
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md f073a861d32476783d3e5897064dd54227ea7afd
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 38a06bc68980bfbc10ae12294841710fe00ddc05
Reviewed-Content-Hash: design/gdd/crafting.md 02b5585f29d47b4ad172dd108ea4a5ca26d7dc8e
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L (multi-system integration, six formulas, ADR-0003 and ADR-0001 amendments pending; producer should verify before sprint planning)
Specialists: none (lean); narrow re-review chosen by the designer to end the loop of full reviews
Blocking items: 0 | Recommended: 3
Summary: Narrow scope: (1) are the second review's eight blockers resolved, (2) does any MVP rule contradict another design doc or make the system unbuildable. Both clean. Every fix is in the doc with an AC, and the AC oracles check out by hand (34: 1 rock 2 stick, roof only, refused Not enough Stick; 34b: 9, 3, 7, 4; 59: only the (2, 0) floor falls; F6 22 / 47, F3 2 / 8 and 2 / 5). The cross-doc fixes owed by the second review are applied in Session & Authority, Home HUD & Panels, Tools & Gear, Storms, Ore & Item Economy, Home Valley (3.1 m margin, strip kept clear, Keep the landing spot clear), Player Controller (`step_offset` restart-only) and the registry (`level_height_m` 2.8 to 4.0).
Prior verdict resolved: Yes (all eight)
Findings:
- [RECOMMENDED] Tuning Knobs / Dependencies: stale "`step_offset` is live" and "cross-doc pending" notes for Storms and Home HUD. Fixed here.
- [RECOMMENDED] Home Valley R1 (other doc): "half of Building F5's ±0.20 m budget"; F5's window is −0.15 / +0.20 m. Wording only; ±0.10 fits. Not applied (not this doc).
- [RECOMMENDED] OQ 21 (ADR-0003 amendment: `nextStructureId`, edge field, lattice anchors, `TryUpgrade`) and OQ 2 (ADR-0001 replication) stay technical-director items before the first save / Building story; OQ 3 and OQ 15 stay Milestone B gates. Open questions, not blockers.
Reviewed-Content-Hash: design/gdd/building.md f7f0d8799c6d28f59cdf52778ce9aa6c6b2cbaa3
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/stash.md 0005c5eb9bb8b71772b791b0e30a9fb5601f0b64
Reviewed-Content-Hash: design/gdd/home-valley.md 931c7a46e462cad3794b626404570742e503d74b
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md b5941fa11434ad90ee507b0c190b4616b9423b31
Reviewed-Content-Hash: design/gdd/tools-and-gear.md d7f3f9a8acf5a24d77a35f73f4759ca4eeb0a4ca
