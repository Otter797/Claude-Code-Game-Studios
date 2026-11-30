# Stash — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, economy-designer, ux-designer, qa-lead, creative-director (senior)
Blocking items: 13 in-doc (all fixed) + 4 cross-doc (reported, not applied) + 1 scope decision (soft-lock) | Recommended: 16
Summary: The design is sound and fits the pillars: the haul stays in the pack, Unpack is one press, the hoard is visible on the piece, and the storm loss is real. But it had internal contradictions (items "moving with the first beat" yet staying; three disagreeing Unpack button states; a world shelter cue the Visual table denied), undefined input during the unpacking sequence (a held Enter could resend Unpack and close actions doubled as speed keys), a lidded crate that hid the hoard Pillar 5 relies on, no rule for the salvage crate Save & Load hands to Stash, a stale and circular F1, and many acceptance criteria that tested two things or rested on unstated fixtures. Cross-doc: Storms empties a stash whose roof fell the same storm, and a full pack at home before the first stash is a soft-lock.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R5: "Rocks, sticks and items move with the first beat" contradicted "items stay in the pack" (fixed: rocks and sticks only)
- [BLOCKING] R5 / UI Requirements / Edge Cases: Unpack button states and focus disagreed (fixed: one state table; `pack_empty`, `nothing_to_unpack`)
- [BLOCKING] R5: input during the sequence undefined; held Enter resent Unpack; Back/Interact counted as speed keys (fixed: requests ignored while it plays; only a fresh press of Confirm, Click, Quick Move or Alternate Click speeds it)
- [BLOCKING] F2: division by 0 at 0 ore; pops under one frame when held; vacuous constraint; AC's 40 ore outside the range (fixed: guard, `unpack_min_beat_s` pop grouping, constraint 16 × step ≤ max, range to `pack_slots`)
- [BLOCKING] R7 vs Visual table: "world cue" for shelter (fixed: panel line only)
- [BLOCKING] R3: reach measured to nothing defined (fixed: nearest point of the piece's collider; prompt only within reach, bound key glyph)
- [BLOCKING] R1 / R7 vs Storms R6 step 2: a felled piece is out of the model before `ClearStash` (fixed: container outlives the piece within `AdvanceTo`; `ClearStash` accepts a gone id; `stash_gone` refusal)
- [BLOCKING] Edge Cases (overflow) vs Save & Load R5 (fixed in-doc: Save & Load R5 named as expected rule; governance reported)
- [BLOCKING] R4: selection model incomplete; gear destination undefined (fixed: selected mark, Back clears, same-side reselect, carried side by area clicked, gear `cant_go_there`)
- [BLOCKING] R8 / Visual table: lid hid the hoard (fixed: open-topped crate, tier silhouettes, 10 m criterion)
- [BLOCKING] R11 (new): the salvage crate had no rule though Save & Load points to "Stash's take rules" (fixed: take-only, no Unpack, no shelter line, never cleared, never a cost source, gone when empty)
- [BLOCKING] F1: H stale (600 vs 622) and circular (`w_haul` = 600/15); assumed every slot holds ore (fixed: rebased on Asteroid World `expected_yield`, `reserved_slots` 4: 12.5 runs, 17.9 attempts; `w_haul` removed)
- [BLOCKING] Acceptance Criteria: "every rule has a criterion" false; ACs 2, 3, 4, 7, 10, 11, 14, 20, 22 failed as written (fixed: rewritten as 51 criteria, reason-code ids, frame budget 16.6 ms p95)
- [BLOCKING, cross-doc] Storms R6 step 3 reads `IsSheltered` after the cascade, emptying a stash whose roof fell that storm; Building should return pre-damage shelter (R7 states the rule; not applied to Storms/Building)
- [BLOCKING, cross-doc] Storms must not treat the salvage crate as a container piece (R11; reported)
- [BLOCKING, cross-doc] Save & Load / Economy: is `salvage` an Economy container (unlimited length vs 1 to 200 slots)? (reported)
- [BLOCKING, cross-doc] Economy keeps overflow slots after a lowered `slots`; Save & Load R5 moves those stacks out at load: which governs (reported)
- [BLOCKING, scope] Soft-lock: a full pack at home before the first stash (Pack refuses drops; a stash needs 4 rock 8 stick). Recommended home discard (Pack OQ1): Open Questions 8 (not applied)
- [RECOMMENDED] R5: Unpack moved materials before ore could, so a rock took the last slot from a gild (fixed: ore first)
- [RECOMMENDED] States: "Full" wrong; Empty ignored overflow; Removed missed Save & Load R5 (fixed)
- [RECOMMENDED] R4: Quick Move on an overflow slot could never bring it back in (fixed: own indexed slots first)
- [RECOMMENDED] R8: 4 × 6 layout vs `slots` 1 to 200 (fixed: validation equality; overflow panel-only)
- [RECOMMENDED] R3: no reason-code ids for Stash refusals (fixed: closed list)
- [RECOMMENDED] R4: request-time reach and stash-exists checks (fixed)
- [RECOMMENDED] States: co-op removal of an empty stash with a panel open (fixed: close with notice)
- [RECOMMENDED] R10: costs silently drain any stash in 12 m, sheltered or not (fixed: stated; "N from stash" display recommended to Building/Crafting, Open Questions 12)
- [RECOMMENDED] Edge Cases: storm is not a balance sink; ore piles up without limit; haul-in-pack cost restated; sealed-box and pre-storm draining strategies listed (fixed)
- [RECOMMENDED] Edge Cases: an exposed stash emptied while away; launch warning recommended, loss cap rejected (Open Questions 9, scope, not applied)
- [RECOMMENDED] R5: count-up shows stash worth, not the haul; "+N" recommended (Open Questions 11, not applied)
- [RECOMMENDED] UI Requirements: title, hint strip, Too far / Stash full messages, Reduce motion, screen-reader statement (fixed)
- [RECOMMENDED] UI Requirements: gamepad Interact/Confirm share a button (Open Questions 13, Alpha)
- [RECOMMENDED] F3: materials read coarsely; count steps by each ore's worth (count stepping fixed; materials Open Questions 10)
- [RECOMMENDED] Dependencies: downstream rows "Not written"; OQ1 answered by Run Flow; missing Save & Load salvage, Asteroid World, Home HUD rows (fixed)
- [RECOMMENDED] Main review's F1 unit "credits" finding withdrawn (Economy's data unit)
Receipt: the stash.md hash is the reviewed version (HEAD, before the in-doc revisions), so the revised file reads CHANGED and a re-review runs in full.
Specialist disagreements resolved by creative-director: loss cap rejected (Pillar 3) in favour of a launch warning; Home HUD's rule wins on hiding the forecast during Unpack (ux wanted it kept); "N from stash" displays are a recommendation to Building/Crafting, not a Stash requirement (economy wanted it required).
Reviewed-Content-Hash: design/gdd/stash.md 52c3ea4b6da5f0a3be82253312b5a40108e06db2
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/storms.md b8a752164a9e6df5d4ce308dc37edf74d4beae70
Reviewed-Content-Hash: design/gdd/save-and-load.md 7e367877143053a5c5a562f9837fe4ec27b52dc0
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 413a800616c081d8bfab12e5e03521b896c003a3
Reviewed-Content-Hash: design/gdd/run-flow.md 92ee59d5f3c9a28125fbbf903f18e91defa6212d
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 08531e2c8175021401b5468060182876b1c39337
Reviewed-Content-Hash: design/gdd/building.md 93da838f66ba0aa76c3cb2fa3f6929237064b9a8
Reviewed-Content-Hash: design/gdd/pack.md c21a0993112852da39a06be20787b11722ece52a
Reviewed-Content-Hash: design/gdd/crafting.md 6955747dd182c29dd8b8b33ec2b7fa40bd1b0c70
Reviewed-Content-Hash: design/gdd/asteroid-world.md 6cc2c86269342fa637b64add2b07b8ab19642174
Reviewed-Content-Hash: design/gdd/systems-index.md 1346b56919cc66543ef45493843ebfd3a9d58a01
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: M
Specialists: none (lean)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review chosen by the designer, scoped to two questions: are the prior review's blockers resolved in the doc, and does any MVP rule contradict another doc or make the system impossible to build. All 13 in-doc blockers are resolved as described; the 4 cross-doc blockers and the soft-lock are settled in the other docs (Storms R6 step 3 reads Building's `shelteredAtStart`; Storms never clears the salvage crate; Economy R4 makes `salvage` a container; Economy's Edge Cases and Save & Load R5 agree a stash never keeps overflow slots; Pack R5a adds the home discard). The freshness check read CHANGED (the doc was revised), so the skill would ask for a full review; the designer's narrow scope was applied instead.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Edge Cases / Dependencies: stale "reported" wording on overflow governance and Storms step 3 (fixed in the doc this pass)
- [RECOMMENDED] Dependencies: duplicated Upstream table header (fixed)
- [RECOMMENDED] R7: Storms also calls `ClearStash` for the hammer rack (Tools & Gear R13); R7 now says so
Reviewed-Content-Hash: design/gdd/stash.md 5b88b29b6a550357593ddcbffba1c8d91a944ba0
Reviewed-Content-Hash: design/registry/entities.yaml 173365189025c05ce289328ad4992249d80a9bcc
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/storms.md b24e050fb405f6161c2e9ff7c24a1e4b81a787d3
Reviewed-Content-Hash: design/gdd/building.md e1a912af377d6298d585ec90fdedffcf68aba4e1
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 2ec908422aa4e8683cb211067aa2eb610dd792cd
Reviewed-Content-Hash: design/gdd/save-and-load.md 0302c0abd6529abc2b2d06b969021dce0fa7913c
Reviewed-Content-Hash: design/gdd/pack.md 67f74348b3d4d78c30dffc3b3b621ad811af057f
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 6189011ae6e35aab38a0448213ad6d5c6ca38c93
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 47237997d326bc8a67af0f3ff7db8ba7ca4f6a36
