# Health & Damage — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, qa-lead, ai-programmer, creative-director
Blocking items: 8 | Recommended: 9
Summary: Core design holds (one death path, per-hit cap, no healing). Blockers: undefined Damage result and IsDead, a wrong hunter call path, hunter numbers stale after Hunter Escalation's level-3 cap, R6 overstating "two hits", F3 rounding and rate-0 holes, knob floors that fail CI, a low-health line (30 hp) below the hunter bite (42), and untestable ACs. CD chose low_health_share 0.45.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Detailed Design R3: Damage result type and IsDead undefined; splash position unspecified
- [BLOCKING] Interactions/Dependencies: hunter bites dealt by Creature AI, not Hunter Escalation (Soft)
- [BLOCKING] F2/AC7/OQ2: stale tier-5 55 hp; CI inputs unnamed
- [BLOCKING] R6: "survives at least two hits" wrong
- [BLOCKING] F3: step rounding unchecked, step 0, t_full divides by zero at rate 0
- [BLOCKING] Tuning Knobs: max_health 20 and share 0.2 minimums fail CI
- [BLOCKING] R7/F4: low line 30 hp below hunter bite 42; raise to 0.45 with CI check
- [BLOCKING] Acceptance Criteria: AC2,5,6,7,8,9,11,13,14 untestable; R9, same-tick IsDead, owed reset, Dead->None uncovered
- [RECOMMENDED] Edge Cases: stacked hits per tick (84 hp); limit wind-ups (Creature AI)
- [RECOMMENDED] Integer one_hit_max_hp and low_hp
- [RECOMMENDED] AC4 int boundary, AC16/17 pass rules, R8 static grep, pause case
- [RECOMMENDED] Tick slot for R4a (S&A)
- [RECOMMENDED] Open Questions 1 and 3 answered; Dependencies status stale
- [RECOMMENDED] Run HUD: hunter-bite marker on the arc
Reviewed-Content-Hash: (run review-receipts.sh hash on the b946be3 doc, registry, SKILL.md and the related GDDs read: hunter-escalation, creature-ai, oxygen, run-flow, run-hud, visual-feedback-and-lighting, audio, session-and-authority, player-controller, game-data-and-tuning, farming, stealth-and-guard-ai, melee-combat-and-bosses, systems-index)
