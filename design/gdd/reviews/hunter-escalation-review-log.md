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

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 1
Summary: Narrow re-review with two questions: are the prior entry's 3 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable? All 3 are resolved in the doc: `bite_step` 0.15 gives bites 25/29/32 and 7.7 s at every level (F2, R2, Tuning, AC3, AC4, with F1 in the CI check); F3 uses the 0.4 s stun drill; R4's pool counts Rising, Chasing, Winding up and Stunned. Commit 6b55547 only marked Open Question 1 done; cdaa752 applied decisions 11, 13 and 15 (Open Questions 5 and 6, Decisions 9 to 11), all matching the decision list. Cross-doc checks found no contradiction: Creature AI (burrower 4.4 m/s, 22 hp, 0.8 s wind-up, 1.5 s cooldown, 0.4/2.6 s stun, stuns_to_flee 2, R9, F1, F2, AC17, budget 18 + 8 = 26, OQ1 and OQ8), Health & Damage (50 hp cap, 32 hp inputs, "Killed by a hunter"), Run Flow (R4, R5, F1, `safe_radius` 34 so AC5's 38 m holds), Run HUD (notice text), Visual Feedback & Lighting (`dim_cap_level` 3, AC12's two steps), Player Controller (6.2 sprint, 3.1 full sprint), Oxygen (806 s) and the registry (`hunter_scaling`, `hunter_flee_stuns`, `scale_cap_level`, `hunter_pool`). No MVP rule proved unbuildable.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Edge Cases, recovery: said the recovery point is never near an awake creature, which contradicts Asteroid World R7/F4's chased rule (chasers' clearance ignored, never closer to the ship) and omitted Run Flow R11's refusal; fixed in this pass to follow both owning docs.
Reviewed-Content-Hash: design/gdd/hunter-escalation.md dc5900d8682b7a261eff7b479b9f0c8cf37b9746
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/creature-ai.md c52cf0a7f908b2029ac98a85ce413f817f568003
Reviewed-Content-Hash: design/gdd/health-and-damage.md 90364c58ea564234deff5cc892fa6d24dabd1a48
Reviewed-Content-Hash: design/gdd/asteroid-world.md 266bf6da8c80fb2df59a7f74f3fbc3e75174917a
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/gdd/run-hud.md 1f225d3d9abe3aa758956fb072f109530ab6f4ec
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 0a1d4e4e78c526e7ad47bff7e585875256517d1a
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Reviewed-Content-Hash: design/gdd/oxygen.md 5151f7ece95b2cd1548ede4c38db495809041362
Note: the hunter-escalation.md header Status is set to Approved (hash stamped after the edit); systems-index.md is left to the orchestrating session. Other docs' hashes are as read during this pass while parallel reviews were running.
