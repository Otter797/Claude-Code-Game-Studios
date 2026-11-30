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
