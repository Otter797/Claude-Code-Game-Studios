# Gate Check: Systems Design → Technical Setup (re-run r2)

**Date**: 2026-11-30
**Checked by**: gate-check skill (run by a subagent under the designer's standing approval; report write only)
**Config**: review_mode full, workflow full, qa.level full, team.size studio, performance.enforce warn (default), no system_overrides
**Current stage**: Systems Design (`project.yaml`, `production/stage.txt`), not changed by this run
**Previous run**: `2026-11-30-systems-design-to-technical-setup.md` (CONCERNS, 7 concerns). Concerns 1 to 4 were worked in `cd1c5d4`, `515dfe4` and `215b2a5`; concerns 5 to 7 were not.

### Required Artifacts: 3/3 present

- [x] `design/gdd/systems-index.md`: Status "Approved for MVP (2026-11-30)", 24 MVP rows (1 to 24) all Approved, Milestone A (1 to 15) and B (16 to 24).
- [x] All 24 MVP GDDs exist with an APPROVED latest review in `design/gdd/reviews/` (unchanged since the previous run; no review was reopened).
- [x] Cross-GDD review reports: latest `gdd-cross-review-2026-11-30-r3.md`, verdict CONCERNS, no blockers, `Focus: since-last-review` with consistency, design-theory and scenario passes all run on the changed set (not a one-pass focus run).

`artifact-check.sh --phase systems-design`: review-all-gdds PRESENT (3); design-system, design-review and consistency-check NO_CHECK. The first two were checked against the index statuses and review logs; consistency-check is optional.

### Quality Checks: 5/7 passing

- [x] All MVP GDDs have 8/8 sections (`gdd-structure-check.sh`: 34 GDDs, no ABSENT, no PLACEHOLDER); no MAJOR REVISION NEEDED verdict.
- [x] `/review-all-gdds` verdict not FAIL (r3: CONCERNS).
- [ ] **Cross-GDD issues resolved or explicitly accepted: NOT YET.** r2's 17 warnings: 14 resolved. Carried on purpose and not accepted: D6, S5, S2-ADR, and the stash-radius knobs Info item. r3's new W1 to W3 were fixed in `215b2a5`; no `/review-all-gdds` has re-checked that diff, but the technical director read it and found all three applied with no regression, and spot-checks here confirmed W1 (Mining L352 to L354, L452, AC 16), W2 (Pack L806, Stash L619, Economy L1293, Player Controller L1168 all Hard) and W3 (Pack at Core #5).
- [x] Dependencies mapped and bidirectionally consistent: r3's parser (index = Hard upstream rows for all 24, every edge listed back, no Hard cycle); W2 strength mismatches and W3's backward layer edge fixed in `215b2a5`.
- [x] MVP priority tier defined.
- [ ] **No stale references: minor gaps.** `game-concept.md` Next Steps L429 (tension retest) and L430 (`/design-system`) are unchecked, but both are done. `systems-index.md` Next Steps L452 to L453 (design MVP systems, run `/design-review`) are also unchecked though done. r3 Info items still open: Asteroid World F1's "turn back now and you will make it" has no pointer to Oxygen F4's hunter caveat; Perception R1's noise table does not say "an awake creature".
- Performance: no budgets or profiling data. Not required at this gate; `warn` keeps them informational.

`docs/consistency-failures.md` does not exist, so no recurring patterns were carried.

## Director Panel Assessment (4 of 4, workflow full; spawned in parallel)

**Creative Director: READY.**
- Pillars and core fantasy intact. D2 fixed honestly (Oxygen F4 says terrain, not hunters; the full-pack level-3-hunter walk home is a Milestone B playtest item). D4 now quotes the anti-pillar. The sleeping-creature rule runs through Mining's rule, edge case, Visual/Audio row and AC 16.
- If the D2 playtest fails, keep Pillar 2: surface the hunter in the low-oxygen warning or soften Asteroid World F1's promise; do not widen the margin until the sting goes.
- D6 stays a playtest watch item; add it to the Milestone A playtest criteria beside the D2 check.
- Process note: run `/review-all-gdds since-last-review` early in Technical Setup to cover `215b2a5` before `/create-architecture` uses the layer order.

**Technical Director: READY.**
- C10 to C13 fixed; the graph is fit to order architecture layers from. Read the `215b2a5` diff: W1 to W3 applied, no regressions (W1 now tested twice, Mining AC 16 and Creature AI AC 23, which agree).
- Technical Setup work, none blocking entry: the tick-order ADR (S2-ADR, S5) before Pre-Production; ADR-0003's profileSeed, previousStormAtMs and int64-ms fields before the first note story; ADR-0002's Windows write path (Save & Load OQ 13 a, c, d, e) before the first save story; name a reference machine (Creature AI AC 15 already tests against an unnamed minimum-spec PC); an owner for the Interact arbiter (Gathering OQ 7, Input OQ 16).
- Engine risk acceptable: URP per `project.yaml` and ADR-0001; post-cutoff Unity 6.3 API checks belong to `/create-architecture` and the ADRs.

**Producer: CONCERNS.**
- The doc concerns from the previous run are closed; nothing in the design documents blocks entry.
- Milestone A (systems 1 to 15) has never been sized; the only figure is PR-SCOPE 2026-11-27 (whole MVP, 14 to 20 months solo, UNREALISTIC). Run `/estimate` during Technical Setup, before the Pre-Production gate and `/sprint-plan new`.
- Systems 25 to 28 (Visual Feedback & Lighting, Audio, Menus & Settings, First-Run Guidance) are needed to ship but sit outside the 14 to 20 month figure; the estimate should say whether they are in or out.
- The tension retest passed on one run with no run length recorded; acceptable for entry, but the core hypothesis is unproven in Unity until Milestone B.
- `game-concept.md` Next Steps L429 to L430 are stale.
- Name the early Milestone A spikes (2,000-piece save snapshot within 1 ms, storm cycle test) as stories in Pre-Production.

**Art Director: CONCERNS.**
- Art bible (9 sections, URP) and GDDs agree with the Visual Identity Anchor; the new sleeping-creature row (bit skids, no sparks, no flinch) reads apart from rock drilling.
- Budgets unmeasured and unowned (art bible §8): memory, triangles, particles, overdraw, helmet lamp as a second shadow caster, storm lighting, per-roof light volumes, a 2,000-piece home against the 2,000 draw-call guess; no reference machine. Three designer decisions (4K or 2K rock, 4K or 2K valley ground, modelled damage per piece) wait on these measurements.
- Colourblind pairs (§4, 10 pairs) written but not simulated. AD-ART-BIBLE not re-run since the valley and asset-standards content.
- Engine-reference gaps to verify or record in an ADR: VFX Graph on URP, URP mask-map layout, texture compression, LOD groups, terrain, grass and wind.

### Blockers

None. No required check is NOT ASSESSED.

### Concerns

1. Carried cross-GDD items are open and not accepted: D6 (playtest watch), S5 and S2-ADR (wait on the tick-order ADR), the stash-radius knobs.
2. The `215b2a5` fixes (r3 W1 to W3) have no `/review-all-gdds` pass of their own; the technical director's diff read found no regressions.
3. Stale references: `game-concept.md` Next Steps L429 to L430 and `systems-index.md` L452 to L453 unchecked though done; Asteroid World F1 lacks a pointer to Oxygen F4's caveat; Perception R1's noise row does not say "awake".
4. Milestone A is unsized (`/estimate`), systems 25 to 28 are not stated in or out of any estimate, and the tension retest rests on one run.
5. Technical Setup ADR work: the tick-order ADR, ADR-0003's save fields, ADR-0002's Windows write path, a named reference machine, an Interact arbiter owner.
6. Art and performance budgets unmeasured and unowned; colourblind pairs untested; AD-ART-BIBLE not re-run; URP visual feature checks unverified.

### Recommendations

- Shortest path to PASS: the designer explicitly accepts concerns 1 to 6 (each is phase work for Technical Setup or a playtest item), or fixes the four stale lines in concern 3 and accepts the rest. Concerns 4 to 6 are the work of the phase being entered and cannot be closed by doc edits.
- After entry: `/review-all-gdds since-last-review` (covers `215b2a5`), `/create-architecture`, then the ADR list in concern 5; `/estimate` on Milestone A with 25 to 28 stated; name the reference PC and plan test-asteroid and test-valley measurements (technical-artist), then the AD-ART-BIBLE re-run and colourblind simulation before the Pre-Production gate.

### Verdict: CONCERNS

Chain-of-Verification: 5 questions checked — verdict unchanged.
- [TOOL ACTION] Could a concern be a blocker? Re-read `game-concept.md` L422 to L436: the stale lines are unchecked to-do boxes, not contradicting rules. Not a blocker.
- [TOOL ACTION] Did I take the W1 to W3 fix on trust? Grepped Mining (L352 to L354, L452, AC 16), Pack L806, Stash L619, Economy L1293, Player Controller L1168 and the index Core layer: all applied.
- Was a FAIL softened? The two failing quality items are open-but-unaccepted carried items and to-do checkboxes; the gate wording allows "explicitly accepted", and all four directors rated nothing as blocking entry. CONCERNS, not FAIL.
- Do the concerns compound? Concerns 4 to 6 all land on the Pre-Production gate; they compound if Technical Setup does not schedule them, which the producer and art director both flag.
- Artifacts not checked? Later-tier GDDs (rows 25 to 35) were not re-read; they are not MVP and not gated here.

**Stage not written.** Advancing needs the designer to explicitly accept the concerns above (Section 6). Nothing has been accepted on the designer's behalf.

### Accepted Risks

Accepted by the designer on 2026-11-30 ("Accept and keep going"), after the
stale references in concern 3 were fixed (commits `3982669`, `21887de`):

1. Open cross-GDD items D6 (playtest watch), S5 (play-time note lag after a crash), S2-ADR (tick-order ADR) and the stash-radius knobs.
2. The `215b2a5` fixes for r3 W1–W3 have had no `/review-all-gdds` pass (the technical director reviewed the diff).
3. Milestone A not yet sized with `/estimate`; systems 25–28 in/out not settled; the tension retest rests on one run.
4. Technical Setup ADR work: the tick-order ADR, ADR-0003's new save fields, ADR-0002's Windows write path, a named reference machine, an owner for the Interact arbiter.
5. Art and performance budgets unmeasured and unowned; colourblind pairs untested; AD-ART-BIBLE not re-run; URP visual features unverified.

Stage advanced to Technical Setup on 2026-11-30.
