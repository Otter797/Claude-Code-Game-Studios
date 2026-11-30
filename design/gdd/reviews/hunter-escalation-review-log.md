# Hunter Escalation — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 3 (fixed in the same pass) | Recommended: 4
Summary: All 8 sections present and the schedule, rise rules and F1/F3 arithmetic hold. The blocker is F2's `bite_step` 0.3: hunters at levels 2 and 3 bite 35 and 42, a 3-bite kill in 5.4 s, under Creature AI F1's 6 s floor (confirmed against creature-ai.md F1 and its Open Question 1); at 0.15 the bites are 25, 29, 32 and every level is 7.7 s. Two smaller blockers: F3 used the old 0.45 s stun drill, and R4's pool count left out Winding up. All three are fixed in the doc; Health & Damage and the registry still carry the 42 hp top bite.
Prior verdict resolved: First review
Findings:
- [BLOCKING] F2/R2/Tuning/AC3/AC4: `bite_step` 0.3 fails Creature AI F1 at levels 2-3 (fixed: 0.15, bites 25/29/32, 7.7 s; F1 added to F2's CI check and AC4)
- [BLOCKING] F3: 0.45 s drill per stun, Creature AI now 0.4 (fixed)
- [BLOCKING] R4: pool counted Rising/Chasing/Stunned only, omitting Winding up (fixed: every state but Gone)
- [RECOMMENDED] Dependencies: stale statuses for Player Controller, Session & Authority, GDT, Creature AI, Asteroid World, Health & Damage (fixed to the systems index)
- [RECOMMENDED] Later-tier additions: brute planet hunter at level 3 bites 36, 5.7 s, fails F1 (Open Questions, 5)
- [RECOMMENDED] F2: every level now kills in 4 bites from full, so the bite step is felt only after other damage (Open Questions, 6, playtest)
- [RECOMMENDED] Cross-doc: health-and-damage.md (R6 inputs, F2, OQ2 answer) and the registry's `hunter_scaling` expression/notes still say bite_step 0.3 / 42 hp; Creature AI OQ1 can be marked answered
Stamped hash below is hunter-escalation.md after this pass's fixes.
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 2754a9f050687f23d0c52f2eca0781059d9f3345
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/creature-ai.md 9ee35f393122401212552643b14bba0d058e4ca4
Reviewed-Content-Hash: design/gdd/health-and-damage.md 450be36482c2bdc047be4f3593a39050a960b497
Reviewed-Content-Hash: design/gdd/asteroid-world.md dfbbf05570ed9080ddb5898c9e68e5d07ada60a1
Reviewed-Content-Hash: design/gdd/run-flow.md 139b87bc0737d0e831851d6814dcf92507a0bf86
Reviewed-Content-Hash: design/gdd/run-hud.md 4d4385a1af286c4b4059b0506644d02b58034e93
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 0a1d4e4e78c526e7ad47bff7e585875256517d1a
Reviewed-Content-Hash: design/gdd/systems-index.md ee49296f711d62fbb28c3adfb70fe3442b06d3f1
