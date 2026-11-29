# Storms — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, qa-lead, ux-designer, creative-director (senior)
Blocking items: 16 in-doc (all fixed in the same pass) + 3 cross-doc (reported, not applied) | Recommended: 14
Summary: The core loop holds and fits the pillars: a forecast storm, an exact preview, a resolve that quitting cannot dodge. The failures were accuracy, determinism and drift: R5 and R6 lagged Building's `SimulateStorm` and `shelteredAtStart`, the schedule used a float draw from an unnamed generator, a storm due on a run had no state, a player could come home inside the warning window, and many criteria were untestable. Revisions were applied in the same pass (status In Review); a re-review in a fresh session decides Approved. The careful-player-loses-nothing outcome is intended (creative-director), and strength not mattering to stick homes is logged for the first playable, not changed.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R6 step 3: cleared stashes by `IsSheltered` after the cascade, against Building R7 and Stash R7 (fixed: uses `StormResult.shelteredAtStart`; salvage crate excluded)
- [BLOCKING] R5 / Interactions: preview "on a copy of the home model", stale against Building's `SimulateStorm`; unstated whether it touched the generator or stats (fixed: calls `SimulateStorm`, never runs steps 4 and 5)
- [BLOCKING] R6: called a pure function though it commits (fixed: "deterministic given the saved state"); omitted the call on entering At Home (fixed)
- [BLOCKING] R1: "accumulates without rounding" impossible in integer ms at 60 Hz (fixed: cites Session & Authority F2, carried remainder)
- [BLOCKING] R2 / F1 / F2: float `u`, unnamed generator, draw order and first-storm draw unstated, catalog order (fixed: generator contract, integer-only F1 and F2, two draws per storm, sorted ids)
- [BLOCKING] R4 / States: countdown after a storm came due on a run undefined (fixed: Passed state)
- [BLOCKING] F1 / States: next storm counted from due could leave the player home inside the warning window (fixed: `max(prevDue + interval, resolveAt + warning_lead)`; a run of any length meets one storm; no save field changes)
- [BLOCKING] R9 / F3: guarantee rested on an unenforced `max_run_s` (fixed: guarantee now from F1; F3 a pacing warning)
- [BLOCKING] R4: On the way cue on load and on arrival undefined (fixed)
- [BLOCKING] States and Transitions: forecast and presentation states mixed (fixed: two machines)
- [BLOCKING] R5: preview line had no order or grammar though Home HUD truncates it (fixed: order, naming, chipped count)
- [BLOCKING] Acceptance Criteria 4, 5, 7, 9, 23, 24: seed-dependent, real-time wait, undefined fixtures, "…" placeholder, no statistic, unfailable (fixed: rewritten with named fixtures)
- [BLOCKING] Acceptance Criteria: no criterion for counting from due, the roof case, preview purity (fixed: 25, 26, 27)
- [BLOCKING] F5: range 0.08 wrong (fixed: 0.03); amber repair example contradicted Building F3 (fixed: storm repair spends no ore)
- [BLOCKING] R9 / AC16: "every piece sound" against Building R12's revised readiness (fixed: `IsHomeReady`)
- [BLOCKING] Dependencies: downstream docs marked "Not written"; First-Run Guidance, Oxygen, A&O, Farming missing (fixed)
- [BLOCKING, cross-doc] Icon shape differs across Storms, Home HUD & Panels and Run HUD (Open Questions 11; not applied)
- [BLOCKING, cross-doc] Home HUD & Panels hides the forecast during unpacking against A&O R10 (Open Questions 12; not applied)
- [BLOCKING, cross-doc] Registry `storm_rate` output range [0.08, 6] and Economy's F4 variable table (0.08–6) should read 0.03 to 6; registry `storms_in_window` note and `storm_interval` expression should reflect the `max` rule and integer draw (not applied)
- [RECOMMENDED] R3: `storm.normal` must exist and be the lowest; strength at least 1 (fixed)
- [RECOMMENDED] R4: run notice hardcoded "10:00" (fixed: from `warning_lead_s`)
- [RECOMMENDED] R5: recompute triggers missed deposits and withdrawals; same-frame repair promise (fixed)
- [RECOMMENDED] R7: damage appeared through the show while Repair already listed it; statement ignored repairs during the show (fixed: within 10 s; "(repaired)")
- [RECOMMENDED] R8: death-case statement owner (fixed: home on arrival)
- [RECOMMENDED] F1 / F2: wrong boundary sentence; "4-hour session" wording; knob table min of `interval_max_s` (fixed)
- [RECOMMENDED] Acceptance Criteria: cascade, death variant, crash replay, R10, split AC21, AC22 measure, run notice, triggers, cue on load, F5, launch tick, plots (fixed: 13, 21, 22, 28 to 37)
- [RECOMMENDED] R9: strength cosmetic for stick homes (logged: Open Questions 8, scope change if acted on)
- [RECOMMENDED] R9: a repairing player never loses anything (intended; loss source stated; Open Questions 9)
- [RECOMMENDED] Run HUD: frozen launch preview on runs (Open Questions 10)
- [RECOMMENDED] Accessibility: captions for falls and thunder, what reduced weather reduces, flashes (Open Questions 13)
Stamped hash below is storms.md as reviewed (before this pass's revisions), so the re-review sees it CHANGED.
Reviewed-Content-Hash: design/gdd/storms.md b8a752164a9e6df5d4ce308dc37edf74d4beae70
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/building.md 93da838f66ba0aa76c3cb2fa3f6929237064b9a8
Reviewed-Content-Hash: design/gdd/stash.md 332cac97c1ba988610aca49958b17c239901f4dc
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/save-and-load.md 7e367877143053a5c5a562f9837fe4ec27b52dc0
Reviewed-Content-Hash: design/gdd/run-flow.md 92ee59d5f3c9a28125fbbf903f18e91defa6212d
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 2766a621b9397cee6425ac1140cf4f115f23627a
Reviewed-Content-Hash: design/gdd/run-hud.md 0e80ff8c561259a366a7e8a1619e4736a74c75a1
Reviewed-Content-Hash: design/gdd/oxygen.md f4f03a67dfbe5260599e664821be26c00bcb3e6f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md fe7ff0992dfe5fac581e7e67e9c3a0270c8de7bd
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
