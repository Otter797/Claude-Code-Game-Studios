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
