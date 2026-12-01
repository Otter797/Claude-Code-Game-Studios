# Review Log: Game Data & Tuning

## Review — 2026-11-27 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 10 | Recommended: 6
Summary: The architecture is sound and serves Pillar 2: one validated catalog, fail-hard on bad data, each system handed only its own set, and the Simulation never reading assets. But formulas D1, D2 and D4 and the acceptance criteria are not yet precise enough to code or test against. Unity 6.3 constraints (ScriptableObject mutation in Play Mode, an error screen loaded without Addressables, the scope of "packed" data) must also be stated before ADR-0004. Rulings on the specialists' disagreements: keep fail-hard in every build; specify D4 and the retired list now but defer the R13 join check; add an `apply` field to R3 now and leave profiles open; assign shared values provisionally (Pack owns `full_pack_slow`, Run Flow owns `safe_radius`).
Prior verdict resolved: First review
Findings:
- [BLOCKING] Formulas D2: an off-grid max breaks the step grid and the rounding mode is unspecified; use an integer grid index with round-half-up, round results to the step's decimals, and make the panel read-only when min = max
- [BLOCKING] Formulas D1 / Core Rules R3: the default step (max − min)/100 is fractional for int ranges and is never validated
- [BLOCKING] Formulas D1 / Core Rules R5: no type and sign table per unit (share+int, bool with a range, negative counts, hp, seconds or credits, multiplier ≤ 0); the `ratio` catch-all defeats unit checks
- [BLOCKING] Formulas D4: canonical text is not portable across Mono and IL2CPP; hash the IEEE bits, normalise −0, fix the ordering, add a golden vector
- [BLOCKING] Core Rules R8/R12: authoring assets must be read once into immutable values; only "keep" writes back (Play Mode ScriptableObject edits persist in the Editor, so AC22 would fail)
- [BLOCKING] UI Requirements / States: the catalog source and data error screen must load without Addressables, with hard-coded English strings; Ready never waits on display assets
- [BLOCKING] Core Rules R11: overstates "packed"; reword to "never reads data outside its own build content", put tamper-proofing out of scope, and keep catalog data out of remote content updates
- [BLOCKING] Core Rules R9: missing key uniqueness within a set, definition field completeness and unknown fields, a per-field expected-kind table, check order and cascade suppression, and where key declarations live
- [BLOCKING] Core Rules R12: live-tuning concurrency; one Authority queue, at most one revision per tick, saves record no revision
- [BLOCKING] Acceptance Criteria: the claim "every rule has a criterion" is false (R3, R4, R7, R8); fix AC13, 15, 16, 17, 18 and 19, split AC24, classify real-asset tests as Integration, mark AC23 and AC26 provisional on Storms; plus the schema items from the rulings (`apply` field in R3, one-owner rule and no-duplicate-key check in R4)
- [RECOMMENDED] Core Rules R3: optional cross-key `constraints` list (walk ≤ sprint, interval_min ≤ interval_max, leash > aggro > see)
- [RECOMMENDED] Tuning Knobs: stat blocks and recipes belong on definitions, not tuning (tough_*, burrower_*, spitter_*, drill2_*, canister_*)
- [RECOMMENDED] Core Rules R3: make `provisional` gate release-candidate builds; lighten the per-record boilerplate
- [RECOMMENDED] Open Questions: close OQ2 by stating that every Simulation system depends on this one implicitly
- [RECOMMENDED] Core Rules R2: give the id grammar as a regex and widen AC2's cases
- [RECOMMENDED] Dependencies: hand to ADR-0004 the three-assembly split (rule on Vector3/Mathf in the Simulation), no static catalog, an awaited bootstrap gating StartSolo/LoadAndWait, and a parser that rejects unknown and missing fields
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 138b8598e89fb6496fb3f169bf9473c264b2a1e9
Reviewed-Content-Hash: design/registry/entities.yaml dfeacb02917f751cb1dfd88cf490c7ec3d8d2d0f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/systems-index.md 68291e60595039beeb36f59448e859fbe2019d93
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: prototypes/star-haul/config.js 55a14141ee3b2ccb741b84b9fe7e0e1979f5ce38

### Revision 1 — 2026-11-27 (not a review)
All 10 blocking items and the recommended items revised in the same session, at the designer's request ("Revise it here"). The creative-director's rulings (a)-(d) were applied as decided; the GDD lists them as decisions 12-17. Recommended items included: the cross-key `constraints` list, numbers for one thing moved onto definitions, `provisional` gating release candidates, OQ2 closed, the R2 regex, and the ADR-0004 hand-offs. Deferred as nice-to-haves: tuning profiles (OQ4), a display-coverage check, and retired-list tooling. Acceptance Criteria rewritten (45 criteria, with a traceability table). Status set to In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 12 | Recommended: 14
Summary: Revision 1 resolved all ten first-review blockers; the architecture is sound and no pillar or scope question is open. What remains is precision and contracts: float width, the D2 grid and the D4 byte layout would come out differently for two implementers, R9 check ownership is unclear, and the live-tuning loop lacks a re-injection contract and a safe "keep". Rulings: `live_tuning_enabled` and live re-injection are blocking; the negative-rounding tie rule folds into the D2 grid fix; dev-only out-of-range live edits rejected for MVP (validate-on-save instead); definition-field ranges move to a per-kind limits record in data, keeping the schema number-free.
Prior verdict resolved: Yes (all 10 prior blocking items)
Findings:
- [BLOCKING] Core Rules R3 / Formulas D3, D4: float width never stated; rules view holds floats as double, systems narrow on intake (AC20, AC22 restated)
- [BLOCKING] Formulas D2: `d` not recoverable from stored numbers, default step collapses the grid, absolute epsilon lets a position exceed max, two conflicting tie rules; use a scaled-integer grid, distinct positions clamped to max, one tie rule on the index
- [BLOCKING] Formulas D4: sort key ties for value/min/max/step/unit/apply; type tags, enum/string/id/list/pair and absent-field encoding undefined; golden vector from an independent hasher
- [BLOCKING] Core Rules R3 / R9: no type set for non-numeric definition fields (enum, id(kind), list, record)
- [BLOCKING] Core Rules R1 / R9: definition-field ranges sit on each instance; move to a per-kind limits record; add constraints between fields of one definition
- [BLOCKING] Core Rules R9: check ownership; check 7 unit/type, check 8 ranges/signs, a check for rationale, apply, type, owner and well-formed constraints; AC12 and AC15 name their checks
- [BLOCKING] Core Rules R9: cascade wording contradicts AC5; "a reference to an id that failed check 2 or 3 is not reported"; settle retired references (Edge Cases, AC3)
- [BLOCKING] Tuning Knobs: `live_tuning_enabled` as one data record cannot differ per build and splits the fingerprint; make it compile-time, strip the panel from release, keep it out of the catalog and D4
- [BLOCKING] Core Rules R8 / R11: start-up-scene bootstrap breaks Play-from-any-scene; with domain reload off statics leak; bootstrap via RuntimeInitializeOnLoadMethod, reset at SubsystemRegistration, add an AC
- [BLOCKING] Core Rules R12: no live re-injection contract; name the mechanism, require `apply: restart` for systems that precompute, ask Session & Authority for the live path
- [BLOCKING] Core Rules R12: "keep" writes one value and can leave a broken constraint on disk; validate the whole set and write all or nothing
- [BLOCKING] Dependencies / Interactions: stale (Session & Authority, Input, Ore & Item Economy exist; Input missing; `tuning.economy` should be `tuning.ore_and_item_economy`; Save & Load gets three answers)
- [RECOMMENDED] Core Rules R11: name allowed build-content sources, ban StreamingAssets, CI check that no rules asset is in an Addressables group, display data in separate assets via AssetReference
- [RECOMMENDED] Acceptance Criteria 24: PlayMode test in an IL2CPP player; link.xml for SHA256
- [RECOMMENDED] Acceptance Criteria 33: measure scene deserialisation; budget out of the catalog it measures
- [RECOMMENDED] Core Rules R3 / R9: define "release-candidate build"; gate provisional at build time
- [RECOMMENDED] Core Rules R5 / D1: int64 range arithmetic; add `hz`; rein in `level` (Ore toughness is seconds per piece)
- [RECOMMENDED] Core Rules R3: constraints cannot express Session & Authority's product rule
- [RECOMMENDED] Formulas D1 / D2: "first click only snaps" vs snap-and-move
- [RECOMMENDED] Core Rules R12: validate on asset save in the editor; keep updates rationale and provisional; export changes from development players
- [RECOMMENDED] Core Rules R1: category for player-overridable defaults (look_sens, stick_deadzone)
- [RECOMMENDED] Core Rules R3: make `apply: restart` the safe default
- [RECOMMENDED] Core Rules R9: ownership of shared definition fields across owners (Ore's common fields on tool and gear)
- [RECOMMENDED] Acceptance Criteria: AC13 banker's-rounding case; AC29/32/43 provisional on ADR-0004; R9 asset field a list; split AC40; rename the "Data" type
- [RECOMMENDED] Acceptance Criteria: untested clauses (passed values live, in-session load keeps live values, reset as one revision, R11 remote content); AC25 to AC28 fixes
- [RECOMMENDED] Open Questions: log dev-only out-of-range live edits for after the playable build
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 0a88e110b40895b7451b2759c0c26cf7e215dc3b
Reviewed-Content-Hash: design/registry/entities.yaml 678b96de87a9a61989869e1bc298460ecab0d0bc
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/systems-index.md 56183b7bf4c1fee922bc1f5c5cb438b87736b3ec
Reviewed-Content-Hash: design/gdd/session-and-authority.md 56052cdb82245100a8deb59e2984580acc240911
Reviewed-Content-Hash: design/gdd/input.md f385068b2c3dd573b538fb000c6f5d9a794ed947
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md b0a3d3490bad7892071a78cd9aa307382ace6c4a
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: prototypes/star-haul/config.js 55a14141ee3b2ccb741b84b9fe7e0e1979f5ce38

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 10 | Recommended: 11
Summary: A second, parallel re-review run by the `/design-review` side session (the review recorded above in c02cc46 ran at the same time from another session; both reached NEEDS REVISION with largely the same findings). Nine of ten first-review blockers are resolved; what remains is precision (D2's decimal count and grid, float width, the D4 layout), batch validation of live changes, a safe "keep", live values reaching client-side readers, and drift against the three sibling GDDs now written. Rulings: fail-hard stays; compile-time gate for live tuning; floats are doubles; joins refused by fingerprint, not revision.
Prior verdict resolved: Yes (9 of 10 fully; D2's fix introduced new defects)
Findings:
- [BLOCKING] Formulas D2: `d` taken from min and step only (a 0..1 range with no step gets d = 0 and duplicate positions); define over min, max and effective step with a portable round-trip count, scaled-integer grid, k_max cap
- [BLOCKING] Core Rules R3 / D3 / D4: float precision never stated; rules-view floats are 64-bit doubles from parse
- [BLOCKING] Core Rules R12: requests valid alone can break a constraint together in one batch; re-check the combined revision
- [BLOCKING] Core Rules R12: "keep" can write an asset that fails validation at next start
- [BLOCKING] Core Rules R10 / R12: live changes never reach Input and Player Controller, which read tuning outside the Simulation
- [BLOCKING] Game Feel: "next frame, about 17 ms" contradicts Session & Authority's 30 Hz tick and pause; restate as next tick, "queued (paused)" on the panel
- [BLOCKING] Core Rules R8 / R11: start-up depends on the start-up scene; Play from any scene with domain reload off
- [BLOCKING] Formulas D4: sort key, type tags, enum, absent-field and list encodings unspecified
- [BLOCKING] Dependencies / Interactions / Tuning Knobs: stale against Session & Authority, Input and Ore & Item Economy (`tuning.economy`, prototype ore values, holdable-field ownership)
- [BLOCKING] Acceptance Criteria: AC12 check numbers, AC15 maps to no check, ADR-0004-dependent ACs not provisional, AC9 git history, AC26 split, traceability overclaims (read-once, Addressables group, passed values, load keeps live values, retired message, reset)
- [RECOMMENDED] Tuning Knobs: `live_tuning_enabled` as data contradicts the build provider; compile-time gate
- [RECOMMENDED] Core Rules R12 / Edge Cases: joins refused by fingerprint instead of revision > 1
- [RECOMMENDED] Core Rules R9: unreadable asset cascades into missing-key records
- [RECOMMENDED] Core Rules R3: define release-candidate build and gate provisional at build time
- [RECOMMENDED] Core Rules R3: constraints require same unit and numeric operands
- [RECOMMENDED] Formulas D1: finite(max − min)
- [RECOMMENDED] Dependencies: parser with invariant culture; generated data manifest with a CI check
- [RECOMMENDED] UI Requirements: reset returns to revision 1, never re-reads assets
- [RECOMMENDED] Edge Cases: development-only storm reschedule (deferred to the ADR-0004 list)
- [RECOMMENDED] Core Rules R3: `restart` requires a reason
- [RECOMMENDED] Core Rules R2: retired list cited as R9, defined in R14
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 0a88e110b40895b7451b2759c0c26cf7e215dc3b
Reviewed-Content-Hash: design/registry/entities.yaml b5a525057786c8368c6935448e7676191646fde3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/session-and-authority.md 56052cdb82245100a8deb59e2984580acc240911
Reviewed-Content-Hash: design/gdd/input.md f385068b2c3dd573b538fb000c6f5d9a794ed947
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md b0a3d3490bad7892071a78cd9aa307382ace6c4a
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

### Revision 2 — 2026-11-28 (not a review)
Every blocking item from both 2026-11-28 reviews revised in the same side session, at the designer's standing approval: D2 rebuilt on a scaled-integer grid; doubles throughout; combined-revision check, safe "keep" and "keep set", reset to revision 1, "queued (paused)"; readers outside the Simulation get the published revision; compile-time gate; joins by fingerprint; scene-independent start-up; D4 layout with a type-tag table and hand-written golden hex; R9 field types, check-order and cascade wording (retired references always reported), tuning records under check 4; the per-kind limits set (R1) added by the c02cc46 session kept; shared holdable fields owned by Ore & Item Economy; unit `hz`; stale tables fixed; 11 acceptance criteria added (46 to 55, plus 9b, 26b, 40b) and the traceability table brought up to date. The CD rulings are decisions 18 to 27. Status In Review; a fresh-session `/design-review` decides Approved. Note: the hashes above stamp the documents as reviewed (before this revision), so the next review sees the target as CHANGED.

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: systems-designer, qa-lead, unity-specialist, game-designer, creative-director (senior)
Blocking items: 9 | Recommended: 14
Summary: Third re-review (revision 2). The earlier AC blockers and most rule blockers are resolved and the design holds, but D1, D2 and R3 still compute in doubles, so the doc's own formulas reject valid data (0.1 to 0.3 with step 0.2) and can overflow int64 (a default step with 19 decimals). The R1 limits sets collide with R4 and check 6, and the catalog's boundary is unclear now that sibling GDDs push test budgets, cross-set checks, layout and dev switches into it. Rulings: all arithmetic on scaled integers from the authored text; limits become `limits.<kind>` records plus a shared `limits.holdable`; degrees replace radians and `m_per_s2` is added; budgets and cross-set rules are CI tests, not data; `live_tuning_enabled` and `catalog_load_budget_s` leave the catalog; a diagnostic fingerprint in the save is allowed.
Prior verdict resolved: Partly (AC blockers, doubles, D4 layout, safe keep, scene-independent start-up intent resolved; D2 grid, R9 constraint check and limits sets not)
Findings:
- [BLOCKING] Formulas D1 / D2 / Core Rules R3: default step, step and range clauses, and nearest index computed in doubles; no magnitude bound; count decimals from the text token and work on int64 scaled integers
- [BLOCKING] Core Rules R1 / R4 / R9: limits sets collide on shared holdable fields, break R4 naming and ownership
- [BLOCKING] Core Rules R9: no check that constraints are well formed; in-definition constraints have no check
- [BLOCKING] Core Rules R5: units the sibling GDDs need (degrees, m/s²) are missing; Home Valley, Save & Load and Input conflicts flagged to owners
- [BLOCKING] Core Rules R8 / R11: error screen and data "reached from the start-up scene" contradicts start-up from any scene
- [BLOCKING] Core Rules R12: batch "later wins" contradicts the sequential check; next_run re-check, held changes across a join, reset vs apply
- [BLOCKING] Acceptance Criteria 32: checks only the file, not the in-memory asset
- [BLOCKING] Acceptance Criteria / traceability: limits and shared fields overclaimed; D2 tie, default-step decimals, decimals() vectors, next_run re-check missing; "modified" wording contradicts itself
- [BLOCKING] Dependencies / Player Fantasy / Edge Cases: downstream table stale (Home Valley, Player Controller, Save & Load, Pack exist); "next frame" residue; pack_slots example is a restart key; save fingerprint wording vs Save & Load
- [RECOMMENDED] Tuning Knobs: `live_tuning_enabled` and `catalog_load_budget_s` are not game data
- [RECOMMENDED] Dependencies: SHA-256 under IL2CPP stripping, explicit-shift byte writes, hash marked decided
- [RECOMMENDED] Acceptance Criteria 42 / 50 / 54: IL2CPP has no managed DLLs; implicit bundle inclusion; RC build recognition
- [RECOMMENDED] Core Rules R10: revisions are published in-process; readers swap at their own update
- [RECOMMENDED] Formulas D4: bool absent attributes, record field outside a list
- [RECOMMENDED] Core Rules R9: schema type vs limits type never compared
- [RECOMMENDED] Core Rules R12: validate assets on editor save as the fail-hard safety valve
- [RECOMMENDED] Acceptance Criteria: AC2, 6, 12, 15, 20, 26b, 27, 36, 47, 51, 53, 55 polish; record asset and set fields as lists; rename the "Data" type
- [RECOMMENDED] Open Questions: co-op live tuning decided before Tier 2a playtests; export from development players deferred
- [RECOMMENDED] Edge Cases: auto-pause default in the editor (passed to Session & Authority)
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 22b2414d61b302121046b75b87f54d25e342a7ba
Reviewed-Content-Hash: design/registry/entities.yaml 12cd532b71fc5f95129037b1aa91896d5a34164a
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/session-and-authority.md f37a68281a0fd4afd3cb7fba25e689512daff35a
Reviewed-Content-Hash: design/gdd/input.md 6c2d7fb845c3742dc665e7b98075adc21ce5afcd
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md b7bdd4cbc713caad156e0a73eb06f80b0687dec2
Reviewed-Content-Hash: design/gdd/home-valley.md 5c961ce5cd566ede00ea37f3a102576775aebcbe
Reviewed-Content-Hash: design/gdd/player-controller.md cdc13a843d0267048ac1fa555c6dbea6ff34799b
Reviewed-Content-Hash: design/gdd/save-and-load.md 3692fa336df5d234fba17d801f70aeaceb2d4827
Reviewed-Content-Hash: design/gdd/pack.md 17efe87b9d5bf2e236506c4e61a72b36cf6c49d5
Reviewed-Content-Hash: design/gdd/systems-index.md 10a8b83382109f3200507fae031b908bb21500ae
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

### Revision 3 — 2026-11-28 (not a review)
Every blocking and recommended item applied in the same session, at the designer's standing approval: D1, D2 and R3 on int64 scaled integers, with decimals counted from the authored text, a 2^53 magnitude bound and integer nearest-index; field-limits records `limits.<kind>` plus a shared `limits.holdable` (Ore & Item Economy), with `limits` added as a kind; check 9 split into 9a (well formed) and 9b (holds, including in-definition constraints); R5 gains `deg`, `deg_per_s`, `deg_per_px` and `m_per_s2` in place of the radian units; budgets and cross-set rules are owner CI tests outside the catalog; `live_tuning_enabled` and `catalog_load_budget_s` leave the catalog; bootstrap scene loaded by a `BeforeSceneLoad` hook; R12 batches checked against accepted-so-far, `next_run` re-check, held changes discarded on join, reset follows apply; downstream table and Player Fantasy fixed; an "Open conflicts flagged to owners" list (Player Controller, Home Valley, Save & Load, Input). Acceptance criteria 56 to 60 added (63 in all). The CD rulings are decisions 28 to 38. Status In Review; a fresh-session `/design-review` decides Approved. Note: the hashes above stamp the document as reviewed (before this revision).

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 17 | Recommended: 22
Summary: Fourth review (revision 3). The design holds (scaled-integer grid, fail-hard validation, per-system sets, fingerprinted joins), but five problems remain, none needing new architecture. D1's overflow guard ran too late (at the rescale and while parsing). The BeforeSceneLoad additive bootstrap arrives after the first scene's Awake and is unloaded by the next Single-mode load. The editor save check and AC32 only fit ScriptableObjects. The catalog's boundary with written siblings broke twice: id kinds R2 forbids, and a layout record five GDDs depend on that this doc said does not exist. And there are AC gaps. Rulings: G1 (live-tunable numeric definition fields) and G3 (a fingerprinted `layout` record class) are designer decisions, recommended yes, reported not applied; `boss` gets its own kind because Save & Load v3 already stores `boss.titan`, guards become `creature.guard.*`, seeds/crops/meals `item.*`; "run with errors" stays deferred (decision 12); slimming into ADR-0004 waits for the ADR.
Prior verdict resolved: Partly (revision 3's integer arithmetic, limits records, checks 9a/9b, units, budgets out of the catalog, bootstrap intent and batch checks resolved; overflow, bootstrap timing and sibling drift not)
Findings:
- [BLOCKING] Formulas D1/D2: rescaling Lo/Hi to d_v overflows int64 after the 2^53 check passed at d; D2 positions at d' can exceed 2^53
- [BLOCKING] Formulas D1: scaled integers built from text overflow before the magnitude check (`1e20`, 1.7e308); needs checked arithmetic and one check-8 record
- [BLOCKING] Core Rules R12 step 4: two `next_run` keys joined by a constraint cannot move together
- [BLOCKING] Core Rules R8/R11/States: the additive bootstrap load from BeforeSceneLoad is queued; scene objects run before Ready and read tuning
- [BLOCKING] Core Rules R11: a later Single-mode scene load unloads the additive bootstrap (catalog owner, error screen); no double-load guard
- [BLOCKING] Core Rules R8: "checked when saved" fits ScriptableObjects only; text assets are checked on import, late or never
- [BLOCKING] Acceptance Criteria 32: tests nothing for a TextAsset; split by format
- [BLOCKING] Core Rules R2: the closed kind list rejects `good`, `boss`, `dest`, `upgrade`, `guard`, `seed`, `crop`, `meal` used by written GDDs; `seed.*` with `kind: item` breaks the first-segment rule
- [BLOCKING] Core Rules R2 / Dependencies: five GDDs depend on a layout record loaded with the catalog that this doc called scene content (designer decision, Open Question 10)
- [BLOCKING] Acceptance Criteria 21: last clause reads committed data, so it is not Logic
- [BLOCKING] Traceability: R1 budgets traced to 21, 33, 42, which do not test it
- [BLOCKING] Acceptance Criteria 2: `limits.*` ids uncovered
- [BLOCKING] Core Rules R12: "limits records never change live" has no criterion
- [BLOCKING] Acceptance Criteria 52/59: contradict R12 step 7 unless the keys are `live`
- [BLOCKING] Acceptance Criteria 47: "same frame as Pack" is not in R10
- [BLOCKING] Acceptance Criteria: provisional marks missing (24 on ADR-0004; 26, 26b, 34, 36, 39, 53 on Session & Authority; 47 on Player Controller; 44/45 now on Storms approval)
- [BLOCKING] Acceptance Criteria 44 / D1: 44 cannot detect D3 rounding (Storms rounds to whole ms); `decimals(value) ≤ 11` uncovered
- [RECOMMENDED] Core Rules R1/R12 (game-designer G1): numeric definition fields outside live tuning, about 25 of 75 prototype values (designer decision, Open Question 9)
- [RECOMMENDED] Core Rules R12 step 7: a reset can break a constraint for a moment
- [RECOMMENDED] Core Rules R12 step 1 / D1: a stepped panel value has no text token; "keep" text undefined
- [RECOMMENDED] Formulas D1: 100,000 cap off by one (steps vs positions); default step up to 11 decimals; int tokens with trailing zeros; step missing from the 32-bit clause; R5 checks against min and max
- [RECOMMENDED] Formulas D4: set constraints not covered; type carried only by tags; sort on raw name bytes
- [RECOMMENDED] Formulas D2: AwayFromZero equals "up" only for non-negative quantities
- [RECOMMENDED] Core Rules R12 step 6: "keep" should run full R9 and re-import text
- [RECOMMENDED] Core Rules R3: `restart` will spread; require a reason and report the count
- [RECOMMENDED] Player Fantasy: "felt on the next tick" overpromises for next_run, restart, limits and definitions
- [RECOMMENDED] Core Rules R11: no gated type serialized in a scene; bootstrap scene in every build profile; SubsystemRegistration reset for bootstrap statics
- [RECOMMENDED] Dependencies: managed SHA-256 under IL2CPP; asmdef Define Constraints for the panel; BuildFailedException and an RC define in the release profile
- [RECOMMENDED] Acceptance Criteria 42: compile release player scripts and inspect metadata; "assembly absent"; toggle-off case split out
- [RECOMMENDED] Acceptance Criteria 50: an implicit dependency is duplication; content-update builds carry no data asset
- [RECOMMENDED] Acceptance Criteria 33: time from the BeforeSceneLoad hook; define cold start; fail when exceeded
- [RECOMMENDED] Acceptance Criteria 48: assert the error screen's model/GameObject, not "shown"; scene objects wait for Ready
- [RECOMMENDED] Acceptance Criteria: R8 editor check, R10 one process, R11 remote content and R12 refused-request logging uncovered
- [RECOMMENDED] Acceptance Criteria 25, 35, 37, 40, 46, 28: vague wording; 12, 13, 19, 23, 36, 37, 39, 56 bundle cases; AC23's live-switch case inexpressible
- [RECOMMENDED] Acceptance Criteria 56, 57, 37, 60, 58, 53: missing cases inside the criteria
- [RECOMMENDED] Dependencies: downstream table, bidirectional check and Cross-References stale; Mining, Stash, Market & Trading, Melee Combat & Bosses do not name this system
- [RECOMMENDED] Dependencies: doc size (130 KB) slows reviews; move implementation detail to ADR-0004 once it exists
- [RECOMMENDED] Open Questions: development-only "run with errors" stays deferred (decision 12)
- [RECOMMENDED] Tuning Knobs: `mine_range` is `mine_range_m` in the registry
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md c87d8953fb9f88dfd04b36cbf0a617daf35cf3f4
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/systems-index.md 13fb02c957001c954f3e85ba963d1a9bddac896a
Reviewed-Content-Hash: design/gdd/session-and-authority.md 6b7f10ffd5912d67e864adf5052f950f27261136
Reviewed-Content-Hash: design/gdd/input.md c248bb4725be3ec34eda9bfa11cfa1cebe99b495
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 1277b36767d9520f5a46ad44c128c044f4abf899
Reviewed-Content-Hash: design/gdd/home-valley.md e4caf9234689b89d5fa10a44b92a586b5962294f
Reviewed-Content-Hash: design/gdd/player-controller.md f0389aa6d0cff3f9c2e41f9125e9e074afd49dd0
Reviewed-Content-Hash: design/gdd/save-and-load.md e08fe079a909e59b75cf1a7a9777674df6823b16
Reviewed-Content-Hash: design/gdd/pack.md 8ee2e24194f02e0bff80ff7dcf83fb9c2bd8020a
Reviewed-Content-Hash: design/gdd/storms.md cd6a047cefb4a3b73048012a4eaabc654f21afe5
Reviewed-Content-Hash: design/gdd/farming.md e0f6d8ec03567ac75bbae4a8d0b1582e5c1d8846
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 41916bd4f9b7670e837723c2e2182239544d9db6
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 781dc09378dd6119b44fcd3aff14ce7ed9ce3338
Reviewed-Content-Hash: design/gdd/ship-and-destination-map.md 7ad696a4a6840fd007074ccb02eb43737d3892e6
Reviewed-Content-Hash: design/gdd/asteroid-world.md 6cc2c86269342fa637b64add2b07b8ab19642174
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

### Revision 4 — 2026-11-29 (not a review)
Every blocking item and most recommended items were applied in the same session, under the designer's standing approval; the creative-director's rulings are decisions 39 to 46 in the GDD. D1 uses checked arithmetic, with the magnitude bound applied at the value's own scale (chosen over the suggested d + 2 decimal cap, to keep the 11-decimal rule), and D2's grid stays at the range's scale. Scene objects read no tuning before Ready and register for their values; bootstrap roots go in DontDestroyOnLoad with a double-load guard and a SubsystemRegistration reset. The editor check runs per format and "keep" runs the full R9. R2 gains `good`, `boss`, `dest` and `upgrade` (guards are `creature.guard.*`, seeds/crops/meals `item.*`). Held `next_run` changes are checked together, a reset is never refused, stepped values carry scaled integers, and set constraints are fingerprinted. The downstream table, Cross-References and open conflicts were refreshed. Acceptance criteria 21b, 42b and 61 to 66 were added; 2, 11, 12, 23, 24, 25, 32, 33, 36, 42, 44, 45, 47, 48, 50, 52, 54 and 59 were rewritten, and the traceability table was updated. Not applied, reported to the designer: live-tunable numeric definition fields (Open Question 9) and a layout record class (Open Question 10). Deferred: "run with errors" (Open Question 11) and slimming into ADR-0004. Not done: splitting the bundled criteria (12, 13, 19, 23, 36, 37, 39, 56), the remaining vague-wording rewrites (35, 37, 40, 46, 28), and the small missing cases inside 37, 53, 56, 57, 58 and 60. The target hash above stamps revision 3 as reviewed, so the next review sees the document as CHANGED.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, qa-lead, unity-specialist, creative-director (senior)
Blocking items: 16 | Recommended: 24
Summary: Fifth review (revision 4 plus designer decisions 47 and 48). The data model and formulas hold: the systems-designer's boundary sweep of D1 to D4 found no overflow, wrap or division by zero. Every blocking item comes from decisions 47 (live definition fields) and 48 (layout records) being written into one paragraph and not carried through the rest of the document: limits fields had no `apply`, live changes had no rule for actions under way or the forecast storm, layout numbers were never checked, a false "never strands it" claim, AC38 contradicting R12, and no reset for definitions. Plus three Unity feasibility gaps (gated assembly direction, panel prefab route, registration hub). Not MAJOR: no new architecture is needed.
Prior verdict resolved: Yes for revision 4's items (checked arithmetic, bootstrap timing and DontDestroyOnLoad, per-format editor check, R2 kinds, held next_run checks, provisional marks); the new blockers come from decisions 47 and 48
Findings:
- [BLOCKING] Acceptance Criteria 38: refuses definition changes, contradicting R12 "What can change live"; no criterion for a live definition-field change
- [BLOCKING] Core Rules R12: "a recipe's counts" live vs "lists and records frozen"; no limits addressing for numbers inside list items
- [BLOCKING] Core Rules R1/R9/D4: R12 reads a definition field's `apply` from its limits record, which holds no `apply` (unchecked, unfingerprinted, rejected by check 4)
- [BLOCKING] Core Rules R1 (game-designer): `apply` defaulting to `live` lets a field go live unchosen; make it required
- [BLOCKING] Edge Cases (game-designer): no rule for actions already under way when a definition changes live; `storm` fields changed live falsify the forecast
- [BLOCKING] Core Rules R12 "never strands it" (game-designer): false for a lowered `stack_max` with a saved stack
- [BLOCKING] Core Rules R12 step 7 (systems-designer): no reset for definitions, so one creature tweak locks co-op joins until restart
- [BLOCKING] Core Rules R12 steps 2-3 (systems-designer): constraint scope written only for sets
- [BLOCKING] Core Rules R1/R9/D4 (systems-designer): layout numbers never pass D1; NaN can reach Ready; D4's "NaN cannot occur" false for layouts
- [BLOCKING] Core Rules R12 step 1 / UI Requirements 2 / Interactions: request and panel cover tuning keys only
- [BLOCKING] Acceptance Criteria: no criteria for limits `apply`, definition reset, layout ids, layout refusal, layout numbers; AC23 does not cover definition fields or layouts and read as a file-reading Logic test
- [BLOCKING] Acceptance Criteria traceability: R12 row cited AC38; R1/R2/D4 omit layouts; AC37 and AC61 refusals assert no log event
- [BLOCKING] Dependencies (main review): Pack's cross-set checks described as runtime warnings at catalog load, against R3
- [BLOCKING] Core Rules R11 / Dependencies (unity-specialist): change queue placed in the gated assembly while Authority ships; a release assembly cannot reference it
- [BLOCKING] Core Rules R11 (unity-specialist): the panel "from a prefab" has no legal route into a development build
- [BLOCKING] Core Rules R8 (unity-specialist): registration hub unspecified (static, late registrants, unregister, Failed)
- [RECOMMENDED] Header and Open conflicts: stale status line, Player Controller row self-contradictory, Home Valley row stale (`rebuild_margin_pct` unit `percent`, `valley.spot.*`)
- [RECOMMENDED] Player Fantasy (game-designer): name the restart-only trade-off for layouts
- [RECOMMENDED] R14 (game-designer, systems-designer): spot ids a save holds need retirement; spot ids use up R2's six segments
- [RECOMMENDED] Formulas D1 (systems-designer): 100,000-step cap fails start-up for a panel concern; coarsen the panel grid
- [RECOMMENDED] Formulas D1: pinned float min = max fails "range too narrow"
- [RECOMMENDED] Formulas D1: too-many-decimals value reported as "magnitude too large"
- [RECOMMENDED] Formulas D1: text-token grammar undefined
- [RECOMMENDED] Formulas D1: a ScriptableObject double loses the token D1 counts
- [RECOMMENDED] Formulas D4: absent optional definition field encoding unstated
- [RECOMMENDED] Core Rules (systems-designer): `stack_max` should be `restart`; check-8 records need a list index
- [RECOMMENDED] Core Rules R11 (unity-specialist): double-load guard must scan all loaded scenes; unload the emptied bootstrap scene; no scene loads before Ready
- [RECOMMENDED] Core Rules R8 (unity-specialist): ScriptableObject inspector edits checked in `OnValidate`
- [RECOMMENDED] Core Rules R1 (unity-specialist): layout bake staleness CI check; layout scenes out of content updates
- [RECOMMENDED] Acceptance Criteria 50 (unity-specialist): per-profile scene list API unverified on 6.3
- [RECOMMENDED] Acceptance Criteria 48: multi-scene start, Enter Play Mode Options restored in TearDown
- [RECOMMENDED] Acceptance Criteria 42: assert the release compile succeeds
- [RECOMMENDED] Acceptance Criteria 35, 40: vague wording
- [RECOMMENDED] Acceptance Criteria (qa-lead): split 37 into four, 39 into three, 36's logging into 36b, 13's read-only case out
- [RECOMMENDED] Acceptance Criteria 46, 28: one test type, full-R9 keep case; name the Addressables stub
- [RECOMMENDED] Acceptance Criteria 53, 56, 57, 58, 60, 41: small missing cases
- [RECOMMENDED] Edge Cases (game-designer): Building and Crafting refunds after a live cost change (owner item)
- [RECOMMENDED] Acceptance Criteria (game-designer): experiential check that the forecast storm arrives as forecast
- [RECOMMENDED] Dependencies (creative-director): split live tuning into its own development-tools design doc after approval (scope change, reported)
- [RECOMMENDED] Dependencies: the 158 KB size is not blocking; its problems were unfinished changes
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 920bc8f0f6c165eeaf691f8ae47196a0828ba2e9
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/systems-index.md 86121883ae03e483277576a6e736adf874a14832
Reviewed-Content-Hash: design/gdd/session-and-authority.md bbada129d122c4c6b118afba79b2dd75655b4a0d
Reviewed-Content-Hash: design/gdd/input.md 82f87971d6c90c60a050e5f510633edd1019c4c3
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 8e18bba70f6f741a393c61f0cc3d1de18cfa6535
Reviewed-Content-Hash: design/gdd/home-valley.md a74bada785b566666db6657e6b7441930a63b4b5
Reviewed-Content-Hash: design/gdd/player-controller.md db71f3e14c1d61c3ec963b9336bdc1ea7ceebab6
Reviewed-Content-Hash: design/gdd/save-and-load.md fa35404162336568123f4dc346ff9332a5914a26
Reviewed-Content-Hash: design/gdd/pack.md b2d0692a98f99783b9208599af1b32268cc87214
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/farming.md f5e36fb976c39bd72619b4e91ad6cad5196c91ab
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 784b3164c58653dabeb4d0fbdb2b2398afa5cb5c
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md f3eefd23d4b107088351bb28a2fea8252f3437fe
Reviewed-Content-Hash: design/gdd/ship-and-destination-map.md 89a0270dc675ff534caacbf76383a551f3ab227b
Reviewed-Content-Hash: design/gdd/asteroid-world.md 34be58e2d0c0b75c058d3c7c308fb2d853df054d
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0

### Revision 5 — 2026-11-29 (not a review)
Every blocking item was applied in the same session, under the designer's standing approval; the creative-director's rulings are decisions 49 to 57 in the GDD. Limits fields carry a required `apply` (no default; `storm` fields never `live`), checked by check 4 and fingerprinted. A list's shape is frozen and the numbers in its items are live, limited per kind, field and part (`inputs[].count`) and addressed by index. An action already started keeps its start values unless the owner says otherwise. Definitions reset per definition and per kind. Layout numbers are `m`/`deg`, at most 3 decimals, checked by D1 against `limits.layout`, and encoded by D4's rules (field list ADR-0004's). The false "never strands it" sentence is gone; R14 requires an owner overflow rule, never a silent clamp, for lowered count limits. The gated assembly references the core only, the panel is built in code, and the registration hub is a static registry. Pack's cross-set checks are CI tests. Also applied: the D1 cap moved to D2 panel coarsening, the pinned-value and too-many-decimals fixes, the token grammar, tokens stored as text, absent optional fields omitted in D4, layout ADR-0004 items, the bootstrap scene unload and multi-scene guard, OnValidate, and the stale header and conflict rows. Criteria: AC38 replaced by 38 to 38d; AC23 split into 23, 23b and 23c; 67 to 74 added; 2, 35, 37, 40, 42, 48, 59 and 61 amended; traceability updated. Reported, not applied: the Save & Load overflow rule (save format, Open Question 12) and splitting live tuning into its own doc (scope, Open Question 13). Not done (recommended): splitting 37, 39, 36 and 13, the AC46/AC28 rewrites, the small missing cases in 41, 53, 56, 57, 58 and 60, and `stack_max` `restart` (Ore & Item Economy's limits record). The target hash above stamps revision 4 as reviewed, so the next review sees the document as CHANGED. The creative-director suggested the sixth review check only the changes; the skill requires a full re-review of a changed document, so it does not adopt that.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean narrow re-review, scope set by the designer)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review of revision 5, chosen by the designer to end the loop of full reviews. Scope was two questions only: are the fifth review's 16 blocking items resolved, and does any MVP rule contradict another design doc or make the system unbuildable. All 16 are resolved in the doc (required limits `apply` with no default and no `live` storm field; list shape frozen with `inputs[].count` parts; started actions keep start values and the forecast storm holds; R14 overflow rule replacing "never strands it"; per-definition and per-kind reset; constraint scope for definitions; layout numbers through D1 against `limits.layout`; definition fields and list indexes in the request and panel; AC38 to 38d, 23 to 23c, 67 to 74 and traceability; Pack checks as CI tests; gated assembly references core only; panel built in code; static registration hub). Cross-checked against Save & Load (salvage split matches), Pack, Home Valley, Storms, Session & Authority and Ore & Item Economy: no MVP contradiction. The skill's freshness check reported the doc CHANGED, which would call for a full review; the designer's narrow scope was applied instead.
Prior verdict resolved: Yes
Findings:
- [RECOMMENDED] Acceptance Criteria: the not-done items from revision 5 (split 37, 39, 36 and 13; AC46/AC28 rewrites; small cases in 41, 53, 56, 57, 58, 60)
- [RECOMMENDED] Dependencies: split live tuning into its own development-tools doc (Open Question 13, scope change, designer's call)
- [RECOMMENDED] Core Rules R3: tuning keys still default `apply` to `live` while limits fields require it; consider the same rule for tuning keys
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 4583c9b9302e41befe16c48443e478c2d086b240
Reviewed-Content-Hash: design/registry/entities.yaml e0ed692eb007a389cd8f554858f5cfcb4f682c46
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/save-and-load.md 540a9959201c6b877591c8ae32cdc49c7ab02baa
Reviewed-Content-Hash: design/gdd/pack.md 6020e0d6373f3bf184d6ca2976823c65792a8014
Reviewed-Content-Hash: design/gdd/home-valley.md 1aff469a506a258df3fcdd6a80629965c1fb952f
Reviewed-Content-Hash: design/gdd/storms.md 54999503845c19f519eafc64968b9ac7c68316f7
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md ec52aa7881136f09317533b5b809a4c6e2f2cd95
