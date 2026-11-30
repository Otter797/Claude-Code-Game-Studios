# Review Log: Session & Authority

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: network-programmer, systems-designer, qa-lead, unity-specialist, game-designer, creative-director (senior)
Blocking items: 11 | Recommended: 14
Summary: The authority model and the save-honesty stance are right, but the state machine and the request-processing model were incomplete: requests were only handled inside ticks, so refusals could never be sent while paused or saving, and several exits (quit during waits, quit to desktop, scene loading) had no transition. Rulings: drain requests every frame; one queue for gameplay, live tuning and joins; Launching and Ending Run hold until the scene load completes; pause stops everything rules read (Presentation may use time scale 0); a persistent "Unsaved changes" mark; the failed run-end Quit is labelled "Quitting now loses this haul" with no ADR-0003 amendment now; crash = death stays, worded "an unfinished run is an unbanked run".
Prior verdict resolved: First review
Findings:
- [BLOCKING] States and Transitions: not closed (Launching/Ending Run to Stopping, Launching Run retry, quit in Starting/Loading/Resolving, quit to desktop)
- [BLOCKING] States and Transitions / R12: async scene load has no state and no failure rule
- [BLOCKING] Core Rules R4 / R6: requests handled only at tick start, so Paused/Saving/Not now refusals never go out
- [BLOCKING] Core Rules R3 / R5: Game Data & Tuning's change queue for live tuning and joins is missing
- [BLOCKING] Core Rules R3 / R4 / R8: sequence numbers undefined; "revision" collides with the catalog revision
- [BLOCKING] Core Rules R9 / Edge Cases: paused flag limited to At Home and In Run contradicts pause during a waited write; Saving vs Paused precedence
- [BLOCKING] Core Rules R9: pause does not stop engine-driven motion (navigation, physics, animation)
- [BLOCKING] Tuning Knobs: no `apply` column; ranges break F1's promise and allow retry_cap < retry_base; `tick_rate_hz` unit; stale "5 × 1/30" sentence
- [BLOCKING] Core Rules R10 / UI Requirements: a repeatedly failing home save is reported once
- [BLOCKING] Edge Cases / Player Fantasy: Quit during run-end retries loses a finished extraction without saying so
- [BLOCKING] Acceptance Criteria: R14 uncovered, R5 table cells without answers, "generic reason" not in the closed list, AC1 unmeasurable, undesigned dependencies not provisional, AC14 wall-clock, AC26 needs a join R1 rules out
- [RECOMMENDED] Formulas F1: frame time must be unscaled; clamp acc to [0, tick_dt)
- [RECOMMENDED] Formulas F2: exact only per hour of ticks; double precision
- [RECOMMENDED] Formulas F3: real time base; stop doubling at the cap; k resets per waited write
- [RECOMMENDED] Formulas F5: pending across the whole retry sequence; Saving refusal before the indicator
- [RECOMMENDED] Core Rules R7: `AdvanceTo` once on entering At Home (first-tick launch ahead of an overdue storm)
- [RECOMMENDED] Core Rules R10: coalesce snapshots per frame; exclude the load from retry rules
- [RECOMMENDED] Formulas F4: minimum note interval
- [RECOMMENDED] UI Requirements: show only reasons the player can act on
- [RECOMMENDED] Core Rules R3: reword "every state change is a request"; frozen flag clients obey
- [RECOMMENDED] Core Rules R1: single-player transport claim belongs to ADR-0001 Verification 1
- [RECOMMENDED] Core Rules R9: focus detection per platform, editor case
- [RECOMMENDED] Open Questions: begin/end intents and per-player request caps before co-op; range-check tolerance
- [RECOMMENDED] Edge Cases: pause buffering as an accepted accessibility trade-off; auto-unpause option deferred
- [RECOMMENDED] Acceptance Criteria: tag milestones; injected clocks; split mixed types; cover R3, R4.6, R9 multi-player, R11, R12 death, R13 drain timeout, every transition
Reviewed-Content-Hash: design/gdd/session-and-authority.md 56052cdb82245100a8deb59e2984580acc240911
Reviewed-Content-Hash: design/registry/entities.yaml b5a525057786c8368c6935448e7676191646fde3
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 22b2414d61b302121046b75b87f54d25e342a7ba
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Note: the target's hash stamps the document as reviewed (before revision 1). Game Data & Tuning is stamped at its revision 2.

### Revision 1 — 2026-11-28 (not a review)
Every blocking item revised in the same side session, at the designer's standing approval: per-frame request drain with network handlers that only enqueue; live tuning and joins in the one queue with R5 rows; per-player sequence numbers and a Duplicate reason; Internal error; model and catalog revision streams named; closed transition table (quit from every state with a session, quit to desktop, scene-load hold, failed loads); paused flag in waiting states and Saving before Paused; pause stops rule-relevant motion; derived tick cap, `apply` column, unit `hz`, `retry_base_s ≤ retry_cap_s`, new knob `home_save_fail_block_count`; "Unsaved changes" and the blocking notice; the Quit label; `AdvanceTo` on entering At Home; acceptance criteria rewritten (39, milestone-tagged, with a traceability table). The CD rulings are decisions 8 to 16. Status In Review; a fresh-session `/design-review` decides Approved.

## Review — 2026-11-28 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: M
Specialists: network-programmer, systems-designer, qa-lead, unity-specialist, game-designer, creative-director (senior)
Blocking items: 10 | Recommended: 10
Summary: Re-review of revision 1. The authority model, the request queue, the F1 to F5 math (AC17, AC18, AC27 and AC28 recomputed) and the state model are sound, and most first-review blockers are resolved. What remains is edge-path contracts and drift against the sibling GDDs written since: several quit paths can lose packed items without a word, Player Controller derives freezing from a different source, the request check order is incomplete, and the physics and tick-source constraints that F1 depends on are not stated. Rulings: Stopping drains whatever can still decide the next start and confirms only when the outcome is unconfirmed; one published frozen flag; tick batching for live tuning stays and R3 is reworded; auto-pause on in release, off in editor and development builds; a refusal during a waited write shows "Saving…" at once; physics rules go in now; Save & Load owns the abandoned-run notice text.
Prior verdict resolved: Partly (10 of 11; the closed transition table is still open on quit paths)
Findings:
- [BLOCKING] Core Rules R13 / States and Transitions: quitting At Home with a waited write pending, in Launching Run, during a first run-end write, or in Resolving can lose packed items silently or never complete
- [BLOCKING] Core Rules R3 / R5: two sources of truth for freezing (Player Controller reads session state); "Ignored" cells do not exist
- [BLOCKING] Core Rules R5: check order omits Unknown player, Duplicate, Malformed; whether refusals advance the sequence number; Malformed undefined for absent intents
- [BLOCKING] Core Rules R3: "everything handled in one order" contradicts live tuning batched at the tick
- [BLOCKING] UI Requirements 1 / Formulas F5: refusals in the first 0.3 s of a waited write are silent
- [BLOCKING] Core Rules R9 / Open Questions 1: global scripted physics, stale colliders and NavMeshAgent; two of the three tick sources OQ1 lists cannot follow F1
- [BLOCKING] Core Rules R9: auto-pause default conflicts with player-controller.md; the editor-window focus clause is not implementable reliably
- [BLOCKING] Tuning Knobs: Save & Load's cross-set constraint is broken by legal values; `waited_write_timeout_s` minimum
- [BLOCKING] Dependencies: downstream table stale (Player Controller, Save & Load, Pack, Home Valley exist)
- [BLOCKING] Acceptance Criteria: AC10 cells without answers, AC39 tag, AC25 and AC33 wall-clock, AC15 "both ways", mixed types, AC7 type, AC17 start value, AC34 per-row transitions, stale and missing provisional markers, traceability overclaims
- [RECOMMENDED] Formulas F1: ε as the next double below tick_dt
- [RECOMMENDED] Core Rules R10: no new retry until the previous attempt returns; drop held home save points a waited write covers
- [RECOMMENDED] Core Rules R4 / R8: full-state resync stamped with its revision; revision on each result; payload chunking for the ADR-0001 amendment
- [RECOMMENDED] Core Rules R3: sequence numbers keyed per connection and reset on join; no second result for a resend
- [RECOMMENDED] Core Rules R13: wantsToQuit re-entry guard; NetworkManager.Shutdown before Quit
- [RECOMMENDED] UI Requirements 3: blocking-notice Quit discloses what is lost; run-end Quit label on a death
- [RECOMMENDED] UI Requirements 4: abandoned-run notice owned by Save & Load
- [RECOMMENDED] Formulas F4 / F3: "150 ticks" as a function of tick rate; F3 example with time-outs
- [RECOMMENDED] Core Rules R9: latch focus-loss pause before At Home
- [RECOMMENDED] Edge Cases: pause buffering revisited if a competitive mode arrives
Reviewed-Content-Hash: design/gdd/session-and-authority.md f37a68281a0fd4afd3cb7fba25e689512daff35a
Reviewed-Content-Hash: design/registry/entities.yaml 12cd532b71fc5f95129037b1aa91896d5a34164a
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 22b2414d61b302121046b75b87f54d25e342a7ba
Reviewed-Content-Hash: design/gdd/save-and-load.md 3692fa336df5d234fba17d801f70aeaceb2d4827
Reviewed-Content-Hash: design/gdd/player-controller.md fad56f30e791f7248414a6a5a158c30999392047
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: docs/engine-reference/unity/modules/networking.md ab0ada43362406731784044326eed68fd25aa3b1

### Revision 2 — 2026-11-28 (not a review)
Every blocking item and every recommended item applied in the same session, at the designer's standing approval: the quit rule (Stopping drains whatever can still decide the next start, confirmation only when a waited write is unconfirmed, one row per state, Resolving capped, Loading at once); one published frozen flag; the full check order with per-connection sequence numbers; live tuning batched at the tick with R3 reworded; auto-pause on in release and off in editor and development builds; "Saving…" at once on a refusal; physics and tick-source rules with OQ1 narrowed; `waited_write_timeout_s` minimum 5; Save & Load owns the abandoned-run notice; downstream table updated; an "Open conflicts flagged to owners" list (Player Controller frozen flag and focus loss, Save & Load retry ranges and notice owner, Game Data & Tuning batching wording). Acceptance criteria rewritten (61, renumbered, one per quit path and per transition row). The CD rulings are decisions 17 to 25. Status In Review; a fresh-session `/design-review` decides Approved. Note: the hashes above stamp the document as reviewed (before this revision).

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: network-programmer, systems-designer, qa-lead, unity-specialist, game-designer, creative-director (senior)
Blocking items: 21 | Recommended: 29
Summary: Third review (revision 2 plus the 2026-11-29 later-tier additions). The formulas (F1 to F5 recomputed at the knob extremes) and the request model hold, but cross-document drift came back: the Refused screens no longer matched Save & Load R4, the downstream table called 15 existing docs "Not written", Player Controller reads a frozen-flag reason this doc did not publish, and Run Flow's same-tick rule was contradicted. Engine checks found that NGO shutdown is deferred, players move per frame (not in the tick), and Run In Background was missing. Network checks found that the resync ask had no place in R5, that the model revision was mixed with continuous values, and that a same-drain launch could leak the marker in a non-waited snapshot. The quit and modal paths showed two conflicting prompts, left the tick running behind dialogs, and had no way out of the blocking notice. CD rulings: movement is allowed at home during a waited-write retry (amends decision 18); no time scale for pause, even for Presentation; Start a new game goes to Loading; this doc owns the unbanked-run disclosure. A fresh-session re-review decides Approved, scoped to the changed rules, the Refused, quit and modal paths, the downstream table and the AC milestone tags.
Prior verdict resolved: Yes for revision 2's ten blockers. New blockers come from drift and from engine and network contracts not examined before.
Findings:
- [BLOCKING] Later-tier additions / States / UI Requirements 6 / AC6, AC7: Refused screens out of step with save-and-load.md R4 (newer version also has Open save folder; Start a new game goes to Loading; Open save folder stays in Refused)
- [BLOCKING] States: Starting → Refused (host could not start) has no screen
- [BLOCKING] Dependencies: downstream table lists ~15 written docs as "Not written"; bidirectional check stale
- [BLOCKING] Core Rules R3: frozen flag has no reason, but player-controller.md R10 reads one
- [BLOCKING] Edge Cases: same-tick death and extraction contradicts run-flow.md ("the one Session & Authority processed first wins")
- [BLOCKING] Core Rules R13: NetworkManager.Shutdown is deferred, so Application.Quit in the same frame skips it; Quit is a no-op in the editor
- [BLOCKING] Core Rules R9: "everything that moves is driven by the tick" contradicts Player Controller's per-frame CharacterController; no SyncTransforms order
- [BLOCKING] Core Rules R9: Run In Background not required; auto-pause source not named
- [BLOCKING] Core Rules R4 / R5: full-state resync ask is refused as Saving during the scene load
- [BLOCKING] Core Rules R4 / R8: model revision raised by continuous replicated values, so resyncs never stop
- [BLOCKING] Core Rules R4 / R10 / R12: home action and launch in one drain leave a non-waited snapshot holding the marker
- [BLOCKING] Core Rules R13 / UI Requirements 5: two conflicting prompts on an Ending Run quit; a confirmation after a death
- [BLOCKING] Core Rules R9 / R10: system modals leave the tick running behind them
- [BLOCKING] Core Rules R10 / UI Requirements 3: blocking failed-save notice can be "dismissed" but has no dismiss action
- [BLOCKING] Player Fantasy / Later-tier additions: MVP crash disclosure ownership circular with first-run-guidance.md OQ5
- [BLOCKING] Formulas F5: refusals during the scene-load phase are silent (waited_write_pending false)
- [BLOCKING] Core Rules R13: quit wait limits inconsistent (At Home pending capped at quit_drain_timeout_s, Launching Run unbounded)
- [BLOCKING] Dependencies: game-data-and-tuning.md queues live tuning "during a loading state" against R5's Not now (flagged to its owner)
- [BLOCKING] Acceptance Criteria: milestone tags wrong (waited writes and Resolving cannot occur in Milestone A)
- [BLOCKING] Acceptance Criteria: UI Requirements 1 has no UI criterion
- [BLOCKING] Acceptance Criteria: AC54 row count changes with the Refused rows
- [RECOMMENDED] Core Rules R3: host binds playerId to the connection; requests reliable and ordered, clients never resend
- [RECOMMENDED] Core Rules R13: quit to the main menu must also shut the network down before Play is offered
- [RECOMMENDED] Core Rules R3: host reads latest received position; frozen flag advisory for remote clients
- [RECOMMENDED] Core Rules R9: time scale 0 is global (dropped; decision 27)
- [RECOMMENDED] Formulas F1: frame time from realtimeSinceStartupAsDouble; portable below(x)
- [RECOMMENDED] Core Rules R9: simulationMode Script, PhysicsScene.Simulate, no Presentation Rigidbodies, NavMeshAgent as path helper only
- [RECOMMENDED] Core Rules R12: scene loads through NetworkSceneManager / OnLoadEventCompleted (left to the ADR-0001 amendment; not applied)
- [RECOMMENDED] Core Rules R6: NGO receives in EarlyUpdate, so Update may qualify (to verify)
- [RECOMMENDED] Core Rules R13: closes that never reach wantsToQuit count as a kill
- [RECOMMENDED] Core Rules R5: shown-reasons list omitted Wrong place
- [RECOMMENDED] Dependencies: menus-and-settings.md quit rules conflict with R13 (flagged)
- [RECOMMENDED] Open Questions 3 and 5: answered by storms.md and run-flow.md
- [RECOMMENDED] Player Fantasy: crash just after extracting is a second loss case
- [RECOMMENDED] UI Requirements 1: cite Home HUD's repeat_merge_s
- [RECOMMENDED] Game Feel: "one tick plus a frame" stale against the per-frame drain
- [RECOMMENDED] Dependencies: open conflict 2 margin (delay cap 0.5 s), Save & Load's stale timeout range and AC23
- [RECOMMENDED] States: Launching Run self-loop for the marker-free write
- [RECOMMENDED] Core Rules R12: F3's k for scene-load retries
- [RECOMMENDED] Formulas F5: "Saving…" during the start-up load read
- [RECOMMENDED] Formulas F4: note slip wording (not applied)
- [RECOMMENDED] Tuning Knobs: max_frame_dt_s minimum 0.1
- [RECOMMENDED] Acceptance Criteria: AC38 exact 0.3 s with a stepped clock
- [RECOMMENDED] Acceptance Criteria: stale provisional markers (AC12, AC30, AC35); AC28 stays provisional on Creature AI
- [RECOMMENDED] Acceptance Criteria: AC47 setup; AC14 numbering; split AC15; AC36 scene-load hold; AC49 never-returns case
- [RECOMMENDED] Acceptance Criteria: uncovered rules (pause held after a waited write, focus latch in Starting, held-knob apply, Retry action)
- [RECOMMENDED] Acceptance Criteria: AC2 cannot prove absence with one screenshot
- [RECOMMENDED] Acceptance Criteria: traceability under-claims
- [RECOMMENDED] Acceptance Criteria: AC23 "release build" in EditMode (not applied)
- [RECOMMENDED] UI Requirements 3: waited-write failure notice outside run end has no screenshot criterion (not applied)
Reviewed-Content-Hash: design/gdd/session-and-authority.md 8ade5b936965b2986eae1ebe080a25be78b0c678
Reviewed-Content-Hash: design/registry/entities.yaml 78ce07e231c7e6536b4f1bd7ef35c8ccf71ffadd
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/save-and-load.md 4fe60a93103a074c388f338b6e9c438718e8c534
Reviewed-Content-Hash: design/gdd/player-controller.md 76dfa39e1b98f2a09e862a504c578f2dc5fc75b7
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 13d7bc0c2e95ec02e97cfff9475e1f0f0bd7940b
Reviewed-Content-Hash: design/gdd/run-flow.md 7844b6e031bd5275fc28d17434d83eee93f31e6b
Reviewed-Content-Hash: design/gdd/storms.md cd6a047cefb4a3b73048012a4eaabc654f21afe5
Reviewed-Content-Hash: design/gdd/stash.md 52c3ea4b6da5f0a3be82253312b5a40108e06db2
Reviewed-Content-Hash: design/gdd/menus-and-settings.md a4737320124ed50f1c1e86eaa4f27e5b79f15c49
Reviewed-Content-Hash: design/gdd/first-run-guidance.md b55b24445146559a9708db11c33951d442d4c138
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 08531e2c8175021401b5468060182876b1c39337
Reviewed-Content-Hash: design/gdd/creature-ai.md d4d36f1271cab701f2bd736de3c66dac0ca84240
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Note: the target's hash stamps the document as reviewed (commit bf63bd1, before revision 3).

### Revision 3 — 2026-11-29 (not a review)
Every blocking item applied in the same side session, at the designer's standing approval, plus most recommended items: the Refused screens follow Save & Load R4 (three Refused rows, a "could not start" screen); the downstream table and bidirectional check are rebuilt from the 22 written dependents; the frozen flag carries a reason, and At Home with a waited write pending no longer freezes the player (decision 26); the same-tick order matches Run Flow; R9 rewritten (players per frame, SyncTransforms order, simulationMode Script, Run In Background, focus callbacks, no time scale for pause, system modals pause); R13 has one wait rule, network shutdown with a wait on every path to Off, one prompt per state and none after a death; the R4 network contract (resync ask not an intent, discrete-only model revision, a same-drain launch drops the home save point, host-bound player id, reliable channel); F5 now covers the scene-load phase; the blocking notice gains Keep playing; this doc owns the unbanked-run disclosure; OQ3 and OQ5 closed; `max_frame_dt_s` minimum 0.1. Open conflicts 1 to 7 are flagged to other owners, not applied. Acceptance criteria: milestone tags corrected, AC15 split (15b, 15c), new AC62 to AC71; 73 in all. CD rulings are decisions 26 to 33 (not yet in production/session-logs/decision-log.md). Status In Review.

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: network-programmer, systems-designer, qa-lead, unity-specialist, game-designer, creative-director (senior)
Blocking items: 14 | Recommended: 24
Summary: Fourth review (revision 3 plus the Select row, end intents, owning-system reasons and integer F2 added afterwards). The architecture holds and every blocker is fixable in-doc; no scope or save-schema change. Three rules contradicted each other: decision 26's walking during a home waited write was unreachable because the failure notice paused with no dismiss, end intents had no place in R4's check order, and R5 said every owning-system reason is shown against gathering.md. The Ending Run confirmation stated a loss that usually does not happen, the disclosure missed the cancelled-launch case, held uses were not ended on state changes, frame order and per-peer physics sync were unstated, and F1/F4 ranges and types and several ACs had gone stale. CD rulings are decisions 34 to 40.
Prior verdict resolved: Yes for revision 3's 21 blockers. New blockers come from the post-revision additions (Select, end intents, owning reasons, integer clock) and from engine and network contracts examined more closely.
Findings:
- [BLOCKING] Core Rules R3 / R5 / R10: decision 26 unreachable (home waited-write notice pauses, no dismiss)
- [BLOCKING] Core Rules R4 / R5: end intents not in the check order; no table row; Unknown/Duplicate/Malformed and sequence undefined for them
- [BLOCKING] Core Rules R5: end intents could raise the revision and trigger a home save point
- [BLOCKING] Core Rules R5: held uses not ended on a session-state change, Stopping or disconnect
- [BLOCKING] Core Rules R5 / UI Requirements 1: "only the owning systems' reasons are shown" contradicts gathering.md (Busy, Malformed-for-a-spot hidden)
- [BLOCKING] Core Rules R13 / UI Requirements 5: Ending Run confirmation "Quitting now loses this haul" shown before any failure
- [BLOCKING] Player Fantasy / Later-tier additions / UI Requirements 8: cancelled-launch and Launching Run crash loss cases undisclosed
- [BLOCKING] Core Rules R9: frame order (receive, NetworkTransform apply, SyncTransforms, Move, tick) unstated
- [BLOCKING] Core Rules R9: per-frame SyncTransforms must run on every peer; clients get no trigger callbacks
- [BLOCKING] Formulas F1: `max_frame_dt_s` 0.05–1 vs knob 0.1–1; `max_ticks_per_frame` 1–60 should be 2–60
- [BLOCKING] Formulas F4: clocks typed double though F2 is 64-bit integer ms; note interval range not Save & Load's
- [BLOCKING] Dependencies / Open Questions 2: stale systems-index statements; open conflicts marked Closed but worded as still open
- [BLOCKING] Acceptance Criteria: AC13 56 → 70 cells; AC25 Math.BitDecrement; AC26 double precision; AC71 stale provisional; AC2 mixed evidence
- [BLOCKING] Acceptance Criteria: no criteria for end intents, owning-system reasons, held-use ending; traceability claimed UI 1 ← AC13
- [RECOMMENDED] Core Rules R4: refusal of a predicted intent reverts the client; Select is not a home action
- [RECOMMENDED] Core Rules R5: Select refused silently during a waited write
- [RECOMMENDED] Core Rules R4: resync asks need a bound player; one in flight per connection; continuous values latest-only
- [RECOMMENDED] Core Rules R3: sequence numbers for player intents only
- [RECOMMENDED] Core Rules R4: launch paragraph "remaining ticks / then ticks run" contradictory
- [RECOMMENDED] Core Rules R5: session controls outside R5; unknown intents Malformed; why live tuning queues in Saving states
- [RECOMMENDED] Core Rules R13: shutdown cap and expiry action
- [RECOMMENDED] Core Rules R13: EditorApplication.isPlaying inside #if UNITY_EDITOR; handler lets the re-raised wantsToQuit through; bridge component for callbacks
- [RECOMMENDED] Core Rules R9: trigger callbacks fire inside Simulate; queue them
- [RECOMMENDED] Open Questions 1: verify OnApplicationPause on minimised fullscreen, NavMeshAgent drift, shutdown completion signal (left as verification items)
- [RECOMMENDED] Formulas F1: knobs stored as float (0.1f × 20 → ceil 3); round before ceil
- [RECOMMENDED] Formulas F2: "under 1 ms behind, never ahead"
- [RECOMMENDED] Formulas F4: "ticks of 1/30 s" → 1 / tick_rate_hz; interval drift (accepted, documented)
- [RECOMMENDED] Cross-References: D3 governs F4's interval, not the clock
- [RECOMMENDED] Game Feel: hardcoded 0.3 s; "never frozen" claim vs Loading with no indicator
- [RECOMMENDED] Player Fantasy: "a crash undoes at most the last action or two" false while saves fail
- [RECOMMENDED] Header: Last Verified stale
- [RECOMMENDED] Open conflict 5: Run Flow asked for one line only; needs a second (crash after extracting)
- [RECOMMENDED] Acceptance Criteria: owning-reason and dev Internal error screenshots; AC57 Ending Run confirmation; AC59 retry count; notice pauses; R6 unscaled-time criterion; F1 cap test at 0.1f and 20 Hz
- [RECOMMENDED] Acceptance Criteria: split AC42 (not applied)
- [RECOMMENDED] Open Questions 7: begin and end intents now settled by Tools & Gear R6
- [RECOMMENDED] Edge Cases: Keep playing at home, held use on state change, release while paused, select during a waited write
- [RECOMMENDED] Game Feel: loading screen for Loading flagged to the Menus & Settings UX pass
- [RECOMMENDED] Open conflicts: Menus & Settings Ending Run wording and Tools & Gear end-intent flag and revert (flagged, 9 and 10)
Reviewed-Content-Hash: design/gdd/session-and-authority.md 6cd243a40a9f6ecccd0dc96aea33349c2bee7ddf
Reviewed-Content-Hash: design/registry/entities.yaml 13644555b7386b780beda16d9c62ec4c91ea1b2f
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/game-concept.md 938271886e41e9485ac0192a80f58c67d7875873
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md f88b33728076744df320c8a659b2ccda6797339f
Reviewed-Content-Hash: design/gdd/save-and-load.md b922d18c6221d464227e3525973c033cdb226653
Reviewed-Content-Hash: design/gdd/player-controller.md c33a88c4a1c0a48517b2a36b459d7862c710c06c
Reviewed-Content-Hash: design/gdd/run-flow.md 409820afad4301bd05b04406a1bdb794569bfeff
Reviewed-Content-Hash: design/gdd/storms.md 7455822f41b6a2ef0c6e8cbb7fb4ee9c48aa78b7
Reviewed-Content-Hash: design/gdd/stash.md f792abfdd3ea568c45e5366be760c5c3aa98beb7
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 60d0a8745a191b9e9137656c51591f164c3bb762
Reviewed-Content-Hash: design/gdd/first-run-guidance.md 7e2108a7b499bebfa9f4ed79d86dfda79c39b5e8
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md f073a861d32476783d3e5897064dd54227ea7afd
Reviewed-Content-Hash: design/gdd/creature-ai.md 5acc6753e075d983506018f32681238c6a37716d
Reviewed-Content-Hash: design/gdd/tools-and-gear.md e28660d73047403ee67920408159ea18a31b7e8d
Reviewed-Content-Hash: design/gdd/gathering.md 7b03e53c97a7f6a57b22be11ce18149d2eedeeaf
Reviewed-Content-Hash: design/gdd/systems-index.md 86121883ae03e483277576a6e736adf874a14832
Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md cc84170cdb537f0c15976dd57743b457eb7a5897
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md fcc09078ab3cf8ce67a91af226183714eb5d29a8
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 220319fd90d8516040a3bcfbd1ab39f474ae1ea0
Reviewed-Content-Hash: docs/engine-reference/unity/modules/networking.md ab0ada43362406731784044326eed68fd25aa3b1
Note: the target's hash stamps the document as reviewed (HEAD a4297a9, before revision 4). Sibling GDDs are stamped at their working-tree versions, which other review sessions may be editing.

### Revision 4 — 2026-11-29 (not a review)
Every blocking item and most recommended items applied in the same side session, at the designer's standing approval: end intents (check order, declared flag, no-op outside play, no save point, no revision on a no-op) and held uses ended on every state change and connection leave; Select refused silently while saving with the client reverting; sequence numbers for player intents only; session controls outside R5; owning systems choose which of their reasons are shown; Keep playing on the home waited-write notice (decision 26 kept); Ending Run quit wording "may lose … Quit anyway?" until an attempt fails; disclosure "from launch" with the cancelled-launch case; R9 frame order, SyncTransforms on every peer, trigger callbacks queued; shutdown 2 s anomaly rule, editor guard, bridge component; resync limits; F1 ranges and float rounding, F2 wording, F4 integer types and D3; stale Dependencies, open conflicts (1 to 7 applied by owners, 8 to 10 new) and OQ2 closed; OQ1 verification items. Acceptance criteria: AC2 split (2b), AC13 70 cells, AC25, AC26, AC49, AC57, AC59 and AC71 updated, new AC72 to AC78; 81 in all. Not applied: splitting AC42. CD rulings are decisions 34 to 40 (not yet in production/session-logs/decision-log.md). Status In Review.

## Review — 2026-11-29 — Verdict: APPROVED
Review mode: lean · Workflow: full
Scope signal: L
Specialists: none (lean)
Blocking items: 0 | Recommended: 3
Summary: Narrow re-review chosen by the designer to end the full-review loop; only two questions decided the verdict: are the fourth review's 14 blockers resolved, and does any MVP rule contradict another doc or make the system unbuildable. All 14 are resolved in revision 4 (checked: R4 check order for end intents, R5 end-intent row and paragraph, held uses ended on state changes, owning systems choose shown reasons, Keep playing at home, Ending Run "may lose" wording, disclosure from launch, R9 frame order and SyncTransforms on every peer, F1 ranges, F4 integer types, Dependencies/OQ2, AC13/25/26/71, AC72 to 78; AC25 and AC26 arithmetic re-checked). Open conflicts 8 to 10 confirmed applied in run-flow, menus-and-settings and tools-and-gear. The freshness check reported the doc CHANGED (it would insist on a full review); the designer's narrow scope was applied instead.
Prior verdict resolved: Yes (all 14 blockers)
Findings:
- [RECOMMENDED] Dependencies, open conflicts: home-hud-and-panels.md R13 lists the home failed-save notice as "(Retry, Quit)", missing Keep playing; flagged as open conflict 11 (one word in Home HUD; this doc is the owner and already correct)
- [RECOMMENDED] Dependencies, open conflicts: "Open (revision 4)" heading over applied items and conflict 5's stale "during a run" quote; fixed in this pass
- [RECOMMENDED] Core Rules R4 step 2 / R5 table: "end intents skip the R5 cell" while the table gives them a cell; harmless (the paragraph below settles it), could be reworded
Reviewed-Content-Hash: design/gdd/session-and-authority.md 40b32e2604e83e227e0e8de206fdefb1a68619a2
Reviewed-Content-Hash: design/registry/entities.yaml 173365189025c05ce289328ad4992249d80a9bcc
Reviewed-Content-Hash: .claude/skills/design-review/SKILL.md 4dcc8b81162613c757144532f1b72708ab3ba27f
Reviewed-Content-Hash: design/gdd/run-flow.md 4e606018f567fb2e6fbcc104625b3ddd82f143f1
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 843e4b8332ac81a99f2f8c2d876e728a075fa207
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 47237997d326bc8a67af0f3ff7db8ba7ca4f6a36
Reviewed-Content-Hash: design/gdd/save-and-load.md 0302c0abd6529abc2b2d06b969021dce0fa7913c
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md 6189011ae6e35aab38a0448213ad6d5c6ca38c93
Reviewed-Content-Hash: design/gdd/gathering.md 0190637196129a05dcce2ebe1a2ab1f2bff25c54
Note: lean narrow re-review; sibling GDDs stamped are only those re-read for open conflicts 8 to 11. Status set to Approved in the doc header; systems-index.md not edited by this session.
