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

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, economy-designer, gameplay-programmer, qa-lead, creative-director (senior)
Blocking items: 9 | Recommended: 16
Summary: The first review's 12 blocking items are fixed and nothing reopens the vision, but a programmer still could not build R6, R9 or R13 as written. An early press that "waits" had no mechanism under Session & Authority's one-answer requests. The host held a re-press flag it cannot observe in toggle mode, and two stow reasons it cannot see. A tool leaving the equipped slot through the new hammer rack had no timer rule. The rack's id filter is not in Economy's contract. On the economy side, the stockpile edge case overstated the death cost after the ceiling. The game designer found no new blocking items; the creative director overruled that on implementation grounds. Fixes that belong in this doc were applied the same session under the designer's standing approval (decisions 30 to 41). Scope additions and fixes in other docs are reported, not applied.
Prior verdict resolved: Yes (all 12 prior blocking items addressed; OQ2's price mismatch closed by Crafting's re-price, OQ6 by Mining's range)
Findings:
- [BLOCKING] Core Rules R6 / F3: a begin before `ready_tick` "waits", but Session & Authority answers every request at once; nothing cancels or promotes it (programmer, creative director)
- [BLOCKING] Core Rules R9 / States: the host-side `repressFlag` cannot see a release in toggle mode; nothing tells the client to call ClearToggle (programmer)
- [BLOCKING] R13 / States: a tool arriving in or leaving the equipped slot with no index change had no `readyTick` rule or transition; "R6 applies" did nothing; arrival during Equipping undefined (systems, programmer, main)
- [BLOCKING] F3 / R6 / R7: F3's "+2 and up" contradicts R7's instant equips; `change_tick` undefined for changes applied in the drain; R7's "bare hands" named no index; an end before a waiting begin undefined (systems, programmer)
- [BLOCKING] Core Rules R9: no host-side source for the panel and sprinting stow reasons (programmer)
- [BLOCKING] R13: "a tool other than the hammer is refused cant_go_there" needs an id filter that Economy's `accepts` (kinds only) does not have (main, QA)
- [BLOCKING] Edge Cases, stockpile: "teal that could have gone elsewhere" is false after the ceiling; dead pointer to OQ2 (economy)
- [BLOCKING] Acceptance Criteria: AC23 expects an end intent on death; AC11 and AC12 lack starting slots; AC42 assumes a sound rack; no test doubles named for AC14, 15, 23, 35, 41; R13 and R11 hint cases uncovered (QA)
- [BLOCKING] Mining (cross-doc): a refusal ends the use in Mining's States (Refused → Idle) but not here; Mining R1 says "Ready" where a use runs in Using (programmer) — reported, not applied
- [RECOMMENDED] Core Rules R4: "three ways" listed four; Save & Load's removal of an unknown id missing
- [RECOMMENDED] Dependencies: Session & Authority paragraph, OQ4, OQ5, OQ6, OQ13 stale; Pack labelled (5); statuses stale
- [RECOMMENDED] Open Questions 2: mixed "Closed / Still open"; close the at-risk question as no
- [RECOMMENDED] Player Fantasy: moment 1's "presses 2" contradicts R7; moment 2 and "whether to bring a spare" overstate the carry decision (game-designer)
- [RECOMMENDED] Formulas F4: compares raw seconds, not the rounded swap; which attacks count unnamed (systems)
- [RECOMMENDED] Core Rules R8: ending a use idempotent with one reason; per-tick order unstated (programmer)
- [RECOMMENDED] Core Rules R8: the hammer's use is really a single press (systems, programmer)
- [RECOMMENDED] Core Rules R5: select payload and predicted-vs-confirmed checks unstated; keys above `tool_slots`; overflow slots in Cycle and R13 (programmer, systems)
- [RECOMMENDED] Core Rules R11: "cheapest recipe" ties at worth 0; Pack's at-risk line is one number; the club needs a hint too (economy, QA, game-designer)
- [RECOMMENDED] R13: Interact targeting beside a stash; Interact while sprinting or Equipping; rack in a storm missing from Edge Cases; rack costs more than the hammer (game-designer, systems, economy)
- [RECOMMENDED] R13 / R7: Take hammer lands drawn or not depending on slot layout — designer question 1, recommended option (equips it) taken
- [RECOMMENDED] Visual/Audio: no rack row (game-designer)
- [RECOMMENDED] Formulas F2: `min_power` over an empty set for unmineable ores (systems)
- [RECOMMENDED] Acceptance Criteria: AC8 mixed; AC20, 22, 27, 30, 36, 37, 43, 44 need the cases QA listed; AC39 retag; AC40 API (QA)
- [RECOMMENDED] Open Questions 12: the rack changes the slot premise; the blade is teal-main despite its name (economy) — cross-doc
- [RECOMMENDED] Registry (cross-doc): `tool_slots` range 1 to 6, `equip_time_s` 0.1 to 1.0 and `equip_ready` [2, 60] are stale against 1 to 3, 0.1 to 0.5 and 0 to 30; no `swap_check` or `piece.rack.hammer` entry
- [RECOMMENDED] Cross-doc back-references: Oxygen R5.3 and Creature AI do not name Tools & Gear; Economy's container table has no rack row; Pack and Run HUD must place the hint line
Revision applied 2026-11-29 (same session, uncommitted): R5 select payload, prediction and keys above `tool_slots`; R6 rewritten (change tick after the drain, contents rule with the max, host-side `pendingBegin`); R7 slot 0, Take hammer exception, unsaved fields; R8 held drill vs single-press repair, refusal keeps the use, idempotent ends with one "use ended" event, per-tick order; R9 host-source table and a client-side re-press flag; R11 tie-break, any worth-0 tool, Pack line; R13 route-based hammer rule, look-ray targeting, Take equips, overflow, storm, cost note; States table rebuilt with host and client fields and new transitions; F2 unmineable ores excluded; F3 three branches; F4 in ticks with attacks named; Interactions and Dependencies updated (Pack 8, rack, Storms, statuses, the bidirectional paragraph); Edge Cases extended and the stockpile case restated; Visual/Audio rack row; fantasy moments recast; ACs 8b, 11, 12, 14, 19, 20, 22, 23, 23b, 27, 30, 36, 37, 39 to 44, 44b revised and 45 to 56 added; OQ2, OQ4, OQ5, OQ6, OQ13 closed, OQ12 restated, OQ14 added (scope, not applied); decisions 30 to 41 logged. A re-review in a fresh session decides Approved.
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 38a06bc68980bfbc10ae12294841710fe00ddc05
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/game-brief.md 3ded7adb7a1f925fc10ece4a62db19cab7cdf937
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 8664f4f4dbdbd727b4352c77dae3bbba2c14239e
Reviewed-Content-Hash: design/gdd/mining.md 11415bd26ad515fe303276879d2c956d74490704
Reviewed-Content-Hash: design/gdd/crafting.md 02b5585f29d47b4ad172dd108ea4a5ca26d7dc8e
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/input.md 82f87971d6c90c60a050e5f510633edd1019c4c3
Reviewed-Content-Hash: design/gdd/creature-ai.md 5acc6753e075d983506018f32681238c6a37716d
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/run-flow.md 409820afad4301bd05b04406a1bdb794569bfeff
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/player-controller.md 0f85e7494d31467a284d6b812ab01953d8bb14f5
Reviewed-Content-Hash: design/gdd/stash.md f792abfdd3ea568c45e5366be760c5c3aa98beb7
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/save-and-load.md fa35404162336568123f4dc346ff9332a5914a26
Reviewed-Content-Hash: design/gdd/pack.md 3e658e313b9a1a05659153ec8ed70588ebba7986
Reviewed-Content-Hash: design/gdd/home-valley.md a74bada785b566666db6657e6b7441930a63b4b5
Reviewed-Content-Hash: design/gdd/systems-index.md 86121883ae03e483277576a6e736adf874a14832

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review with two questions: are the second review's blocking items resolved in the doc, and does any MVP rule contradict another design doc or make the system impossible to build? The freshness check reported the doc changed, so a full review would normally run; the designer's narrow scope was applied instead. All 9 blocking items hold in the text. The MVP values and contracts match the registry, Crafting, Building, Economy, Session & Authority (select and end-intent rows), Input (`ClearToggle`), Player Controller (sprinting flag), Oxygen, Creature AI, Run Flow, Save & Load and Mining. Status set to Approved.
Prior verdict resolved: Yes. R6 `pendingBegin`; client-side re-press flag with `ClearToggle`; R6 contents rule and its transitions; F3's three branches with R7 instant at `arrival_tick`; R9 host-source table; R13 route-based hammer rule (Economy's container table matches); stockpile case restated; AC23b, AC11/12 slots, AC42 condition 0, named test doubles, ACs 41 to 48 and 44b; Mining R1 (Using), R3 step 4 and its States keep a refusal inside the use.
Findings:
- [RECOMMENDED] Edge Cases, bare hands: said "nothing happens", against R5's hotbar flash; reworded to match R5 (applied in this session).
- [RECOMMENDED] Dependencies: R9's table reads death from Health & Damage, which is not listed in Upstream (cross-doc back-reference to check).
- [RECOMMENDED] Cross-doc (Mining, Edge Cases ~L325): still credits "Input's latch" for the fresh press; the re-press flag is Tools & Gear's, client-side (R9). Mining to reword.
Reviewed-Content-Hash: design/gdd/tools-and-gear.md d7f3f9a8acf5a24d77a35f73f4759ca4eeb0a4ca
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/mining.md fbb8523f5c671d6da6735551cc9c5e5b9e69ad13
Reviewed-Content-Hash: design/gdd/crafting.md 5c6f632be2e4b26d566786977e87663379e30421
Reviewed-Content-Hash: design/gdd/building.md f7f0d8799c6d28f59cdf52778ce9aa6c6b2cbaa3
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/input.md 33f47376bcbfcaa561cd2835b681cf061129d3f3
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/oxygen.md d08c95e4d2f47cdb405a1ce5ae7542ecd8e086ba
Reviewed-Content-Hash: design/gdd/creature-ai.md 460e9dff1ec898c8cc271251c960e692b674b809
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/save-and-load.md a9afef9c363aea6d92d67defbddded9838c7650a
