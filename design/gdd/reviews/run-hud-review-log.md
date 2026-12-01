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

## Review — 2026-11-30 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean; narrow re-review chosen by the designer)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review with two questions: are the prior entry's 6 blockers resolved, and does any MVP rule contradict another doc or prove unbuildable after commits 6b55547 and cdaa752? All 6 are resolved in the doc: F3 on integer `low_hp` 45 with examples 0.513 / 0.25 / 0 matching Health & Damage F4 (0.45, `max_health` 85 to 300, so `low_hp` 38 to 180); the `edge_floor ≤ edge_max` constraint with AC6; R4/F4 one queue of `notice_queue_max` by rank then arrival, overflow and stale rules, HUD clock per Home HUD R15; F1's waste cue, greyed × 0 icon and no mark while Refilling; R8 on Visual Feedback & Lighting's `death_drain_s` 1.0 and its curve (AC11); AC15 to AC19. The two commits changed only OQ3 (per-creature stir chevron, matching Perception OQ1), OQ5 (32 hp is about 1.5 burrower-bite segments; Health & Damage's 22 hp bite and OQ7 agree) and added Decision 8 (0.45 and 0.40 confirmed; Oxygen `oxygen_low` 0.40 and `canister_refill` 0.45 agree). Player Controller now states yaw 0 = +z, clockwise from above, matching F2. Decisions 2 (hunter death text) and 4 (no stir captions in the MVP) need nothing here: the HUD shows Run Flow's cause text and names no captions. No MVP rule found unbuildable.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Header: Status and Last Updated still read "In Review" / 2026-11-29; fixed in this pass (Status Approved, Last Updated 2026-11-30).
- [RECOMMENDED] Cross-doc (design/registry/entities.yaml, `notice_priority` expression): still reads "equal queues; lower waits or drops after notice_stale_s"; should state one queue of `notice_queue_max` ordered by rank then arrival, overflow drops the oldest waiting lowest-priority notice (or the arriving one if it is lowest), rank 1 never stale (F4). Not edited here.
- [RECOMMENDED] Cross-doc (Perception, UI Requirements): says the fallback indicator is "fed by the highest stir within `hear_radius`", against its own OQ1 and this doc's OQ3 (an edge chevron per creature at stir step 2, not the highest stir alone). Not edited here.
- Prior cross-doc items from 2026-11-29 are applied: the registry's `low_health_share` is 0.45 with integer `low_hp`, and Player Controller states the yaw convention.
Reviewed-Content-Hash: design/gdd/run-hud.md 1f225d3d9abe3aa758956fb072f109530ab6f4ec
Reviewed-Content-Hash: design/registry/entities.yaml 7c931ddf60bc71aa2453b29d9864dc8771349cf3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/health-and-damage.md 90364c58ea564234deff5cc892fa6d24dabd1a48
Reviewed-Content-Hash: design/gdd/oxygen.md 5151f7ece95b2cd1548ede4c38db495809041362
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md b5941fa11434ad90ee507b0c190b4616b9423b31
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 0a1d4e4e78c526e7ad47bff7e585875256517d1a
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/player-controller.md 2534bcb68dec384dfb7d324960752872979ed987
Reviewed-Content-Hash: design/gdd/run-flow.md 6fd29d6e2e9878fddde3a4c695fd3b9f5743292a
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 779986caa8d3a9d4a2432a72de93b0eae84b1ead
Reviewed-Content-Hash: design/gdd/perception.md 40cfc4442025b6583de5108455e25f8558c2ef33
Note: the run-hud.md header Status is set to Approved; systems-index.md is left to the orchestrating session. Health & Damage and Run Flow were being re-reviewed in parallel; their hashes are the working-copy versions read in this pass.
