# Creature AI — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, ai-programmer, qa-lead, creative-director
Blocking items: 14 | Recommended: 25
Summary: Neither attack worked as written: a moving player was never bitten, a reacting player could not stun in time, and the spitter never fired (see_m 0 vs CanSee). Hunters at levels 2-3 failed F1; hunter rules were stale against Hunter Escalation; movement, RNG and stun-state rules were underspecified. Fixes are rule and number changes, not a redesign.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R6/R1: spitter never lobs (see_m 0, CanSee false)
- [BLOCKING] R4/F1: moving player never bitten; add lunge, F5
- [BLOCKING] Player Fantasy/R7/F3: stun after the tell impossible; windup 0.8, stun_drill 0.4
- [BLOCKING] F1: hunters fail at levels 2-3 (Hunter Escalation bite_step)
- [BLOCKING] F2/R7/R9/AC13/OQ1: stale vs Hunter Escalation
- [BLOCKING] Core Rules tension (a): sight-shortening rule missing
- [BLOCKING] F3: mismatched distance bases, missing vars, /0 for spitter
- [BLOCKING] Tuning Knobs: load checks hard-coded or reference absent fields
- [BLOCKING] R8/Edge Cases: walls vs local avoidance; movement model
- [BLOCKING] R11/R2: shared RNG order-dependent
- [BLOCKING] States: stun undefined outside Winding up/Lobbing
- [BLOCKING] R1/R6: spitter awake forever behind rock
- [BLOCKING] Acceptance Criteria: AC8/9 contradict; no AC for hunter Gone, stun no-restart, safe edge
- [RECOMMENDED] see creature-ai-review-specialists.md
(receipt: run review-receipts.sh hash on the revised doc when applied)
## Review — 2026-11-30 — Verdict: NEEDS REVISION
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 1 | Recommended: 5
Summary: Narrow re-review with two questions: are the prior entry's blockers resolved, and does any MVP rule contradict another doc or prove unbuildable? All 13 listed blockers (the entry's count says 14) are resolved in the doc: spitter line of fire and lost_fire_s (R6), bite lunge and F5, wind-up 0.8 and stun drill 0.4 (F3), hunters at bite_step 0.15 pass F1 (7.7 s), hunter rules match Hunter Escalation (k, scale_cap_level 3, escape_margin 0.3, stuns_to_flee + k), losing sight does not shorten a chase (Tension a), F3 on one distance base with no spitter division, load checks read Health & Damage's cap, kinematic movement model (R8), one RNG stream per den (R11), stun in every awake state, ACs 9/16/17/18 rewritten or added. The designer's decisions 1, 3, 5, 6, 9 and 10 are applied and agree with Perception (R4 clear line, R8 stir_step, R12 den anchor, Slept, OQ 10), Health & Damage (OQ 8), Run Flow (R11 path refusal), Asteroid World (chased rule), Hunter Escalation, Mining, Player Controller, Pack and Tools & Gear. One rule still proves unbuildable: definition fields with no limits entry.
Prior verdict resolved: Yes (all prior blockers); one new blocker from Open Questions 10
Findings:
- [BLOCKING] Open Questions 10 / Tuning Knobs: `lunge_m`, `body_radius_m` and `body_height_m` are `creature.*` definition fields with no `limits.creature` range, and `repath_interval_s`, `repath_move_m`, `lost_fire_s`, `dodge_reaction_s` show "—" for min, max and step. Game Data & Tuning refuses a definition field with no limits entry (its check 6, Edge Cases), so the creature definitions as written cannot load. OQ 10 was due at this re-review. Fix: systems-designer sets min, max and step for all seven (must keep F3, F4, F5 and the step_offset check satisfiable at the defaults), then close OQ 10. Not set here: no owning doc settles the values.
- [RECOMMENDED] AC13 asserted only that F1 prints each hunter level's t_kill; fixed in this pass to require F1 to pass at every level (bites 25, 29, 32: 7.7 s), the value settled in Hunter Escalation F2.
- [RECOMMENDED] Cross-doc (registry, design/registry/entities.yaml): `creature_speed_bracket` still uses `tier` and "prototype hunter tier 5 = 6.60 fails"; should use k up to scale_cap_level and escape_margin_mps (F2: 4.84/5.28/5.72 < 5.9). `creature_stun_window` holds the old formula ((mine_range_m − reach_m)/move_speed_mps + windup_s, "0.85 s vs 0.70 s"); should be F3's two checks (0.8 ≥ 0.65; drill_reach_m 4.03 ≥ 2.3). `glob_dodge` lacks dodge_reaction_s (should be splash_m / (flight_s − dodge_reaction_s), 2.07 needed vs 2.66). F5 `bite_lunge` (3.3 ≥ 3.24) has no registry entry.
- [RECOMMENDED] Cross-doc (Game Data & Tuning, line ~1590, Creature AI row of the values table): says burrower "windup 0.55 s" and spitter "see 11 m"; should be windup 0.8 s, spitter see_m 0 and aggro_m 11 (Creature AI R1).
- [RECOMMENDED] Cross-doc (Pack, Tuning Knobs `full_pack_walk_slow` row): "Above about 0.536: a full walk (below 1.76 m/s) can no longer dodge a glob" predates dodge_reaction_s; with F4 as written it is above about 0.456 (below 2.07 m/s).
- [RECOMMENDED] Run Flow and the Interactions row cite "Creature AI R8" for the has-a-path query; R8 defines navigation but not the query by name. Consider one sentence in R8 naming it (whether an awake creature has a navigation path to a player). Not edited: wording choice, not a settled value.
Reviewed-Content-Hash: design/gdd/creature-ai.md 2881e3b687b049695b1046394d3522d052b8e51e
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/perception.md 63292696648a4f6f54a936546a9dd0ea9a070c1a
Reviewed-Content-Hash: design/gdd/hunter-escalation.md dc5900d8682b7a261eff7b479b9f0c8cf37b9746
Reviewed-Content-Hash: design/gdd/health-and-damage.md 90364c58ea564234deff5cc892fa6d24dabd1a48
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/gdd/asteroid-world.md 8a1261dd0b7f518ec949addfce0fdbdab64da221
Reviewed-Content-Hash: design/gdd/mining.md e9d9704709ba76479c9dc1d5ff09905f67a11c63
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Reviewed-Content-Hash: design/gdd/pack.md fc33dcb5fba0a173d08ea5fa26bdeba74cf64966
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md a3bafe71e7d20a3688e891d619e1ed7fe0be6b6e
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 844e4cce8b4d836183543d67828aeaab2ed60fe7
Note: verdict NEEDS REVISION, so the creature-ai.md header Status stays In Review; systems-index.md is left to the orchestrating session.

## Review — 2026-11-30 (addendum) — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 0
Summary: Re-check of the one blocker from the entry above. Open Questions 10 is decided (systems-designer, designer's standing approval): `limits.creature` now gives min, max and step for `lunge_m` (0.5–4), `body_radius_m` (0.2–2) and `body_height_m` (0.5–3), and the knobs `repath_interval_s` (0.1–1), `repath_move_m` (0.25–4), `lost_fire_s` (1–20) and `dodge_reaction_s` (0.1–0.5) have ranges. F3, F4 and F5 and the `step_offset` check pass at the defaults, so Game Data & Tuning check 6 can load the creature definitions. The cross-doc items from the entry above are applied (registry `creature_speed_bracket`, `creature_stun_window`, `glob_dodge`, new `creature_bite_lunge`; Game Data & Tuning wind-up 0.8 and spitter `see_m` 0 / `aggro_m` 11; Pack glob-dodge limit about 0.455).
Prior verdict resolved: Yes
Findings:
- none
Reviewed-Content-Hash: design/gdd/creature-ai.md 854d9d2dcfec86cbe4dc09137e2737d5d097349d
Reviewed-Content-Hash: design/registry/entities.yaml 1efc2a795e749ea5d8df82542a84c6d165eefff9
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 4a1d1e77397fe9e72d20e2c4455211c4ef2b3350
Reviewed-Content-Hash: design/gdd/pack.md 4111ffede51b34d82298dec10c98306a0acd7c30
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Note: header Status set to Approved; systems-index.md updated by the orchestrating session.
