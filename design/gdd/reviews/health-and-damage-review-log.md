# Health & Damage — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, qa-lead, ai-programmer, creative-director
Blocking items: 8 | Recommended: 7
Summary: The core design holds: one death path, a per-hit cap, no healing. The blockers were: an undefined Damage result and IsDead, a wrong hunter call path, hunter numbers left stale by Hunter Escalation's level-3 cap, R6 overstating "two hits", F3 rounding and rate-0 holes, knob floors that fail CI, a 30 hp low-health line below the 42 hp hunter bite, and untestable acceptance criteria. The creative director chose low_health_share 0.45 with a CI check; revisions applied the same day, awaiting re-review.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Detailed Design R3: Damage result type and IsDead undefined; splash position unspecified
- [BLOCKING] Interactions / Dependencies: hunter bites are dealt by Creature AI, not Hunter Escalation (Soft, check data only)
- [BLOCKING] Formulas F2 / Acceptance Criteria AC7 / Open Questions 2: stale tier-5 55 hp; CI check inputs unnamed
- [BLOCKING] Detailed Design R6: "survives at least two hits" is wrong (survives one; death from full takes two)
- [BLOCKING] Formulas F3: rounded step unchecked, step can round to 0, t_full divides by zero at rate 0
- [BLOCKING] Tuning Knobs: max_health 20 and one_hit_max_share 0.2 minimums fail CI with the MVP roster
- [BLOCKING] Detailed Design R7 / Formulas F4: low line 30 hp below the 42 hp hunter bite; raised to 0.45 with a CI check
- [BLOCKING] Acceptance Criteria: AC2, 5, 6, 7, 8, 9, 11, 13, 14 not testable; R9, same-tick IsDead, owed reset, refusal after the run uncovered
- [RECOMMENDED] Edge Cases: stacked hits per tick (84 hp); limiting simultaneous wind-ups is Creature AI's (OQ8)
- [RECOMMENDED] Formulas: integer one_hit_max_hp and low_hp
- [RECOMMENDED] Acceptance Criteria: AC4 integer boundary, AC16 and AC17 pass rules, Heal static check, pause case
- [RECOMMENDED] Detailed Design R4a: tick slot in Session & Authority's order (OQ9)
- [RECOMMENDED] Open Questions: 1 and 3 already answered; Dependencies status column stale
- [RECOMMENDED] UI: Run HUD hunter-bite marker on the arc (OQ7)
- [RECOMMENDED] Cross-doc: hunter-escalation.md base bite 25 vs 22
Reviewed-Content-Hash: design/gdd/health-and-damage.md 5dd1ccd3a99f4aa8689e3388aacae7cc1b0c64fa
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 9084dd101dd7b1cafa355f4c8c172121e872d128
Reviewed-Content-Hash: design/gdd/creature-ai.md 460e9dff1ec898c8cc271251c960e692b674b809
Reviewed-Content-Hash: design/gdd/oxygen.md d08c95e4d2f47cdb405a1ce5ae7542ecd8e086ba
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/run-hud.md bf8af58297b7c58d40a4e50ad7383304b13c1f84
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 0a1d4e4e78c526e7ad47bff7e585875256517d1a
Reviewed-Content-Hash: design/gdd/audio.md fe7827a3534d107bc650a09466ac60bf7dc5b369
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 4583c9b9302e41befe16c48443e478c2d086b240
Reviewed-Content-Hash: design/gdd/farming.md 846586ab56aa50d8f10ce7b51fb4ff96008e8241
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 3963fa2f5e784d4023cd852fe1675e7f513dd075
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 30911d108d8f9fbfef6e70b3028eb80c2b145291
Reviewed-Content-Hash: design/gdd/systems-index.md 0a6bfdcf39a174bed603821b3f33ef8af823cedf

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 1
Summary: Narrow re-review with two questions: are the prior entry's 8 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable after commits 6b55547 and cdaa752? All 8 are resolved: R3 defines the `Damage` result, `IsDead` and the splash position; the hunter call path runs through Creature AI with Hunter Escalation as check data only (Soft); F2, AC7 and OQ2 read the 32 hp level-3 bite (`bite_step` 0.15) with named CI inputs; R6 says "survives any one hit, death from full takes at least two"; F3 checks the rounded step, step ≥ 1 and excludes rate 0; knob floors (85, 0.45, 0.45) pass CI; the low line is 0.45 (45 ≥ 32) with a CI check; ACs are testable and cover R9, same-tick `IsDead`, owed reset and refusal after the run (AC18, 5, 21, 22). Rechecked numbers: hunter bites 25/29/32 (4 hits each), AC8 250 ticks, AC10 5.0 s, AC11 and AC13. The designer's decisions (hunter death text, no wind-up limit, 0.45 confirmed) agree with Run Flow R7, Creature AI, Run HUD and the registry. No contradiction with Hunter Escalation F2, Creature AI (22, 18), Oxygen (12 hp/s, range 1 to 16 under F3's 16.7 ceiling) or the registry.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Edge Cases (stacked hits): still used the old 42 hp bite (84 hp, 82 hp) and called OQ8 open; fixed in this pass to 64 hp and 72 hp (18 + 22 + 32) and the 2026-11-30 decision (no limit in the MVP, a playtest signal).
Reviewed-Content-Hash: design/gdd/health-and-damage.md 90364c58ea564234deff5cc892fa6d24dabd1a48
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 779986caa8d3a9d4a2432a72de93b0eae84b1ead
Reviewed-Content-Hash: design/gdd/creature-ai.md c52cf0a7f908b2029ac98a85ce413f817f568003
Reviewed-Content-Hash: design/gdd/oxygen.md 5151f7ece95b2cd1548ede4c38db495809041362
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/gdd/run-hud.md 263742ac0e4c976463a3ebb614a8bb7d3a1175c7
Note: the health-and-damage.md header Status is set to Approved; systems-index.md is left to the orchestrating session.
