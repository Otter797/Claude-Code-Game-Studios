# Crafting — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, economy-designer, qa-lead, creative-director (senior)
Blocking items: 9 in-doc (all fixed) + 4 cross-doc (reported, not applied) | Recommended: 12
Summary: The design is sound and the fantasy ("Teal into reach", with "Start again from sticks" as its floor) is the right one; every finding was a local fix. Two blocked the build: R3's known-recipe rule needed a saved history of held ores that no part of the save keeps, and the Tier 3 amber blade failed the doc's own F3 teal-main check. Prices were stale against Economy's revised F4 (better drill 1.28 runs, canister 0.22, both out of band), F1's closed form was wrong whenever room changes or outputs could split, F2 restated Building and Home Valley figures both have since replaced, and many acceptance criteria lacked setups or coverage.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R3: "known when every ore has at some time been held" needed an unsaved history (fixed: known when any ore in its cost is first held; never-held inputs read "0 / n"; closes Open Question 4; no save change)
- [BLOCKING] Later-tier additions: `recipe.blade.amber` was amber-main (250 of 320), failing F3 and Economy R2, and 1.22 runs (fixed: 4 verdite, 4 seaglass, 2 gild; 0.89 runs; share 0.28)
- [BLOCKING] R1: prices by worth alone against 420; Economy F4 gives 1.28 and 0.22 runs (fixed: better drill 6 seaglass, 3 verdite, 2 gild = 0.83 runs; canister 2 seaglass, 1 ochre = 0.11 runs)
- [BLOCKING] F1: pooled room, no floor, room changes per craft (fixed: `made` by simulation, closed form kept as an upper bound; example and range redone)
- [BLOCKING] F2 / Open Question 6: claimed rock 12, stick 22, 53 s from Building's old F6 (fixed: defers to Home Valley's summed rebuild set, 24 rock, 47 stick, about 115 s)
- [BLOCKING] R1: hammer `one_off` though every carried tool is lost on death (fixed: `per_death`, Tools & Gear R10)
- [BLOCKING] R4: save point for Craft several undefined (fixed: one save point per request; session, known and range checked once)
- [BLOCKING] Acceptance Criteria: AC2 tested Craft's Too far as Interact; no criteria for the session gate, Malformed, room after cost, a batch stopping on No room (fixed: 31 criteria with full setups and tolerances)
- [BLOCKING] R4 / States: walking away from an open panel undefined (fixed: panel stays open; craft refused Too far)
- [RECOMMENDED] R4: No room was reported before Not enough, against Economy's order (fixed: inputs checked first)
- [RECOMMENDED] R5 / R6: refine output went pack-first, contradicting "straight into a stash" (fixed: output to the container that pays the input, else pack, else first stash with room)
- [RECOMMENDED] R5: "nearest stash that accepts the kind" ignored room (fixed: first stash in range with room for the whole output, ties by piece id)
- [RECOMMENDED] R4: Craft several on a tool could make ten drills (fixed: offered only for ore and item outputs; a tool batch is Malformed)
- [RECOMMENDED] F3: float comparison with the canister on the threshold (fixed: Economy R10's integer test)
- [RECOMMENDED] F3: `W_total` 0 and later-tier goods and cores undefined (fixed: malformed if it occurs; goods valued at catalog worth; refine companion CI check)
- [RECOMMENDED] R6 / Edge Cases: refine loss "about 13%" (fixed: 12.5 to 14.3% per step, 25% over two); no rule that value cannot cross families (fixed)
- [RECOMMENDED] Formulas preamble: no picture of the post-home surplus (fixed: cites Economy F4's surplus example)
- [RECOMMENDED] R7: floor assumed a standing workbench (fixed: rule, edge case and playtest criterion 31 for a dead player with the bench gone)
- [RECOMMENDED] Dependencies: five downstream systems marked "Not written" though designed (fixed)
- [RECOMMENDED] R1: `known_from` could disagree with the cost (fixed: derived, CI-checked)
- [RECOMMENDED] Edge Cases: pre-crafted spare better drills not listed (fixed: accepted, with why)
- [NICE] Visual/Audio: "New" marker not saved across a reload (not applied: needs a save change; in Open Question 4)
- [NICE] Visual/Audio: keep the last crafted tool on the bench (not applied: Open Question 8)
Specialist disagreement: R3 fix — systems-designer proposed saving an `ores_seen` set (save schema change); game-designer proposed "any ore"; main review proposed "all held at once". Creative-director ruled "any ore" with "0 / n" (no "?" marker, which would need the history back). Blade — re-cost teal-main over an Economy R2 weapons exception.
Cross-doc fixes reported, not applied:
- Melee Combat & Bosses weapon table: blade cost and price (6 gild, 4 ochre, 2 verdite; 0.76 runs) → 4 verdite, 4 seaglass, 2 gild; 0.89 runs
- Registry: `recipe_amber_share` notes (0.215, 0.20) → 0.298, 0.333; `rebuild_crafting_need` notes (rock 12, stick 22, 53 s) → Home Valley's 24 rock, 47 stick, about 115 s
- Ore & Item Economy F4 note and Open Questions 21 (Crafting's balance flags and amber blade) and Tools & Gear Open Question 2 (better drill price unsettled): now resolved by Crafting's re-price
- Systems index: Crafting status, and Depends On missing Pack, Save & Load, Input, Session & Authority (Open Question 5)
Reviewed-Content-Hash: design/gdd/crafting.md 142e9f174dfb8dd2cfd9d3d4c37420252c562bfa
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/building.md 93da838f66ba0aa76c3cb2fa3f6929237064b9a8
Reviewed-Content-Hash: design/gdd/home-valley.md 311d6647b0d28c792061af43e544a600ac6db5b7
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 117b1fd0a0193a758df0479c8cf512c1c7fd900d
Reviewed-Content-Hash: design/gdd/save-and-load.md 7e367877143053a5c5a562f9837fe4ec27b52dc0
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 781dc09378dd6119b44fcd3aff14ce7ed9ce3338
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md ea11266351143ead6320e1bd48050bb939603589
Reviewed-Content-Hash: design/gdd/stash.md 332cac97c1ba988610aca49958b17c239901f4dc

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review, scoped by the designer to two questions: are the previous entry's nine blocking items resolved, and does any MVP rule contradict another doc or make the system unbuildable? The freshness check showed the doc, registry and related GDDs changed, which would call for a full review; the designer's narrow scope was applied instead. All nine fixes hold in the governing rules (R3 any-ore, R1 prices at 0.94 / 0.11 runs matching Economy F4, F1 by simulation with a correct worked example at one ore per pack slot, F2 at 28 rock / 55 stick / about 143 s matching Home Valley and the registry, hammer `per_death`, one save point per request, 31 criteria, panel stays open with Too far). Stale restatements of the old R3 rule and the old drill cost were fixed in this session. No MVP rule contradicts Economy, Tools & Gear, Pack, Home Valley or the registry.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] States and Transitions: the Unknown → Known row still gave the old "last of its ores" rule, against R3. Fixed in this session.
- [RECOMMENDED] Acceptance Criteria 13, 14, Edge Cases, header: still read the 6-seaglass drill (235 worth, 0.83 runs); now 4 seaglass, 215, 0.94, and AC 14 matches Tools & Gear's at-risk criterion. Fixed in this session.
- [RECOMMENDED] Later-tier additions (Tier 3 blade, out of scope): Economy F4 prices `per_death` costs at `basic` yields, so the blade reads 16 / 13.83 = 1.157 runs, above the band; Melee Combat & Bosses' weapon table and Tools & Gear OQ 12 still say 0.89. Noted in the doc; Open Question 9 (re-cost or accept at Tier 3 planning).
Cross-doc fixes reported, not applied:
- Melee Combat & Bosses weapon table and Tools & Gear Open Question 12: blade price 0.89 → 1.157 at `basic` yields (or a re-cost); T&G OQ 12's "rename it" is already done (`tool.blade.teal`).
Reviewed-Content-Hash: design/gdd/crafting.md 55734ab98c16927b7d875d084421cd18044c5186
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/tools-and-gear.md d7f3f9a8acf5a24d77a35f73f4759ca4eeb0a4ca
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 30911d108d8f9fbfef6e70b3028eb80c2b145291
Reviewed-Content-Hash: design/gdd/home-valley.md 931c7a46e462cad3794b626404570742e503d74b
Reviewed-Content-Hash: design/gdd/pack.md fc33dcb5fba0a173d08ea5fa26bdeba74cf64966
