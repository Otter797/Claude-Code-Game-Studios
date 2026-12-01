# Run Flow — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean: single-session analysis)
Blocking items: 6 in-doc (all fixed) + 1 cross-doc (reported, not applied) | Recommended: 5 (4 fixed, 1 Open Question)
Summary: A sound, pillar-true coordinator: one entry, three exits, one outcome, a launch prompt that shows the stake and a death screen with no softening. All 8 sections present, all dependency GDDs exist, and every registry value it restates (safe_radius 34, max_run_s 900, canister_carry 2, interval_min_s 3,000, t_max 806, max_health 100, oxygen_tank_s 420) matches. But the run-start count was raised after the marker write and never persisted with it, breaking F3's identity on a mid-run crash and contradicting Save & Load R7; several rules left a programmer guessing (first launch prompt, death-screen press and timing); one AC used the wrong prompt wording; and seven rules had no acceptance criterion. The hash below stamps the document after the fixes were applied; a re-review decides Approved.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R4 / F1: `runsStarted` += 1 ran in the first Simulation step after the marker write, so a crash mid-run saved a marker without the count and the abandoned run broke `runs_started = extractions + deaths + abandoned_runs`; Save & Load R7 assumes the run-start write holds it (fixed: `BeginRun` raises it in the marker snapshot, a cancelled launch undoes it, F1 reads the count before the increment)
- [BLOCKING] Acceptance Criteria 3: "Home needs repair" contradicts R2 and Home HUD & Panels' "Home not ready" (fixed)
- [BLOCKING] R2: "the profile's first launch prompt" undefined after a Stay or cancelled launch (fixed: every prompt while `stats.runsStarted` is 0)
- [BLOCKING] R7: "any fresh press" undefined (Pause? a held button?) and the 3 s / 12 s timers' clock unstated (fixed: fresh Confirm, Interact or Click; Pause opens the menu; counted in ticks)
- [BLOCKING] Overview vs R3 / Edge Cases: Milestone A "launch prompt disabled" vs "prompt opens, Launch refused" (fixed: opens, refused)
- [BLOCKING] Acceptance Criteria: no criterion for R3's write-pending refusal, the launch-failure path, the first-launch lines and exposed-stash line, R5's clock (hidden, pauses, never ends a run), R9's no-result-before-write, the death-screen quit, the crash identity (fixed: ACs 16 to 22; AC 4 and AC 8 tightened)
- [BLOCKING, cross-doc] Session & Authority R12 (launch cancel) and Save & Load R7 should state that `BeginRun` raises `runsStarted` in the run-start snapshot and a cancel undoes it (Open Questions 7; not applied)
- [RECOMMENDED] R6: "Leave with [worth]" ambiguous between pack worth and F3's haul (fixed: pack worth, Economy F5)
- [RECOMMENDED] R11: "whenever Player Controller reports the player stuck" misdescribed the stuck rule, which places the player itself (fixed: automatic rule never refused; the pause option covers pits and walls)
- [RECOMMENDED] R7: death cause lines had no data source or fallback for an unknown cause (fixed: string table keyed by cause kind and source, "Killed" fallback logged)
- [RECOMMENDED] Dependencies: Player Controller used for placement but missing from Upstream (fixed)
- [RECOMMENDED] R11: a pit-stuck player with an unreachable awake creature parked within 20 m stays refused (Open Questions 6, designer question; not applied)
Reviewed-Content-Hash: design/gdd/run-flow.md 4c430973f7ce3f89379d6a56f909ae5ba9beb7d0
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/save-and-load.md a9afef9c363aea6d92d67defbddded9838c7650a
Reviewed-Content-Hash: design/gdd/health-and-damage.md 450be36482c2bdc047be4f3593a39050a960b497
Reviewed-Content-Hash: design/gdd/asteroid-world.md dfbbf05570ed9080ddb5898c9e68e5d07ada60a1
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/pack.md fc33dcb5fba0a173d08ea5fa26bdeba74cf64966
Reviewed-Content-Hash: design/gdd/oxygen.md da5af182c270cfb75b13f4d189e1e08fb9e19d19
Reviewed-Content-Hash: design/gdd/building.md f7f0d8799c6d28f59cdf52778ce9aa6c6b2cbaa3
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/home-valley.md 931c7a46e462cad3794b626404570742e503d74b
Reviewed-Content-Hash: design/gdd/creature-ai.md 9ee35f393122401212552643b14bba0d058e4ca4
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md b5941fa11434ad90ee507b0c190b4616b9423b31
Reviewed-Content-Hash: design/game-brief.md 3ded7adb7a1f925fc10ece4a62db19cab7cdf937

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 2
Summary: Narrow re-review with two questions: are the prior entry's blockers resolved, and does any MVP rule contradict another doc or prove unbuildable after commits 6b55547 and cdaa752? All seven are resolved: `BeginRun` raises `runsStarted` in the run-start snapshot and a cancel undoes it (R4, F1, AC 4, 17, 18), AC 3 reads "Home not ready", R2's first-prompt rule keys on `runsStarted` 0, R7 defines the fresh press, Pause and tick-counted timers (AC 8), the Overview says the Milestone A prompt opens and refuses, ACs 16 to 22 exist, and Session & Authority R12 and Save & Load R7 now state the run-start count (Open Questions 7 Done). The two designer decisions are applied consistently: "Killed by a hunter" (R7) matches Health & Damage R5, AC and its decision 15; R11's path-qualified refusal matches Creature AI's Interactions row (the path query, R8), Player Controller R9's stuck text and Run HUD's refusal line, with AC 12 and the Edge Cases updated. Registry values restated here (safe_radius 34, max_run_s 900, F2 806) still match. Two stale mentions of a Storms "guarantee" were fixed in this pass.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] R13 and the Interactions table's Storms row said Storms' run guarantee reads `max_run_s`; since 6b55547 Storms only reads it for its F3 pacing warning (Storms F3, F2's own text). Fixed in this pass to "pacing warning (its F3)".
- [RECOMMENDED] Cross-doc (Asteroid World R7, the paragraph after it on the pause-menu return): still says Run Flow refuses it "while an awake creature is within `recovery_refuse_m`"; should add "that has a navigation path to the player" (Run Flow R11, designer decision 2026-11-30). Not edited here.
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md c14ceb971677fdc9189d904f957b1b9aac933aca
Reviewed-Content-Hash: design/gdd/save-and-load.md 60951427b709ee50abf0e7f102f74faa7e6da709
Reviewed-Content-Hash: design/gdd/health-and-damage.md f5008e36c5767e427a0a752783e1705a5d1e8a49
Reviewed-Content-Hash: design/gdd/creature-ai.md c52cf0a7f908b2029ac98a85ce413f817f568003
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/asteroid-world.md a82dcf0b0846f1e2e45b7507444be7c19022649c
Reviewed-Content-Hash: design/gdd/run-hud.md 263742ac0e4c976463a3ebb614a8bb7d3a1175c7
Note: the run-flow.md header Status is set to Approved and the hash above stamps the doc after this pass's fixes; systems-index.md is left to the orchestrating session.
