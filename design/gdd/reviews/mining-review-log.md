# Mining — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 7 | Recommended: 8
Summary: The design delivers its fantasy and its formulas check out (F1 to F3 against Economy's and Tools & Gear's values), but it carried a stale stun value and F3 threshold after Creature AI's revision, called Perception's `Emit` with amounts its API does not take, measured the host range check from the feet, defined targeting only during a use while the prompt needs it before the press, left overflow ore's landing point undefined, and asserted an exact tick count that float sums can miss. All seven are fixed in the doc; cross-doc items below are not applied.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Edge Cases, Visual/Audio, AC9: stun at 0.45 s; Creature AI's `stun_drill_s` is now 0.4. Fixed.
- [BLOCKING] Tuning Knobs (`mine_range_m`): "Creature AI F3 fails at or below 2.3"; its reach check fails below about 2.02 m. Fixed.
- [BLOCKING] R3, R4: `Emit` called with amounts; Perception R1's API is `Emit(kind, position, player)`, callers pass no numbers. Fixed, AC2 too.
- [BLOCKING] R1: host range from the feet with a hard-coded 0.5 m; a high or low seam shown in range was refused. Now the reported eye point plus `range_grace_m`; AC11 adds the case.
- [BLOCKING] R1, R2, R5: targeting only while a use runs, yet the prompt shows before the press; no rule for replicating seam state to clients. Split client prompt cast from host drilling cast; seam state replicated; prompt without a drill shows info, no key.
- [BLOCKING] R4, R7: "the seam's foot" undefined and can be unreachable (ledge seams). Defined a drop point within Pack's pick-up reach, else the miner's feet; AC4 updated.
- [BLOCKING] F1, AC2: exact tick 105 relies on float sums; added a 1e-4 tolerance and a floored carry.
- [RECOMMENDED] Dependencies: Run Flow missing upstream; statuses stale against the systems index. Fixed.
- [RECOMMENDED] Cross-References: view ray is Player Controller R7, not R8; Perception R11 tick order. Fixed.
- [RECOMMENDED] Acceptance Criteria: no AC for per-seam progress across a target switch. AC15 added.
- [RECOMMENDED] Cross-doc (Asteroid World, scene reach check): measures from a route node with a 1.7 m line, not Mining's 1.6 m eye straight-line distance; can pass unreachable seams. Recorded in Open Question 3; not edited.
- [RECOMMENDED] Cross-doc (Creature AI R7): cites "Mining's R2" for contact time; it is Mining R3. Not edited.
- [RECOMMENDED] Cross-doc (Tools & Gear F1): "Mining applies it at every begin intent"; Mining applies it per tick on the target (R3.1, R3.4). Not edited.
- [RECOMMENDED] Cross-doc (registry): `mine_range_m` note says F3 needs it "above bite reach 2.3" (now about 2.02 m); `drill_rate` output_range [0, 1000] is below F2's extremes. Not edited.
- [RECOMMENDED] Tuning Knobs: `mine_range_m` reloads live but seam reach is validated at bake (Open Question 3). Not edited further.
Reviewed-Content-Hash: design/gdd/mining.md fbb8523f5c671d6da6735551cc9c5e5b9e69ad13
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/creature-ai.md 9ee35f393122401212552643b14bba0d058e4ca4
Reviewed-Content-Hash: design/gdd/tools-and-gear.md d7f3f9a8acf5a24d77a35f73f4759ca4eeb0a4ca
Reviewed-Content-Hash: design/gdd/perception.md 6cb28bc9e20ca4b9d4d4dd5d0c439a04e42460c4
Reviewed-Content-Hash: design/gdd/pack.md fc33dcb5fba0a173d08ea5fa26bdeba74cf64966
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/asteroid-world.md dfbbf05570ed9080ddb5898c9e68e5d07ada60a1
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/systems-index.md ee49296f711d62fbb28c3adfb70fe3442b06d3f1
Note: the hash for mining.md is the reviewed (pre-revision) content, so the revised doc reads CHANGED and gets a full re-review. The header Status is set to In Review; systems-index.md is left to the orchestrating session.

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 1
Summary: Narrow re-review with two questions: are the prior entry's 7 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable? All 7 are resolved in the doc (the 0.4 s stun in Edge Cases, Visual/Audio and AC9; the 2.02 m reach threshold; `Emit(kind, position, player)` with no amounts in R3, R4 and AC2; the host range check from the reported eye point plus `range_grace_m` with AC11's case; the client prompt cast split from the host drilling cast and replicated seam state, R1, R2, R5; the drop point within Pack's pick-up reach, R7 and AC4; F1's 1e-4 tolerance and floored carry). The changes in 6b55547 (`mine_range_m` now `restart`, Open Question 3 answered) and cdaa752 (decisions 12 and 15: the better drill is not louder, drilling a creature makes no extra noise, drill-wait-drill deferred to playtest) agree with Perception R1 and Open Question 2, Tools & Gear Open Question 8, Creature AI R7 and F3 (stun 0.4 s, wind-up 0.8 s, reach 4.03 m, fails at 2.0 m), Asteroid World's bake check (R9, Edge Cases: eye 1.6 m, straight line, `mine_range_m`), Pack R4 (2.5 m, 1.5 m), Economy's toughness and worth, Oxygen's 420 s tank and the registry (`mine_range_m` restart note, `drill_rate` range). The three prior cross-doc items (Creature AI's R3 citation, Tools & Gear F1's per-tick wording, the registry notes) are applied. The freshness check would report the doc CHANGED, which the skill treats as a full review; this run kept the designer's narrow scope.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Cross-References, Asteroid World row: cited R3, R8 and Edge Cases for seam reach validation, which is Asteroid World R9 (its bake scene check); fixed in this pass to "R3, R8, R9, Edge Cases" with Tuning Knobs added to the sections here.
Reviewed-Content-Hash: design/gdd/mining.md e9d9704709ba76479c9dc1d5ff09905f67a11c63
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/creature-ai.md c52cf0a7f908b2029ac98a85ce413f817f568003
Reviewed-Content-Hash: design/gdd/perception.md 40cfc4442025b6583de5108455e25f8558c2ef33
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 844e4cce8b4d836183543d67828aeaab2ed60fe7
Reviewed-Content-Hash: design/gdd/asteroid-world.md 266bf6da8c80fb2df59a7f74f3fbc3e75174917a
Reviewed-Content-Hash: design/gdd/pack.md fc33dcb5fba0a173d08ea5fa26bdeba74cf64966
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/oxygen.md 5151f7ece95b2cd1548ede4c38db495809041362
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Note: the mining.md hash is the content as approved (Status line and the Cross-References fix included); the mining.md header Status is set to Approved; systems-index.md is left to the orchestrating session.
