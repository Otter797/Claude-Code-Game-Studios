# Review Log: Home Valley

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, level-designer, qa-lead, creative-director (senior)
Blocking items: 12 | Recommended: 16
Summary: The design holds (spots that regrow, a dormant valley, "it always comes back" serve Pillar 3), but it had correctness and geometry errors and one definition gap. R5, the load clamp and AC 19 left out the ×1000, so read literally every load refilled the valley. F3 sized the guarantee for one repair, while the concept promises a flattened home rebuilt. The 8° building ground broke Building F5's ±0.20 m foundations. The ship, its ramp and the player could not fit a 4 m clearance at the ground's edge, which also could not frame the ground at FOV 70. Rulings: flattened rebuild (24 rock, 47 stick) from catalog costs, with stick yield 5 and a reserve check (F6); spots at least 5 m out; the load clamp uses the range top (3,600 s); deterministic regrow jitter of 0 to 25% shorter; a corner landing pocket outside the building ground with ±40° framing; arrival facing toward the home rejected for the MVP; depletion-scaled regrowth deferred as scope. Revisions applied in the same session (status In Review); a re-review in a fresh session decides Approved.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Core Rules R5 / Edge Cases / AC 19: `clock + regrow_s` without ×1000; read literally, the load clamp refills the valley on every load
- [BLOCKING] Formulas F3: rebuild need is one repair (Building F6), not a flattened home rebuilt as the concept and Player Fantasy promise; provisional 40/40 stale
- [BLOCKING] Formulas F3 / F6 (new): F3 assumes a full valley; no reserve for a home just spent and then flattened; sticks were 76% spent by the first home
- [BLOCKING] Core Rules R1: 8° slope allowance breaks Building F5 (±0.20 m); flatness must be a height tolerance
- [BLOCKING] Core Rules R3: ship plus ramp plus player cannot fit a 4 m clearance; the clearance at the ground's edge could be walled in; the player was placed on the ship
- [BLOCKING] Core Rules R3 / Game Feel / AC 22: framing the ground from its edge needs 180° of view; the 90° storm allowance falls outside the frame
- [BLOCKING] Core Rules R3 / R6: Player Controller R9 picks "nearest" while R3 picks "first free"; bounds shape and top undefined
- [BLOCKING] Core Rules R5: `TakeFromSpot` with n ≤ 0 undefined (n = −1 raises `remaining` above `yield`)
- [BLOCKING] Edge Cases: the load clamp contradicts "a patch changing `regrow_s` recalculates nothing"
- [BLOCKING] Acceptance Criteria: AC 27 expected 320.7 (is 320.84); story types not the studio set; one refusal fixture for about ten validation rules
- [BLOCKING] Acceptance Criteria: AC 19 undecidable until the clamp rule is settled; missing "not Full without `regrow_at`" case
- [BLOCKING] Core Rules R4: spot minimum 1 m lets a spot under a one-cell overhang be gathered through a wall (Game Feel said 5 m)
- [RECOMMENDED] Formulas F4: d_hop 8 and d_home 30 impossible for 24 spots around 81 × 60 m; maximum "about 7,000 s" wrong; t_pick and v_walk ranges disagree with Gathering F2 and Player Controller; T is a lower bound
- [RECOMMENDED] Core Rules R5: order of `RegrowTo` and takes in one tick undefined
- [RECOMMENDED] States: Full invariant and load sanitising (remaining = yield, negative, NaN); no mid-run load; requests while Dormant; menu view while Not loaded or Dormant
- [RECOMMENDED] Core Rules R5 / F5: synchronised regrowth after a strip is the bursty refill the Tensions table rejected
- [RECOMMENDED] Visual/Audio / Game Feel: regrowth never taught to a new player
- [RECOMMENDED] Edge Cases: idle-to-refill and run-to-refill missing from the degenerate checks; the worst-case tail not stated
- [RECOMMENDED] Core Rules R4: gather spots indistinguishable from scenery rocks and sticks
- [RECOMMENDED] Game Feel: the 50 m target can never bind; no coverage rule for "both kinds on every side"
- [RECOMMENDED] Core Rules R1 / R6: rim cross-section unspecified; "jump off a built roof" stale (no jump in the MVP); kill height without margin
- [RECOMMENDED] Core Rules R9: menu view geometry and the no-profile title screen unspecified
- [RECOMMENDED] Later-tier additions: seed spots typed as `material`; "stream banks" with no water in R1 / R10
- [RECOMMENDED] Dependencies: statuses "Not written" for designed docs; Farming missing; Tensions table and clearance rationale still treated the launch point as open; OQ 5 and 6 stale
- [RECOMMENDED] Acceptance Criteria: AC 7, 15, 16, 17, 21, 22, 24, 29, 30 need defined setup, injected clocks, numbers or methods; Performance line unmeasurable
- [RECOMMENDED] Acceptance Criteria: rules without criteria (props-free ground, first profile start, no position saved, pause and settings menu views, R10, seed spots)
- [RECOMMENDED] Formulas F3: float rounding in `ceil(need × margin)`; F1/F2 "8 to 100 spots" not enforced by any validator
- [RECOMMENDED] Formulas (not assessed, no data): valley rock may cap how fast amber building pays out; needs ochre per run from Economy
Specialist disagreements and rulings (creative-director):
- Rebuild need: repair set 12/22 (systems-, level-designer: valley over-provisioned) vs flattened rebuild (game-designer). Ruled flattened; over-provisioning withdrawn.
- Load clamp: against current `regrow_s` (qa-lead) vs against the range top (systems-designer). Ruled range top.
- Arrival facing toward the home's centroid (game-designer) vs fixed corner framing (level-designer). Ruled fixed corner framing for the MVP.
Revisions applied 2026-11-29 (same session, autonomous): all items above except depletion-scaled regrowth (scope, OQ 13) and the cross-doc changes listed in OQ 6, 11, 12 and 14.
Reviewed-Content-Hash: design/gdd/home-valley.md 299bbd1ad70bf522b9c50cf47356cbdcb41cc931
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/building.md 70732ad6557a0fd58b5af8e9666413580ba21298
Reviewed-Content-Hash: design/gdd/crafting.md 6955747dd182c29dd8b8b33ec2b7fa40bd1b0c70
Reviewed-Content-Hash: design/gdd/gathering.md e97e73bbcc6ee531a5e47c779354f1a5baa94ada
Reviewed-Content-Hash: design/gdd/farming.md e0f6d8ec03567ac75bbae4a8d0b1582e5c1d8846
Reviewed-Content-Hash: design/gdd/run-flow.md 7844b6e031bd5275fc28d17434d83eee93f31e6b
Reviewed-Content-Hash: design/gdd/player-controller.md dd111f4519cb64e1b06fd5e82495a51a33982695
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, level-designer, qa-lead, creative-director (senior)
Blocking items: 8 | Recommended: 15
Summary: Re-review. The first review's fixes hold (×1000 and load clamp, n ≤ 0 fault, request-then-regrow order, ±0.10 m flatness, 5 m spots, F4 range and examples, catalog sums 24/47 and 28/55 all verified). Eight blocking items, all fixable in this doc: the landing-pocket fix made the arrival framing unbuildable (spawn 5–10 m out facing the diagonal cannot hold the 81 × 60 m outline within ±40°, no pitch, the rise breaks the 10° margin) and the menu view put the ship in front of the near corner; FNV-1a jitter clumps neighbouring ids into ~6 refill bursts; the spot-count rule contradicted itself; `TakeFromSpot` lacked its clock; AC 15, 23 and 33 could not be run as written. The stash-in-rebuild-set question goes to the designer (OQ 15); data-driven rebuild sets are reported to Building and the registry (OQ 16). Revisions applied in the same session (status In Review); a further re-review in a fresh session decides Approved.
Prior verdict resolved: Yes (all first-review items hold), with new defects introduced by the R3 landing-pocket fix
Findings:
- [BLOCKING] Core Rules R3 / Game Feel / AC 25: spawn 5–10 m out facing the diagonal cannot frame the outline within ±40° (84° span at 5 m); 2–3 m rise breaks the 10° margin; no pitch; 4:3 fails at 60°; "plus one 3 m cell" shape undefined; "any home in frame" false
- [BLOCKING] Core Rules R9 / AC 26: menu view opposite the storm lines camera, ship and near corner up (ship hides the corner); menu FOV undefined; no geometry criterion
- [BLOCKING] Formulas F5 / AC 15: FNV-1a gives ids differing in the last character u within ~0.06, so spots regrow in clusters (bursty refill the Tensions table rejected); AC 15 could not catch it
- [BLOCKING] Formulas F1 / Tuning Knobs Layout facts / AC 1: validator range 8–100 vs "24 validated" vs AC 1 refusing 23
- [BLOCKING] Core Rules R5: `TakeFromSpot(spotId, n)` had no clock argument though rule 3 and Dependencies need it; n<1 vs Empty precedence undefined
- [BLOCKING] Acceptance Criteria AC 15: needed an id hashing to u = 0.5 and the unbaked layout
- [BLOCKING] Acceptance Criteria AC 23: "reload without a new save point" impossible when a save point follows each take
- [BLOCKING] Acceptance Criteria AC 33: leading question, no session length (refill needs ≥ 7.5 min); not usable as a gate
- [RECOMMENDED] Later-tier additions: root spots "along the stream banks" stale (Farming R2: meadow edges)
- [RECOMMENDED] Open Questions 6 / Cross-References: Building F6 now matches (18/39); Building uses a world-aligned lattice (R2), not a per-structure grid
- [RECOMMENDED] Core Rules R5: numbered list broken by the Invariant and session-check paragraphs
- [RECOMMENDED] Formulas F5: `pct / 100` integer-division risk
- [RECOMMENDED] Formulas F3: F6 dominates F3 below 200% margin (unstated); boundary text "need over 2,000" vs need range
- [RECOMMENDED] Formulas F6: "Why" described the wrong case
- [RECOMMENDED] Formulas F4: minimum 1.25 s not 0; d_home 50 m example low (~75 m, T ≈ 128.5 s); reconcile with Gathering's conservative t_pick
- [RECOMMENDED] Formulas F3 / F6: rebuild and onboarding sets fixed in docs, not data (cross-doc, OQ 16)
- [RECOMMENDED] Edge Cases: duplicate spot ids in a save unhandled
- [RECOMMENDED] Game Feel: "a full spot visible from anywhere on the ground" contradicts 25 m pile readability; 57 m target unvalidated
- [RECOMMENDED] Core Rules R7: the storm bearing is not a projectable point
- [RECOMMENDED] Core Rules R6: walkable land beyond the crest inside the bounds box
- [RECOMMENDED] Acceptance Criteria AC 4: "both kinds on every side" undefined; wrong story type; props-free ground uncovered
- [RECOMMENDED] Acceptance Criteria: split AC 1 by rule, rock coverage, "side"; fixture catalogs and F6 boundaries for AC 29–30; AC 21 regrow_at for remaining −1, NaN/negative, already due; AC 19 Integration; split AC 24; AC 27, 35, 36 precision; Performance line Integration and pending
- [RECOMMENDED] Acceptance Criteria: rules without criteria (bilinear height and datum, margin slope and step, rim height, R6 box, R9 geometry, patch shrinking the ground, a spot filling under the player)
Specialist disagreements and rulings (creative-director):
- AC 15 band: lower bound unreachable (systems-designer) vs inclusive band still correct (qa-lead). Both right; half-open (450,000, 600,000] adopted.
- Add `piece.stash.stick` to the rebuild set (game-designer; need 28/55, all checks pass): recommended by the creative director but a designer decision touching F3, AC 29–32, the registry, Building and Crafting. Logged as OQ 15, not applied.
- Severity: `TakeFromSpot` clock BLOCKING (interface contract contradicts Dependencies and AC 11); stream-banks wording RECOMMENDED (already routed to OQ 12).
Revisions applied 2026-11-29 (same session, autonomous): every item above except OQ 15 (stash in the rebuild set, designer) and OQ 16 (data-driven sets, cross-doc). Cross-doc follow-ups: the registry's rebuild_gather_time and Crafting's notes quote "about 115 s" (now about 128 s with d_home 75 m).
Reviewed-Content-Hash: design/gdd/home-valley.md 4704ac6d1e02aa60dfc744e2f8d9dc80125f7aa3
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/crafting.md 02b5585f29d47b4ad172dd108ea4a5ca26d7dc8e
Reviewed-Content-Hash: design/gdd/gathering.md dfa6dfab38ca0e60004bbed9ebff284cc79e5623
Reviewed-Content-Hash: design/gdd/farming.md f5e36fb976c39bd72619b4e91ad6cad5196c91ab
Reviewed-Content-Hash: design/gdd/run-flow.md 409820afad4301bd05b04406a1bdb794569bfeff
Reviewed-Content-Hash: design/gdd/player-controller.md cc684ebc90920283df166ede8dccfc5d68951370
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review, scoped by the designer to two questions: are the previous entry's eight blocking items resolved, and does any MVP rule contradict another doc or make the system unbuildable? The freshness check showed the doc and registry changed, which would call for a full review; the designer's narrow scope was applied instead. All eight items hold: the R3 framing was recomputed (spawn 12–16 m on the corner bisector, outline span 77.5° to 74°, within ±40°; the nearest corner is about 17° down, inside the −12° pitch's frame); R9 has a fixed 60° FOV, a 30° bearing offset and a geometry check in AC 26; F5 adds `fmix32`; F1, R4 and AC 1b agree on 8 to 100 spots with 24 authored; `TakeFromSpot` takes `clockMs` and checks the n < 1 fault first; AC 15, 23 and 33 can be run (AC 33 is advisory). The designer's decisions (stash in the rebuild set: 28/55; `set.rebuild` and `set.onboarding` records) show up consistently in F3, F4 (143.4 s), F6 and AC 29–31, and match the registry, Building, Crafting, Gathering, Run Flow (spawn 12–16 m), Player Controller (the place's pitch) and Game Data & Tuning (kind `set`).
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Acceptance Criteria AC 6: named the refusal "Blocks the arrival point" instead of R2's and Building's "Keep the landing spot clear". Fixed in this session.
- [RECOMMENDED] Core Rules R3: the ±40° framing is promised at 4:3 only for the default 70° FOV; at 4:3 with 60° (±37.6°) the outline's ends fall outside. Note it, or cap 4:3 FOV in Menus & Settings (Open Question, not blocking).
- [RECOMMENDED] Acceptance Criteria AC 1c: the 40.1° refusal fixture names only an outline point; add the storm horizon point.
Reviewed-Content-Hash: design/gdd/home-valley.md 931c7a46e462cad3794b626404570742e503d74b
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/building.md 65636a731fba0b4297b6b69f156834da3113c713
Reviewed-Content-Hash: design/gdd/crafting.md 2177b99f929f5b4bc6650c9668b4ddef2c1dda95
Reviewed-Content-Hash: design/gdd/gathering.md e9a3754ee008b91efe8835b6179482bfa2d65a8e
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/player-controller.md d09c411a88cf16e7cdbf12aa1718321c9d532130
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 4583c9b9302e41befe16c48443e478c2d086b240
