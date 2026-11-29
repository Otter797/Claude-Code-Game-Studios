# Review Log: Tools & Gear

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, economy-designer, gameplay-programmer, qa-lead, creative-director (senior)
Blocking items: 12 | Recommended: 14
Summary: The core is sound (tools as reach rather than power, three slots, the loss on death), but the doc broke two promises and had a state machine that contradicted itself. Stowed and Equipping could both be true at once, and death sat in two rows. Nobody owned the selection or the equip timer. The begin intent trusted client tool values. R8's silent refusal and R9's re-press could not happen, given Session & Authority and Input as written. "A tool never fights" and "a swap is never a death sentence" were false at default values. The creative director ruled that OQ2 is still open, because Crafting and Economy price the better drill differently. Fixes that belong in this doc were applied the same day under the designer's standing approval (decisions 14 to 24). Fixes in other docs and the scope questions are reported, not applied.
Prior verdict resolved: First review
Findings:
- [BLOCKING] States and Transitions: Stowed and Equipping overlap; selecting while sprinting leaves Stowed, and a sprint tap skips the equip timer (systems, programmer, QA)
- [BLOCKING] States and Transitions: death is both a Stowed reason and Any → Bare hands (systems, programmer)
- [BLOCKING] Core Rules R5 / R6: no owner for the equipped index or the timer; selection must be a host-owned intent (programmer)
- [BLOCKING] Core Rules R8: the begin intent carries client `drill_tier` and `drill_power` (a cheat vector, and stale after a live tuning change) plus a view ray that Mining already casts every tick (programmer)
- [BLOCKING] Core Rules R8.3: the silent owner refusal cannot happen, because Session & Authority R5 refuses Wrong place first (main, programmer)
- [BLOCKING] Core Rules R9: Input's latch does not cover sprinting, so the re-press claim is false; canister and Build stows missing; toggle mode unspecified; end intents refusable while Paused or Saving; owner-ended uses missing (programmer, game-designer)
- [BLOCKING] Edge Cases vs R5: pressing a select key during Equipping (own key, reversal, slots with the same id) is undefined (systems, QA)
- [BLOCKING] Player Fantasy / Game Feel / Tuning: "never fights" contradicts the drill's stun; swap plus stun takes 0.75 s, longer than the 0.55 s wind-up; `equip_time_s` max 1.0 breaks the stated constraint (game-designer, main)
- [BLOCKING] Formulas F3: the float ceiling can add a tick; host check of `ready_tick` unstated (QA, systems)
- [BLOCKING] Acceptance Criteria: AC 11 expects the wrong state; AC 14 is ambiguous about tier; AC 13, 15 and 16 depend on Mining and Building (retag them against a stub); about 14 rules have no criterion; the claim at L674 is false (QA)
- [BLOCKING] Open Questions 2: the better drill is priced 0.77 runs (Crafting) and 1.28 runs (Economy F4, outside the band); not resolved (economy, creative director) — cross-doc, reported
- [BLOCKING] Formulas F2 / Mining F1: Mining states `t_piece` 0.08 to 20 s, but the 0.3 power floor allows 66.7 s (systems) — cross-doc, reported
- [RECOMMENDED] Core Rules R1 / F1: ore value `tier` and `drill_tier` are used interchangeably in prose
- [RECOMMENDED] Core Rules R4: tools also leave through a storm-lost stash and an abandoned run
- [RECOMMENDED] Dependencies: downstream docs listed as "Not written" are designed; OQ1, OQ6 and OQ9 answered; Pack, Oxygen and Creature AI missing
- [RECOMMENDED] Tuning Knobs: "Constraint: none" is false; `tool_slots` max 6 vs 3 Select actions; `max_piece_s` rationale cites an impossible case
- [RECOMMENDED] Formulas F2: a ladder ratio below 1 makes R7 equip the slower drill; the speed step on shared ore is not stated
- [RECOMMENDED] Core Rules R7: auto-equip removes the fantasy's "press 2" moment (designer question)
- [RECOMMENDED] Edge Cases: carrying a spare drill is a false choice; the better drill is near-dominant once owned; the stockpile-in-stash case is missing
- [RECOMMENDED] Core Rules R7 / R11: the hammer on a run is a chore at every home arrival; a home rack suggested (scope, designer question)
- [RECOMMENDED] Core Rules R5: a number key on an empty slot unequips the drill in danger (designer question)
- [RECOMMENDED] Economy: at risk shows worth 325 while the rebuild costs 1.28 runs; the hammer is `one_off` in Crafting but lost on death; the hammer and basic drill show worth 0 although re-making them takes minutes — cross-doc and designer
- [RECOMMENDED] Later-tier additions: weapon recipes duplicated from Crafting; `strike` missing from R2 and F1; "Gear CI test" naming; weapon slot pressure and pricing unassessed
- [RECOMMENDED] Game Feel: the press-frame animation should be a generic raise, with the owner's result picking the follow-through
- [RECOMMENDED] Acceptance Criteria: mixed story types (17, 19, 20, 12); AC 5 direction and wrap; AC 2 boundaries; AC 26 measurability
- [RECOMMENDED] Equipping: a live change of `equip_time_s` and the instant equip at load unspecified
Revision applied 2026-11-29 (same session, uncommitted): R5–R9 rewritten (host-owned select intent and `readyTick`, tool data resolved on the host, no ray in the intent, local empty swing, re-press flag, toggle rules, owner-ended uses, presentation); States rebuilt as independent fields plus a derived state; F3 uses precomputed `equip_ticks` with a tolerance; F4 swap check added; `equip_time_s` max 0.5; `tool_slots` max 3; fantasy line and Game Feel restated; R4's three exits; tier terminology note; Dependencies, Interactions and Cross-References updated; Edge Cases extended; Acceptance Criteria rebuilt (40, with stub verb owners); OQ1 and OQ9 closed, OQ2 and OQ6 restated with both figures, OQ11 to OQ13 added; decisions 14 to 24 logged. A re-review in a fresh session decides Approved.
Reviewed-Content-Hash: design/gdd/tools-and-gear.md ee731d0830a49d67bf7f40795b66671d0971bab2
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/game-brief.md 3ded7adb7a1f925fc10ece4a62db19cab7cdf937
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/mining.md a07f8b5322f1eec8848e0470d4fa479d11e88391
Reviewed-Content-Hash: design/gdd/crafting.md 6955747dd182c29dd8b8b33ec2b7fa40bd1b0c70
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/creature-ai.md d4d36f1271cab701f2bd736de3c66dac0ca84240
Reviewed-Content-Hash: design/gdd/building.md 61ebc35e45b6bb2c7cb4ca2249ada74f3ba8d2f9
Reviewed-Content-Hash: design/gdd/run-flow.md 92ee59d5f3c9a28125fbbf903f18e91defa6212d
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/player-controller.md dcb8b6eff049d9e5ccaeb0fe1b730a8b9441c6cc
Reviewed-Content-Hash: design/gdd/stash.md 52c3ea4b6da5f0a3be82253312b5a40108e06db2
