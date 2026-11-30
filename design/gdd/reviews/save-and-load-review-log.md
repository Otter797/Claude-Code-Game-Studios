# Save & Load — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: systems-designer, qa-lead, game-designer, unity-specialist, creative-director (senior)
Blocking items: 7 | Recommended: 15
Summary: The design is sound (8/8 sections, the write path follows ADR-0002 and ADR-0003, R4's outcome table is clear), so not a rethink. But a real softened loss exists: mid-run, backup 1 is the pre-launch save with no run marker, and the game loads it by itself when the main file is missing or unreadable, returning the pack; the header's "no softened loss found" was wrong. Version 1 lacks fields two siblings need (`profileSeed`, `previousStormAtMs`), number types disagree across three docs, R5 had holes and an "else lost" path that breaks the Overview's patch promise, the Windows write path leans on an atomicity no OS replace gives, and several acceptance criteria were non-deterministic.
Prior verdict resolved: First review
Findings:
- [BLOCKING] Edge Cases (degenerate strategies): backup 1 mid-run has no marker; deleting or corrupting the main file returns the pack (game-designer, creative-director). Fix needs a note schema change: Open Questions 9 (not applied)
- [BLOCKING] R2: no saved `profileSeed` (Run Flow F1, Storms R2 seed) or `previousStormAtMs` (Storms F1): Open Questions 11 (schema, not applied)
- [BLOCKING] R2 / F1: clock typed double here and in Session & Authority F4, 64-bit integer in Storms; JSON 64-bit precision and culture-invariant formatting unspecified: Open Questions 11 (schema, not applied)
- [BLOCKING] R5: gather spot ids treated as catalog ids; `clock.nextStormStrength`, tools, run-marker items, `runMarker.destination`, `bestHaulByDestination` keys and smaller containers uncovered; routing order and order against abandoned-run resolution undefined (fixed: per-field table)
- [BLOCKING] R5: "else lost" contradicts the Overview's "never lost to an update": Open Questions 10 (schema, not applied)
- [BLOCKING] R3 / Edge Cases: Windows replace not atomic; temp deleted even when it is the newest save; backups shifted before the replace and worn away by retries; lock taken before the process knows it hosts: Open Questions 13 (ADR-0002, technical-director; lock mechanism fixed in-doc)
- [BLOCKING] Acceptance Criteria: AC17 and AC22 non-deterministic, AC23 tests catalog validation instead of an owner CI test, AC25 machine undefined, AC1 part count wrong; many edge cases uncovered (fixed: rewrites and AC31 to AC41)
- [RECOMMENDED] R4: notice order "table order" contradicted Edge Cases and AC10 (fixed: fixed order backup, removed content, abandoned run)
- [RECOMMENDED] R4: removed-content notice showed raw ids and a path (fixed: display names, Open save folder button)
- [RECOMMENDED] R4: abandoned-run wording read as blame after a real crash (fixed)
- [RECOMMENDED] R4 / Edge Cases: duplicate piece id could not reach a backup (fixed: inconsistent file goes through Loaded from backup)
- [RECOMMENDED] R5 / R6: `dest_default` vs `dest.rock.near` (fixed: both named)
- [RECOMMENDED] R5: pieces left unsupported by a removal: Building's call (Open Questions 12, not applied)
- [RECOMMENDED] R8 / Edge Cases: archive described as rename and as copy-then-remove; recovered and pre-migration copies not covered; vague confirmation (fixed; atomicity in Open Questions 13)
- [RECOMMENDED] R9 / F4: retry budget per operation while a write does four operations; timeout range stale (fixed: one budget per write, range 5 to 30)
- [RECOMMENDED] Tuning Knobs: `size_budget_kb` is a test budget, not tuning (fixed)
- [RECOMMENDED] F1: no upper limit on a note's clock (Open Questions 15, not applied)
- [RECOMMENDED] F2: bound ignores a note queued behind a waited write; "in the player's favour" false for crops and market (fixed)
- [RECOMMENDED] F3: omits format 2 and 3 parts (fixed: test save fills every part)
- [RECOMMENDED] R6: `1 → 2` writes `launched` empty for a player who has flown (Open Questions 16, approved format, not applied)
- [RECOMMENDED] R2 / R6 / Open Questions 2: stale free-position wording; Building settled it (fixed, OQ2 closed)
- [RECOMMENDED] Dependencies: eight written dependents listed as "Not written" (fixed); Menus & Settings and Home Valley rows to sync (Open Questions 12)
Reviewed-Content-Hash: design/gdd/save-and-load.md db640cfb362d83c14cf7ad8d7c900b3da8209a96
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 6b7f10ffd5912d67e864adf5052f950f27261136
Reviewed-Content-Hash: design/gdd/storms.md cd6a047cefb4a3b73048012a4eaabc654f21afe5
Reviewed-Content-Hash: design/gdd/run-flow.md 7844b6e031bd5275fc28d17434d83eee93f31e6b
Reviewed-Content-Hash: design/gdd/building.md 70732ad6557a0fd58b5af8e9666413580ba21298
Reviewed-Content-Hash: design/gdd/stash.md 52c3ea4b6da5f0a3be82253312b5a40108e06db2
Reviewed-Content-Hash: design/gdd/pack.md 8ee2e24194f02e0bff80ff7dcf83fb9c2bd8020a
Reviewed-Content-Hash: design/gdd/tools-and-gear.md ee731d0830a49d67bf7f40795b66671d0971bab2
Reviewed-Content-Hash: design/gdd/crafting.md 6955747dd182c29dd8b8b33ec2b7fa40bd1b0c70
Reviewed-Content-Hash: design/gdd/menus-and-settings.md a4737320124ed50f1c1e86eaa4f27e5b79f15c49
Reviewed-Content-Hash: design/gdd/home-valley.md ef3c13bbdce7b84bc6ade5cf2a5257e9d2f74e7c
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md def2253e02892bf4dec64c90c56cdb7f59a0c42c
Reviewed-Content-Hash: design/gdd/ship-and-destination-map.md 7ad696a4a6840fd007074ccb02eb43737d3892e6
Reviewed-Content-Hash: design/gdd/farming.md e0f6d8ec03567ac75bbae4a8d0b1582e5c1d8846
Reviewed-Content-Hash: design/gdd/market-and-trading.md cbcca13c0898a44ed58b7a4ba9a50f4d4ba9d7fc
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Note: the target's hash stamps the document as reviewed (commit bf63bd1, before revision 1). Session & Authority, Game Data & Tuning and Home Valley were being revised by other review sessions at the time; their hashes are the working-tree state read.

### Revision 1 — 2026-11-29 (not a review)
In-doc fixes applied in the same side session at the designer's standing approval: R4 fixed notice order, display names and no paths, fact-not-blame abandoned-run wording, inconsistent files fall back to a backup; R5 rewritten as a per-field table (spot ids left to Home Valley, storm strength to normal, routing order, runs before abandoned-run resolution); R3 lock held open for the store's life; R8 archive procedure and wording; R9 and F4 one retry budget per write, timeout range 5 to 30, cross-set constraint an owner CI test; `size_budget_kb` a test constant; F2 and F3 bounds widened; Edge Cases correct the false backup claim and record the open hole; Dependencies rebuilt; AC1, AC4, AC6 to AC12, AC16, AC17, AC18, AC21 to AC25 rewritten, AC31 to AC41 added. Not applied (schema, ADR or sibling changes): Open Questions 9 to 16. Status In Revision; a re-review decides Approved once the designer has answered Open Questions 9 to 11.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 10 | Recommended: 12
Summary: Re-review after revision 1 and the four format decisions. The architecture holds (8/8 sections, ADR-0002/0003 write path, R5 lossless with salvage), so not MAJOR, but the backup-hole fix in R7 was imprecise: it broke Run Flow's run counter and repeated the run seed, never said when the note's run fields change (leaving the hole open for 30 s after launch), could resolve one run twice, let R5 route home items into a pack about to be lost, and did not define the case where a run ended and its end save was lost. The Windows write path's required outcomes were left wholly to Open Questions 13, a failed run-start replace could reopen the hole through a deleted temp file, R1 left the 64-bit number form open before the freeze, the Editor could lock itself out across Play Mode, and much text was stale after the decisions.
Prior verdict resolved: Partly. Prior blockers 1, 2, 3, 5 resolved by the designer's decisions; 4 and 7 resolved; 6 (Windows write path) narrowed to the mechanism.
Findings:
- [BLOCKING] R7: rebuilt-from-backup run added abandonedRuns without runsStarted (Run Flow F3 invariant; run seed repeats) (fixed: the store rebuilds the launch save incl. runsStarted += 1; Session & Authority resolves normally)
- [BLOCKING] R7: when onRun and launchClockMs change was undefined; a failed launch could be read as a run (fixed: note after each successful run-start, run-end and resolution write)
- [BLOCKING] R7: equal clocks let one run resolve twice (fixed: resolution writes onRun false; residual crash window accepted, no item lost)
- [BLOCKING] R7 / R5: R5 routed home items into the pack R7 then destroyed; which save clock was compared was ambiguous (fixed: check runs before R5 on the file's clock)
- [BLOCKING] R7 / Edge Cases: run ended, end save lost, backup with marker loads (fixed: resolves as a loss with non-blaming wording; creative-director's return-the-kit option not taken, it lets a dead player delete the main file for the kit)
- [BLOCKING] R3: write-path outcomes left to OQ13; failed run-start replace + deleted temp reopens the hole (fixed: four required outcomes incl. temp promotion; mechanism and ADR-0002 revision still OQ13)
- [BLOCKING] R3: lock held across Editor Play Mode without domain reload (fixed: release on Play Mode exit and quitting, AC51)
- [BLOCKING] R1: 64-bit integers "numbers or strings" leaves format 1 open (Open Questions 17, format decision, not applied)
- [BLOCKING] Stale text after the decisions: Status, CD header, Edge Cases "OPEN HOLE", backup-marker and temp bullets, Dependencies "except OQ11", AC preamble, Decisions items 6 and 11, OQ4 (fixed)
- [BLOCKING] Acceptance Criteria: AC1 counts (12/14/15), AC12 "rock is lost", AC26 empty launched, AC42 positive-only and under-specified, AC44/AC45 untestable as written (fixed; AC47 to AC52 added)
- [RECOMMENDED] R7: unknown note version reopens the hole (fixed: every note version read, stored samples); negative or inconsistent note clocks (fixed)
- [RECOMMENDED] R7 / Edge Cases: deleting both files, deleting the note at home: stated as accepted residues (fixed)
- [RECOMMENDED] R5: placement by Economy's Add order and accepted kinds; salvage units not sunk (fixed)
- [RECOMMENDED] R1 / R4: duplicate JSON keys must be reported, keys invariant decimal strings (fixed)
- [RECOMMENDED] R3: engine values captured on the main thread; lock open retried (fixed)
- [RECOMMENDED] R8 / Edge Cases: removal order and stop on failure; "rename" wording (fixed)
- [RECOMMENDED] AC25: reference machine still unnamed (gated on OQ14, story precondition)
- [RECOMMENDED] OQ9: ADR-0003 Decision 8 note fields not amended (reopened as a story-readiness gate, technical-director)
- [RECOMMENDED] Cross-doc: Session & Authority Loading→Resolving trigger and Resolving row name only "a run marker was found"; must include R7's rebuilt marker (not applied: other doc)
- [RECOMMENDED] Cross-doc: Ore & Item Economy lines ~423, 506, 740 and AC44 send R5's unplaceable remainder to the removed-at-load sink; R5 and Economy ~365 send it to salvage (not applied)
- [RECOMMENDED] Cross-doc: Run Flow to note R7's rebuilt launch save (runsStarted += 1) and show the extraction result only after the run-end write lands (not applied)
- [RECOMMENDED] R6: 1→2 writes bestHaulByDestination {near: 0} when runsStarted 0 (Open Questions 18, approved migration, not applied)
- [NICE] F2 ceiling over full ranges 150 s; F3 omits salvage and string bytes; profileSeed signedness and draw source; more Integration ACs (client-only process, hand-restored archive) (not applied)
Reviewed-Content-Hash: design/gdd/save-and-load.md c59223899868fca25982948d9f0c7989b31f6a15
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/run-flow.md 409820afad4301bd05b04406a1bdb794569bfeff
Reviewed-Content-Hash: design/gdd/building.md 62361c5e2582f8abd94e18c4dfac756baa4e4650
Reviewed-Content-Hash: design/gdd/stash.md f792abfdd3ea568c45e5366be760c5c3aa98beb7
Reviewed-Content-Hash: design/gdd/pack.md a54d4864ede30aa3e95c3fa6e123038c6113d7ad
Reviewed-Content-Hash: design/gdd/tools-and-gear.md c5fd705722a54401af3803e67fcd80dd64cf7046
Reviewed-Content-Hash: design/gdd/crafting.md 02b5585f29d47b4ad172dd108ea4a5ca26d7dc8e
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 60d0a8745a191b9e9137656c51591f164c3bb762
Reviewed-Content-Hash: design/gdd/home-valley.md a74bada785b566666db6657e6b7441930a63b4b5
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md fdd1c85fdd6b18be2d8d71dc8045dec81a61d55d
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 8664f4f4dbdbd727b4352c77dae3bbba2c14239e
Reviewed-Content-Hash: design/gdd/ship-and-destination-map.md 89a0270dc675ff534caacbf76383a551f3ab227b
Reviewed-Content-Hash: design/gdd/farming.md f5e36fb976c39bd72619b4e91ad6cad5196c91ab
Reviewed-Content-Hash: design/gdd/market-and-trading.md c4b52479f567268de474998b1324dc427e3ea2af
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Note: the target's hash is the committed version reviewed (HEAD a4297a9), before revision 2, so the next check reads CHANGED and a re-review runs. Sibling hashes are the working-tree state read; other review sessions were revising some of them at the time.

### Revision 2 — 2026-11-29 (not a review)
In-doc fixes applied in the same side session at the designer's standing approval: R7 rewritten (note run fields change only after the matching write succeeds; check before R5 on the file's clock; rebuilt launch save with runsStarted += 1 resolved by Session & Authority; run-ended-but-end-lost resolves as a loss with non-blaming wording; accepted residues stated; every note version readable); R3 required write-path outcomes (temp promotion, rotation once per successful replace, first write, note write) and Editor lock release; R1 duplicate keys and number comparison; R4 rows and load order; R5 placement by Economy's Add order; R8 removal order; Edge Cases, Dependencies, Status, decisions and criteria brought up to date; AC1, 12, 26, 42 to 46 rewritten, AC47 to 52 added. Not applied: Open Questions 17 (64-bit number form, format decision), 18 (1→2 bestHaulByDestination), the ADR-0003 and ADR-0002 amendments (OQ9, OQ13), and the cross-doc fixes in Session & Authority, Ore & Item Economy and Run Flow. Status stays In Revision; a re-review decides Approved once the designer answers Open Questions 17.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review chosen by the designer to end the full-review loop; only two questions decided the verdict: are the prior entry's blockers resolved in the doc, and does any MVP rule contradict another doc or make the system unbuildable. All ten prior blockers are resolved (R7 rebuild with runsStarted += 1, note field timing, single resolution, check before R5 on the file's clock, run-ended-but-end-lost as a loss, R3's four outcomes, Editor lock release, R1 plain JSON integers per the designer, stale text, criteria). Two small items failed question 1/2 and were fixed in-doc in this pass, so the verdict is APPROVED. Freshness check read CHANGED (doc revised), so the full doc was read; the narrow scope was applied as instructed.
Prior verdict resolved: Yes
Findings:
- [BLOCKING, fixed] Edge Cases (Loading): "count above what the slot holds ... kept as is" contradicted R5's lowered-count-limit split and Ore & Item Economy's "a slot over its cap never comes from a save" (rewritten to the split; carried overflow slots for lowered `slots` stated)
- [BLOCKING, fixed] Status line still said a format decision (OQ17) was waiting on the designer (updated)
- [RECOMMENDED] R7: if the run-end write lands but its note fails and the main file is later lost, backup 1 (the run-start save) resolves with the blaming wording, not the "couldn't be recovered" one; outcome identical, wording only
- [RECOMMENDED] Open Questions 9 and 13: ADR-0003 Decision 8 note fields and ADR-0002 Decision 6 write-path revision owed by the technical-director (story-readiness gates, not blockers of this doc)
- [RECOMMENDED] Open Questions 3: systems index Depends On rows for Home Valley, Pack, Tools & Gear, Crafting (other doc)
Cross-doc check: Session & Authority (Resolving row and Loading→Resolving name R7's rebuilt marker), Run Flow (launch step 6 notes the rebuild's runsStarted += 1), Ore & Item Economy (remainder to salvage, removed-at-load only for retired/unknown ids, overflow slots only on carried containers) and Game Data & Tuning (OQ12 split) all agree with this doc; the prior entry's three cross-doc recommendations are now applied in those docs.
Reviewed-Content-Hash: design/gdd/save-and-load.md a9afef9c363aea6d92d67defbddded9838c7650a
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 3225d669312523c05cfa49b83677a80fac2ed4f3
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 4583c9b9302e41befe16c48443e478c2d086b240
Reviewed-Content-Hash: design/gdd/pack.md 6020e0d6373f3bf184d6ca2976823c65792a8014
