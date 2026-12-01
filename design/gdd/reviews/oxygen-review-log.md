# Oxygen — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, qa-lead, ux-designer, creative-director (senior)
Blocking items: 8 | Recommended: 9
Summary: Core design holds (steady drain, no refill, carry-limited canisters); blockers were contradictions and gaps fixable in-doc. Stale Storms check in F2, a refill/drain order that broke AC8, no refusal at home, a hard-coded key, a 7 s warning margin the doc's own fantasy breaks, a run-length claim against the concept, a suffocation-rate range that breaks Health & Damage F3, and untestable ACs. All applied in this pass; re-review needed.
Prior verdict resolved: First review
Findings:
- [BLOCKING] F2/R6/AC12: CI check against Storms' interval_min_s is stale; retargeted to Run Flow max_run_s; 1,200 s example corrected (applied)
- [BLOCKING] F1/F3/AC8: refill then drain left AC8 at 419.967; now drain, refill, cap; n = round(canister_use_s / tick_dt_s) with remainder on last tick (applied)
- [BLOCKING] R5: no refusal at home though Input AC 8 expects one; "Only on a run" added (applied)
- [BLOCKING] R5/UI Requirements: literal "Q"; now the bound key (applied)
- [BLOCKING] R3/F4: 7 s warning margin; oxygen_low 0.35 -> 0.40 with low_margin_s 25 and a CI check (applied; registry/GDT not updated)
- [BLOCKING] Overview/F2/Playtest: 806 s is a two-canister run; tank-only run ~7 min stated; designer question OQ6 (applied)
- [BLOCKING] Tuning Knobs: suffocate_hp_per_s max 100 broke Health & Damage F3; capped at 16 (applied)
- [BLOCKING] Acceptance Criteria: fixed tick and tolerances, playerId, AC14/AC15 split, 7 missing ACs added (16-22) (applied)
- [RECOMMENDED] Dependencies: stale statuses updated (applied)
- [RECOMMENDED] R5: Economy's full Take signature (applied)
- [RECOMMENDED] R3: warning replays on Low re-entry (applied)
- [RECOMMENDED] R6/AC11: canister_carry instead of hard-coded 2/3 (applied)
- [RECOMMENDED] UI Requirements: preview mark wording; low-line tick on ring (applied)
- [RECOMMENDED] Later-tier: +8.33 s on heist/planet longest runs (applied)
- [RECOMMENDED] Edge Cases: waiting for 0 to use a canister accepted explicitly (applied)
- [RECOMMENDED] Open Questions: co-op canister counting, integer o, position-aware home line, canister payback (added as OQ5-10)
- [RECOMMENDED, cross-doc] Player Controller R4 lacks a "canister in use" sprint condition (not applied)
Stamped hashes are the docs as reviewed at b946be3 (oxygen.md before this pass's revisions), so the re-review sees oxygen.md CHANGED.
Reviewed-Content-Hash: design/gdd/oxygen.md d08c95e4d2f47cdb405a1ce5ae7542ecd8e086ba
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/health-and-damage.md 5dd1ccd3a99f4aa8689e3388aacae7cc1b0c64fa
Reviewed-Content-Hash: design/gdd/asteroid-world.md f20257812d5ffe9ddd59da384deab6b674b1cb45
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/input.md 33f47376bcbfcaa561cd2835b681cf061129d3f3
Reviewed-Content-Hash: design/gdd/run-hud.md bf8af58297b7c58d40a4e50ad7383304b13c1f84
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/mining.md fbb8523f5c671d6da6735551cc9c5e5b9e69ad13
Reviewed-Content-Hash: design/gdd/tools-and-gear.md d7f3f9a8acf5a24d77a35f73f4759ca4eeb0a4ca
Reviewed-Content-Hash: design/gdd/audio.md fe7827a3534d107bc650a09466ac60bf7dc5b369
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/systems-index.md 0a6bfdcf39a174bed603821b3f33ef8af823cedf

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 5
Summary: Narrow re-review with two questions: are the prior entry's 8 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable? All 8 are resolved in the doc (F2 checks Run Flow's `max_run_s`; drain, refill, cap with n ticks and the remainder on the last, AC8 exact; "Only on a run"; the bound key; `oxygen_low` 0.40 with `low_margin_s` 25 and F4's check; tank-only run of about seven minutes stated and decided by the designer, OQ6; `suffocate_hp_per_s` capped at 16; ACs 1-22 testable). Commit 6b55547 did not touch oxygen.md; its cross-doc changes (oxygen low line 0.40 in the registry, Asteroid World F1, Health & Damage's integer F3, low-health 0.45) agree with this doc. Commit cdaa752's decisions 8, 14 and 15 are applied (OQ6 and OQ7 Done, OQ8 Deferred: architecture, a Decisions section). Cross-doc checks against Health & Damage (R4a, R5, F3: 8.33 s, "Suffocated"), Run Flow (R3 launch check, F2 806 ≤ 900 < 3,000), Asteroid World (F1, `oxygen_low` 0.40), Run HUD (F1 preview, 0.40 confirmed), Player Controller R4 (canister condition now present), Input (Use Canister run only, AC 8), Mining, Tools & Gear R9, Economy, Storms and the registry found no MVP contradiction. The freshness check sees oxygen.md CHANGED; this run kept the designer's narrow scope.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Formulas lead-in said `oxygen_low` "raised to 0.35"; fixed in this pass to 0.40.
- [RECOMMENDED] F2: `max_health` range 20 to 300 and the 121.25 s bottom were stale against Health & Damage (85 to 300); fixed in this pass to 85 to 300 and 125.31 s. Registry `longest_run` output_range [121.25, 7500] should follow ([125.31, 7500]); not edited here.
- [RECOMMENDED] Cross-References credited `max_run_s` to Storms and had no Run Flow row; fixed in this pass (Storms row for `interval_min_s`, Run Flow row R3, R4, R13, F2). Dependencies statuses refreshed (Health & Damage, Asteroid World, Run Flow Approved; Input In Review), fixed in this pass.
- [RECOMMENDED, cross-doc] Asteroid World Open Questions 4 still reads "`oxygen_low` 0.35 ≥ `return_share_max`"; should read 0.40 with `low_margin_s` 25 (Oxygen F4). Registry `canister_refill_tick` expression is the older per-dt form; should match F3 (n = round(canister_use_s / tick_dt_s) ticks, remainder on the last). Registry has no entries for `low_margin_s` (25) or `canister_use_s` (0.8). Not edited here.
- [RECOMMENDED, cross-doc] Run HUD's Bottom-left row (Layout) does not mention the low-line tick on the ring that Oxygen's UI Requirements ask for (design review 1, decision 7); add it there. Not edited here.
Reviewed-Content-Hash: design/gdd/oxygen.md dd43b0616681d677b808f216306cc4a64af0c66e
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/health-and-damage.md 90364c58ea564234deff5cc892fa6d24dabd1a48
Reviewed-Content-Hash: design/gdd/asteroid-world.md 8a1261dd0b7f518ec949addfce0fdbdab64da221
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/gdd/run-hud.md 1f225d3d9abe3aa758956fb072f109530ab6f4ec
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Reviewed-Content-Hash: design/gdd/input.md 33f47376bcbfcaa561cd2835b681cf061129d3f3
Reviewed-Content-Hash: design/gdd/mining.md e9d9704709ba76479c9dc1d5ff09905f67a11c63
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 844e4cce8b4d836183543d67828aeaab2ed60fe7
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md a3bafe71e7d20a3688e891d619e1ed7fe0be6b6e
Note: the oxygen.md header Status is set to Approved (the doc hash above includes it); systems-index.md is left to the orchestrating session.
