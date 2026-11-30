# Run HUD — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean mode; analysis in a single session)
Blocking items: 6 in-doc (all fixed) + 2 cross-doc (reported, not applied) | Recommended: 6
Summary: The "one glance, nothing else" direction holds and serves Pillars 1 to 3; all 8 sections are present and every dependency GDD exists. The blockers were a stale low-health line (F3 and AC6 used 0.3 where Health & Damage now sets 0.45 and compares integer hp), an F3 floor that could exceed its maximum, a notice queue that disagreed with Home HUD & Panels (per rank against one queue of 3) with no overflow rule, an ambiguous canister preview, an untestable death drain ("about 1 s") with no knob, and MVP rules (R5, R6, R9, the × 0 canister) with no acceptance criteria. Revisions were applied in the same session after the verdict and the hashes below stamp the revised doc, so a re-review decides Approved.
Prior verdict resolved: First review
Findings:
- [BLOCKING] F3 / AC6: `low_health_share` 0.3 (range 0.1 to 0.6) contradicted Health & Damage's 0.45 (0.45 to 0.6, Low = hp ≤ low_hp) (fixed: F3 rewritten on `low_hp` 45 in hp; examples 0.513, floor at 45, 0 at 46)
- [BLOCKING] F3 / Tuning Knobs: `edge_floor` (to 0.5) could exceed `edge_max` (from 0.3), breaking the output range (fixed: constraint `edge_floor ≤ edge_max`, load refused; AC6)
- [BLOCKING] R4 / F4: queue "per rank" against Home HUD & Panels' one queue of `notice_queue_max`; no overflow rule; same-tick order undefined; stale rule missing from R4 (fixed: one queue by rank then arrival, overflow drops oldest lowest-priority, rank 1 never stale; HUD clock per Home HUD R15)
- [BLOCKING] F1 / Edge Cases: "waste is visible" yet "not drawn"; "no icon count" yet "× 0 shown"; Refilling case missing (fixed: mark on the full point is the waste cue; greyed icon with × 0; no mark while Refilling)
- [BLOCKING] R8 / AC11: "about a second" untestable and not data-driven (fixed: Visual Feedback & Lighting's `death_drain_s` and its curve; AC11 measurable)
- [BLOCKING] Acceptance Criteria: AC1 ignored `fade_s`; no criteria for the notice overflow, multiple chevrons, feedback merge, busy restart and Frozen, the × 0 canister (fixed: AC1 rewritten; AC15 to AC19 added)
- [RECOMMENDED] F2: screen position and yaw convention not stated (fixed: ellipse mapping and yaw convention added)
- [RECOMMENDED] States and Transitions: no Pack open → Frozen and no exit from Frozen (fixed)
- [RECOMMENDED] Dependencies: Ore & Item Economy and Visual Feedback & Lighting missing upstream (fixed)
- [RECOMMENDED] Open Questions: Health & Damage OQ7, Storms OQ10, Oxygen OQ9 left unanswered here (fixed: logged as OQ5, OQ6)
- [RECOMMENDED] Later tiers: First-Run Guidance "Next:" line and tip card, Accessibility caption anchor, co-op Menu mode not placed (fixed: logged as OQ7, not designed)
- [RECOMMENDED] Size: the doc is 39 KB, near the 40 KB whole-read limit; later additions should go to a UX spec
- [CROSS-DOC, not applied] design/registry/entities.yaml: `low_health_share` value 0.3 and the `health_share` expression `low = share <= low_health_share` are stale against Health & Damage (0.45, integer `hp ≤ low_hp`); `low_health_edge` expression should read in hp
- [CROSS-DOC, not applied] Player Controller: state the yaw zero and direction (F2 assumes 0 = +z, clockwise from above)
Reviewed-Content-Hash: design/gdd/run-hud.md 3fdc6445cbd58082acaccd63bd42a52282fa6247
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/health-and-damage.md 450be36482c2bdc047be4f3593a39050a960b497
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md b5941fa11434ad90ee507b0c190b4616b9423b31
Reviewed-Content-Hash: design/gdd/oxygen.md da5af182c270cfb75b13f4d189e1e08fb9e19d19
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 0a1d4e4e78c526e7ad47bff7e585875256517d1a
Reviewed-Content-Hash: design/gdd/first-run-guidance.md 7e2108a7b499bebfa9f4ed79d86dfda79c39b5e8
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md a87ac8c7ba0a1aa4b8494c0d32766e86a3f54f71
Reviewed-Content-Hash: design/gdd/player-controller.md d15cc644875762a0fb015930dd6ca5d0e5cd0232
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
