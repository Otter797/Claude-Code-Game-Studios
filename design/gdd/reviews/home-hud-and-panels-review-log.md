# Home HUD & Panels — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: ux-designer, ui-programmer, qa-lead, game-designer, systems-designer, creative-director (senior)
Blocking items: 18 in-doc (all fixed) + 4 cross-doc (reported, not applied) + 1 scope change (world markers, reported) | Recommended: 17
Summary: The "glance and go" direction is sound and serves Pillars 1, 2 and 5, and every registry value the doc cites matches its owner. The problems were missing or contradictory timing, input and layout rules (a storm report dismissed by walking, timers running under the pause menu, a countdown that could show 0:00 or a negative time, an unpacking latch that was not Input's, undefined focus when panel columns stack) plus acceptance criteria that could not pass as written. Two vision fixes: no worth figure on the HUD preview line (Pillar 5) and no fed icon on the home HUD (anti-pillar "nothing comes due"). All fixes are inside this doc; revisions were applied in the same session after the verdict and the hashes below stamp the revised doc, so a re-review decides Approved.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R8: any fresh press (walking) dismissed a statement after 2 s (fixed: only Confirm, Interact or Back; movement, look and other actions never)
- [BLOCKING] R8: statements did not fit the lower third at scale 2.0 on 720p (fixed: `statement_hud_lines` 4 and "+n more · in your pack")
- [BLOCKING] R8: only the last storm statement was kept (fixed: last of each kind kept in the home pack panel)
- [BLOCKING] R8 / Edge Cases: statement order by priority vs order raised; statements during Frozen undefined (fixed: by kind then order raised; wait through panel, Frozen and unpacking)
- [BLOCKING] R8: cross-reference to R13 for the kept statement (fixed: R11)
- [BLOCKING] New R15: no clock or pause rule for HUD timers (fixed: one unscaled real-time HUD clock suspended in Menu and Paused)
- [BLOCKING] F5: could show "0:00" or a negative time (fixed: "Due" readout when s ≤ 0)
- [BLOCKING] F5: upper bound fixed at the default 4,200 s; the knob reaches 10,800 (fixed: range to `interval_max_s`, field fits "180:00")
- [BLOCKING] F6 / Tuning Knobs: clamp could invert (fixed: `statement_max_s` min 20; Constraints line, GDT refuses a breaking load)
- [BLOCKING] R11 / Edge Cases: unpacking hold relied on Input's latch, which covers context changes only; "any key" was no Input action (fixed: any Panel button action but Back and close-only; HUD records held controls; presses consumed)
- [BLOCKING] R10.3: focus undefined for stacked columns, emptied slots, disabled buttons and a resting mouse (fixed: tabs, slot position kept, disabled skipped, pointer moves focus only when it moves)
- [BLOCKING] R3 vs R7: storm card placed beside the icon and under the forecast (fixed: below the preview line, which never moves)
- [BLOCKING] States table: Panel → Walking by "the opening action" contradicted R10.4 for Repair (fixed: Back or a close-only action)
- [BLOCKING] Acceptance Criteria: AC14 used 20 ore (MVP pack is 16), AC17 omitted sticks held, AC19 blamed E for the close, AC27 had no expected output, AC28 named an undefined "development PC", AC29 contradicted the wrap/cut edge case (fixed: all rewritten)
- [BLOCKING] Acceptance Criteria: no criteria for R13 save status, a statement behind a panel, a storm during unpacking, a result and refusal in one frame (fixed: AC31 to AC38 added)
- [BLOCKING] R3 / Player Fantasy: "(worth 610)" on the HUD broke "worth only on the stash in use" (fixed in-doc: HUD line carries no worth; Storms' text change reported)
- [BLOCKING] Player Fantasy: "they know exactly what to fix" and "never hidden, in any mode" were false (fixed: "what is at risk", unpacking exception stated)
- [BLOCKING] Later-tier additions: fed icon on the home HUD contradicted R1; "none of this changes an MVP rule" was false (fixed: fed on launch prompt only; ship panels beyond four stated)
- [RECOMMENDED] R6: ghost reason after a timed refusal, "Saving…" in two places (fixed)
- [RECOMMENDED] R7: storm warning priority and cards during unpacking (fixed)
- [RECOMMENDED] R9: cross meaning and range source (fixed)
- [RECOMMENDED] R10 / Visual: world dim as a post-process step could not dim the HUD under a menu (fixed: UI slate element)
- [RECOMMENDED] R12: open panel through the storm show (fixed: stays open, statement waits)
- [RECOMMENDED] R15: per-frame elements, revision gaps and catalog changes, panels built once (fixed)
- [RECOMMENDED] F2: card output range and words for unspaced scripts (fixed); F6 lines range (fixed); `statement_base_s` note off by one (fixed); design_px order constraint (fixed)
- [RECOMMENDED] Edge Cases: "999,999+" field width and capped fields; CI string check needs widths and typeface (fixed)
- [RECOMMENDED] Visual: statement contrast 4.5:1; reduced motion in unpacking (fixed)
- [RECOMMENDED] Game Feel: zero allocation binding, 0.5 ms advisory until a reference machine (fixed; OQ 8)
- [RECOMMENDED] Acceptance Criteria: split Logic and UI parts, palette-token colour test, knob not literal 12 m, boundary cases (fixed); criteria for 9 lesser rules listed as to-add with UX specs
- [RECOMMENDED] Preview sorted by severity; world markers on at-risk pieces; notice log; accessibility timing multiplier; unity-ui-specialist check of ui.md gaps (reported, OQ 9 to 13)
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md e2b3d161afe4d02a56e59c6f18d7c1df16c19d97
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/storms.md 59af73c01d479a536acccb2f429461b4bdba257d
Reviewed-Content-Hash: design/gdd/stash.md 332cac97c1ba988610aca49958b17c239901f4dc
Reviewed-Content-Hash: design/gdd/building.md 93da838f66ba0aa76c3cb2fa3f6929237064b9a8
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/session-and-authority.md c3093ff8cf716fd43d743301def4d1f12fc0220f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
