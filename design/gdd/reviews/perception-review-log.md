# Perception — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L (5 formulas, 6 dependencies, a new interface contract with Mining, Creature AI and Session & Authority; producer should verify before sprint planning)
Specialists: game-designer, systems-designer, ai-programmer, qa-lead, ux-designer; senior: creative-director
Blocking items: 10 | Recommended: 12
Summary: The noise model and its maths are sound; every number recomputes. The blockers sit where Perception meets other systems. Sleeping burrowers roam, so F5 and the aggro circle were not fixed. The spitter could never be seen once awake. Tick order, `Emit`, sight timing, the eye and chest points and how stir reaches clients were undefined. A close break could skip cue 2. Several ACs could not fail or could not pass, and the accessibility claim was false for the MVP. Revisions applied in this session, under the designer's standing approval with the recommended options: hearing and aggro measured from the den anchor and sight from the eye; awake `CanSee` with a range the caller passes; R11 tick order and `Emit(kind, position, player)`; R12 points and distances; sight checked in whole ticks; a crossing rule with hysteresis; a cap so cue 2 is never skipped; `stir_step` published to clients; 21 ACs rewritten. Awaiting re-review.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Detailed Design R9: awake `CanSee` used `see_m` and the cone, so a spitter (`see_m` 0) could never lob (Creature AI R6, AC8, AC9).
- [BLOCKING] Detailed Design R3 / F3: `seen` was held between checks and never cleared once the player left `see_m`.
- [BLOCKING] Detailed Design R2, R4 / F5: sleeping burrowers roam 9 m (Creature AI R2). F5's seam-to-den distance, AC8 and "same count every run" were therefore not exact, and a roaming burrower could carry its aggro circle onto a drilling player.
- [BLOCKING] Detailed Design R1, R6, R7: the tick order, `Emit`'s parameters and queueing, and which position R7 tests were undefined.
- [BLOCKING] Detailed Design R3 / F3: the creature's eye, the player's chest, 3D or horizontal distance and roaming facing were undefined. Sight checks did not fall on whole ticks and had no first-check phase.
- [BLOCKING] Detailed Design R8: Stirred was a host-only event with no way to reach clients.
- [BLOCKING] Detailed Design R6, R8 / Tuning Knobs: the cue-2 band (1.2) is smaller than a close break, so a break could skip cue 2 straight to Woke. The "one piece of warning" rationale and the fantasy's "take the fourth piece" were false.
- [BLOCKING] Acceptance Criteria: AC9 could not fail; AC2 ignored the tick's decay; AC4 and AC7 lacked a sight phase and a crossing rule; AC8 lacked preconditions; AC10 passed with no creature present; R9 had no AC.
- [BLOCKING] Detailed Design R8 / F4: no crossing rule ("rises past" in R8, ">=" in the state table).
- [BLOCKING] UI Requirements: the accessibility claim was false for the MVP, since captions and outlines arrive in Alpha.
- [RECOMMENDED] Detailed Design R5: the `senses` fields had no ranges and `sight_cone_cos` was not nullable (applied).
- [RECOMMENDED] Formulas F2 / F4 / F5: alert overshoots in the waking tick; `stir_step_2`'s range disagreed with validation; "never" and the 0 floor were unhandled; the half-radius check never tests `hear_radius` (applied).
- [RECOMMENDED] Tuning Knobs: validation pairs `sight_alert` > `noise_decay` and `sprint_noise_radius_m` <= `hear_radius`; the `sight_check_s` grid; the `pieces_min` check runs on every tuning load (applied).
- [RECOMMENDED] Detailed Design R6: Woke's named player needed bookkeeping, a tie rule and aggro naming (applied).
- [RECOMMENDED] Detailed Design R9: cache `CanSee`, and count it in the Game Feel budget (applied).
- [RECOMMENDED] Visual/Audio: cues on the creature's body, a step 1 that differs from idle, looping sounds, a stated audible range (applied).
- [RECOMMENDED] Detailed Design R1: drilling a creature also emits drill noise, per Mining R3.2 (applied).
- [RECOMMENDED] Header / Edge Cases: "aggro is short (6 m)" holds only for the burrower; the spitter's is 11 m (applied; Open Questions 7).
- [RECOMMENDED] Dependencies: the status column was stale (applied).
- [RECOMMENDED] Open Questions 1: the fallback meter needs a direction and a measurable pass bar (applied).
- [RECOMMENDED] Open Questions: drill, wait, drill may dominate (Open Questions 9, playtest).
- [RECOMMENDED] Open Questions: Creature AI could stop roaming at stir step 1 or above (Open Questions 10).
Reviewed-Content-Hash: design/gdd/perception.md c72a6807d09cc481e71e15cc356c2670c9cd0b66
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: design/gdd/creature-ai.md 460e9dff1ec898c8cc271251c960e692b674b809
Reviewed-Content-Hash: design/gdd/mining.md fbb8523f5c671d6da6735551cc9c5e5b9e69ad13
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/asteroid-world.md f20257812d5ffe9ddd59da384deab6b674b1cb45
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md a87ac8c7ba0a1aa4b8494c0d32766e86a3f54f71
Reviewed-Content-Hash: design/gdd/run-hud.md bf8af58297b7c58d40a4e50ad7383304b13c1f84
Reviewed-Content-Hash: design/art/art-bible.md fef7cdd5f6ef0b5d0600d2913c5435ce46cb89b2
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 2
Summary: Narrow re-review with two questions: are the prior entry's 10 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable? All 10 are resolved in the doc: awake `CanSee` takes the caller's range (R9); `seen` is 0 outside `see_m` and reset on wake and sleep (R3); hearing and aggro are measured from the den anchor (R2, R4, R12, F5); tick order, `Emit(kind, position, player)` and queueing (R1, R11); eye, chest, 3D distance, facing and whole-tick sight checks (R3, R12); `stir_step` is published host state (R8); the cue-2 cap (R6, F2); the crossing rule with hysteresis (R8, F4, States); AC2, AC4, AC7, AC8, AC9, AC10 and AC14 (R9) rewritten; the accessibility gap stated as known for the MVP (UI Requirements). The 6b55547 change (Open Questions 3 answered by Asteroid World R4, R7) and the cdaa752 decisions (spitter aggro needs a clear line, spitter throws on Creature AI's line of fire, same drill noise for every drill and on a creature, stir captions in Alpha, roaming stops at the first stir) match Creature AI R2, R6 and its edge cases, Mining R3 and Open Questions 1 and 4, Tools & Gear Open Question 8, Asteroid World R4 and R7, and the registry. AC6 tests the new clear-line rule. Nothing unbuildable found.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] F5 text, AC14 and Cross-References still pointed at the spitter using `CanSee` and at the louder-drill question as open; fixed in this pass (F5 says the better drill is not louder and points to Asteroid World R4; AC14 tests `CanSee` on an awake creature with `see_m` 0 and notes the spitter uses Creature AI's line of fire; the Creature AI and Tools & Gear cross-reference rows updated; Open Questions 2 reworded to "the usual drill noise and no extra", matching Mining R3).
- [RECOMMENDED] R6 (co-op, Tier 2a): for a spitter's aggro the named player is "the player nearest the den anchor inside `aggro_m`"; with the clear-line rule it should be the nearest one with a clear line. Solo is unaffected; settle with Open Questions 6.
Reviewed-Content-Hash: design/gdd/perception.md 63292696648a4f6f54a936546a9dd0ea9a070c1a
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/creature-ai.md c52cf0a7f908b2029ac98a85ce413f817f568003
Reviewed-Content-Hash: design/gdd/mining.md e9d9704709ba76479c9dc1d5ff09905f67a11c63
Reviewed-Content-Hash: design/gdd/asteroid-world.md 266bf6da8c80fb2df59a7f74f3fbc3e75174917a
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 844e4cce8b4d836183543d67828aeaab2ed60fe7
Note: the perception.md header Status is set to Approved; systems-index.md is left to the orchestrating session.
