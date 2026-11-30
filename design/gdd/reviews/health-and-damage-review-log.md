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
