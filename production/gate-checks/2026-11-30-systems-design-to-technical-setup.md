# Gate Check: Systems Design → Technical Setup

**Date**: 2026-11-30
**Checked by**: gate-check skill (run by a subagent under the designer's standing approval; report write only)
**Config**: review_mode full, workflow full, qa.level full, team.size studio, performance.enforce warn (default), no system_overrides
**Current stage**: Systems Design (`project.yaml`, `production/stage.txt`), not changed by this run

### Required Artifacts: 3/3 present

- [x] `design/gdd/systems-index.md`: 35 systems, 24 MVP rows (1 to 24) all Approved, in two milestones (A: 1 to 15, B: 16 to 24)
- [x] All 24 MVP GDDs exist, and each has a review log in `design/gdd/reviews/` whose latest entry is APPROVED. None was ever MAJOR REVISION NEEDED. Five final approvals were narrow re-reviews the designer chose: Ore & Item Economy, Save & Load, Session & Authority, and the addendum for Creature AI.
- [x] Cross-GDD review reports: `gdd-cross-review-2026-11-30.md` (FAIL, C1 to C3) and `gdd-cross-review-2026-11-30-r2.md` (CONCERNS, C1 to C3 resolved, no blockers, 17 warnings). r2's `Focus:` is since-last-review, which ran the consistency, design-theory and scenario passes on the changed set. That is not a one-pass focus run, so it satisfies the item.

`artifact-check.sh --phase systems-design`: review-all-gdds PRESENT (2). design-system, design-review and consistency-check are NO_CHECK. The first two were checked by hand against the index statuses and the review logs. The third is optional.

### Quality Checks: 4/7 passing

- [x] All MVP GDDs have 8/8 sections (`gdd-structure-check.sh`: all 34 written GDDs PRESENT, no ABSENT, no PLACEHOLDER), and none has a MAJOR REVISION NEEDED verdict.
- [x] The `/review-all-gdds` verdict is not FAIL (r2: CONCERNS).
- [ ] **Cross-GDD issues resolved or explicitly accepted: NO.** All 17 r2 warnings are open and none is accepted: N1, N2, C4 to C13, D2, D4, D6, S5 and S2-ADR.
- [ ] **Dependencies bidirectionally consistent: NO.** C10: Save & Load and Storms run in the opposite direction from the index, and Storms has no Run Flow or Economy rows. C11: the Depends On table has cycles (Perception, Creature AI, Mining) that the Dependency Map does not show, and the index says "None remaining". C12: Crafting and Home Valley each list the other as downstream. C13: Pack and Run Flow leave out Game Data & Tuning.
- [x] MVP priority tier defined.
- [ ] **No stale references: NO.** The index's Next Steps (L432) still shows the tension retest unchecked, and the High-Risk table (L405) still lists it as a mitigation to do, but `prototypes/star-haul/REPORT.md` L134 records "PASSED on round 2". The index header still reads `Status: Draft`. The carried stale-text warnings are C4, C5, C6 and C8. Several MVP GDDs were edited after approval (commit 2ff6322); the r2 review covered that diff.
- Performance: no budgets or profiling data. They are not required at this gate, and `warn` keeps them informational.

`docs/consistency-failures.md` does not exist, so no recurring patterns were carried.

## Director Panel Assessment (4 of 4, workflow full; spawned in parallel)

**Creative Director: CONCERNS.** No pillar is broken, and the core fantasy is intact.
- D2 bears on Pillar 2: Oxygen F4's margin ignores a level-3 hunter chase. Add it as a playtest criterion, or scope "turn back now and you will make it" to terrain only.
- D4: Storms Fantasy 2 contradicts the concept's "a deadline for preparing the home, not for leaving it". This is a wording fix.
- D6 is acceptable as a playtest watch item.
- N1 needs a fix from its owner, or acceptance.

**Technical Director: CONCERNS.** The design is solid enough to architect from. But `/create-architecture` orders its layers from the dependency graph, so C10 to C13 must be fixed or accepted first. N1 and N2 are short edits. These open items are Technical Setup work and do not block entry:
- the tick-order ADR (S2-ADR), due before Pre-Production;
- ADR-0003 has no profileSeed, previousStormAtMs or int64-ms fields; amend it before the first note story;
- ADR-0002's Windows write path (Save & Load OQ 13 a, c, d, e), revised before the first save story;
- a reference machine, still unnamed (GDT L1963); name it when the budgets are set;
- an owner for the Interact arbiter (Gathering OQ 7, Input OQ 16), assigned in the architecture's module ownership.

**Producer: CONCERNS.**
- Milestone A has never been sized. The only estimate is PR-SCOPE's whole-MVP figure (UNREALISTIC, 14 to 20 months). Run `/estimate` on it before Pre-Production.
- The tension retest passed on one run, not the 3 to 4 asked for, and the run length was not recorded.
- The systems index is stale (see above).
- The 17 warnings need a fix or acceptance.

**Art Director: CONCERNS.**
- The MVP GDDs agree with the art bible and the anchor: magenta is used only for threats, the pack glow is Haul Amber, and the forecast pips are cream.
- No budgets are measured: triangles, memory, particles, overdraw, the helmet lamp as a second shadow caster, per-roof light volumes, and a 2,000-piece home against the 2,000 draw-call guess.
- Re-run AD-ART-BIBLE and test the colourblind pairs before Pre-Production.
- Its render-pipeline finding came from a wrong brief, which said HDRP. Star Haul is URP in `project.yaml`, ADR-0001 and the art bible alike, so that finding is dismissed.

### Blockers

None. No required check is NOT ASSESSED.

### Concerns

1. The 17 r2 cross-GDD warnings are neither resolved nor accepted. The fixes are owner edits (Run Flow, Session & Authority, Health & Damage, Hunter Escalation, Storms, Building and others), then `/review-all-gdds since-last-review`.
2. The dependency graph is not bidirectionally consistent (C10 to C13). Fix the systems index and the GDD dependency tables before `/create-architecture`.
3. Stale references: the index's retest checkbox and High-Risk row, its Draft status, and C4, C5, C6 and C8.
4. Design-theory items: D2 (Oxygen F4 against a hunter chase), D4 (Storms Fantasy 2 wording) and D6 (a playtest watch item).
5. Milestone A is unsized (producer, `/estimate`), and the tension retest rests on one run.
6. Technical Setup work for the technical director: the tick-order ADR, ADR-0003's save fields, ADR-0002's Windows write path, a reference machine, and an owner for the Interact arbiter.
7. Art and performance budgets are unmeasured. Re-run AD-ART-BIBLE and test the colourblind pairs before Pre-Production.

### Recommendations

- Shortest path to PASS: fix N1, N2 and C10 to C13 plus the index's stale lines, re-run `/review-all-gdds since-last-review`, then re-run this gate. The alternative is that the designer explicitly accepts concerns 1 to 7.
- After entry: `/create-architecture`, then the ADR work in concern 6.

### Verdict: CONCERNS

Chain-of-Verification: 5 questions checked, verdict unchanged.
- [TOOL ACTION] A grep of `project.yaml` L41 confirmed URP, so the art director's pipeline conflict was an error in the brief.
- [TOOL ACTION] A grep of the systems index L405 and L432 against REPORT.md L134 confirmed the stale retest reference.
- Was a FAIL softened? The three failing quality items are documentation consistency. Every director rated them fixable in, or acceptable for, Technical Setup, and the gate's own wording allows "explicitly accepted". So they are CONCERNS, not Blockers.

**Stage not written.** Advancing needs the designer to explicitly accept the concerns above (Section 6). Nothing has been accepted on the designer's behalf.
