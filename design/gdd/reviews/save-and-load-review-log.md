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
