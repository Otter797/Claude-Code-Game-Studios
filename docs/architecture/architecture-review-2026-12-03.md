# Architecture Review Report
Date: 2026-12-03
Mode: full
Workflow: full
Engine: Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Netcode for GameObjects 2.14.0, Windows x64 IL2CPP
GDDs Reviewed: 24 (systems-index rows 1–24, all Approved)
ADRs Reviewed: 15 (0001–0015; all Accepted)
Verdict: PASS

Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md 17ce1ea72862fbbb680599e470bad180fd7aad37
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md f276e6e89cd4e9605188010b9ffd0616db017970
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 393c778437d6b201e79f86e6bca254aba119866a
Reviewed-Content-Hash: docs/architecture/adr-0004-data-catalog-format-and-layout-bake.md 019abed306dfc35334ff702794d19c761a5c5354
Reviewed-Content-Hash: docs/architecture/adr-0005-simulation-tick-order-and-determinism.md e04bfeb660085b0387ddca8cc4bba0b2c85af1d9
Reviewed-Content-Hash: docs/architecture/adr-0006-input-and-interact-arbiter.md 77c806d59d157dcd177fd08e18eb1a2d209a55f2
Reviewed-Content-Hash: docs/architecture/adr-0007-reference-machine-and-performance-budgets.md c007e164b40b061e43d45d0d263969e11740859e
Reviewed-Content-Hash: docs/architecture/adr-0008-physics-mode-and-player-controller.md ba7f8113f2225bbdc3c4f87c54111e99ce9d52e7
Reviewed-Content-Hash: docs/architecture/adr-0009-ui-toolkit-hud-framework.md 41483419473c8f1da9b6f0a6536cb5cfbd41f3a7
Reviewed-Content-Hash: docs/architecture/adr-0010-home-rendering-piece-views-stash-instancing-urp-feature-set.md 102a3769105ed58b9461955dfa1659180a02e2e4
Reviewed-Content-Hash: docs/architecture/adr-0011-asteroid-navigation-and-host-world-queries.md f62056aefd739e40728359b37600e12a06c66727
Reviewed-Content-Hash: docs/architecture/adr-0012-run-scene-presentation.md 9beb29fb9bc6fb3deaa366cb20e5355b58c1fa0d
Reviewed-Content-Hash: docs/architecture/adr-0013-save-format-v1-amendment.md 8a27e1235eb3c1e042f569c09c923c018fb07caa
Reviewed-Content-Hash: docs/architecture/adr-0014-network-model-amendment-tick-scenes-replication-world-query.md ea12ff426a07bdfdb2e660193f4169aebafcb9f6
Reviewed-Content-Hash: docs/architecture/adr-0015-save-write-path-and-serializer.md b090d8492173aa0aa0e4bd324e78700e16291916
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md a91b746c826f446c74ebb64046ccebbba7c066d3
Reviewed-Content-Hash: design/gdd/asteroid-world.md d68a84863e6679b744a453a5bdee96d4595c677d
Reviewed-Content-Hash: design/gdd/audio.md 3bb72c2e3f109579b68d77c92ba18f4db39004ad
Reviewed-Content-Hash: design/gdd/building.md 3388a7f7b62502b99d61bb0efaa8f1d760102a12
Reviewed-Content-Hash: design/gdd/crafting.md 0b9343688b55ce2afee99fcbe6d56678e6e35aea
Reviewed-Content-Hash: design/gdd/creature-ai.md 9ee91e6ff22bd33727f9164e6e3026bd24c77a37
Reviewed-Content-Hash: design/gdd/farming.md bcb2d7e9917276a748479e6a402d9ee5a07f9cd9
Reviewed-Content-Hash: design/gdd/first-run-guidance.md 2ec4479498272f5f604074e49ae2fafeaed02599
Reviewed-Content-Hash: design/gdd/game-concept.md 941328a575ccb8b2a87b92859978df24cdfcc73a
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md d609a5a3e31481cac79bb273773b40b7c6fb0015
Reviewed-Content-Hash: design/gdd/gathering.md 545ae2790ce61ea02afb4cc5231f43a3e6a889cc
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-30-r2.md 95052ee930619183ae6be78bea3175e8af98e6cc
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-30-r3.md 36eb7eafa45df0749bd65734d7cf9d58f1f8345a
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-30.md 408642ebd56e7c0d391e88da3a02a0de10e04a38
Reviewed-Content-Hash: design/gdd/health-and-damage.md 8d94332a4dd886aa0b023565efadda29b121d44f
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md b234181500ebc752dce5c3a0b0a978553f87b9a9
Reviewed-Content-Hash: design/gdd/home-valley.md f7f6d0096d0a4176224e2288485ba1ca84b2a0ce
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 053d317a8a3bfaadcc43cae83bb97c431a6bf26f
Reviewed-Content-Hash: design/gdd/input.md f99eefee6e41b4d57d2c92e2ce3f16a38a82c63a
Reviewed-Content-Hash: design/gdd/market-and-trading.md 82288bbaaa6d70f54b76bd7621251e3cd0bf88ba
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 7531bfd5872f059dcad6cb53bc7700aacecc3b71
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 357c9d958146eb44ef793b8fa9f6b37c4ea01a63
Reviewed-Content-Hash: design/gdd/mining.md bd8570f59443a39247064f2ea2224fc9e865f23f
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 46fed74f11dcad4a25dbb7e5be95c8ad4c14acef
Reviewed-Content-Hash: design/gdd/oxygen.md 2c8720e5e659418145478b3c6f7d1c456890bd48
Reviewed-Content-Hash: design/gdd/pack.md 48e0c6d23bfd37638c63520ff01c362d3209e47f
Reviewed-Content-Hash: design/gdd/perception.md 45556cdab24e31b70c64343740901e5da873dab7
Reviewed-Content-Hash: design/gdd/player-controller.md 4335dfcce6bb15988fadbe946a9ac10b53072e50
Reviewed-Content-Hash: design/gdd/run-flow.md f21006c17a90c411b322d3f6ccb236819676c1d0
Reviewed-Content-Hash: design/gdd/run-hud.md 3b12266569fd8d8390fc56607d63318bbfe05e7f
Reviewed-Content-Hash: design/gdd/save-and-load.md 4c81b6c7215a07ff303d5e99c3bbb07ecd6b8b94
Reviewed-Content-Hash: design/gdd/session-and-authority.md eb92cdeb85a40dcfd064c6f1b1f5095440decc9d
Reviewed-Content-Hash: design/gdd/ship-and-destination-map.md 8880fdb1ba7f70805516c49006de1ea13e497580
Reviewed-Content-Hash: design/gdd/stash.md c200cd230ed5555006d7b4394c46087f64a92f74
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 995fc71dcca990933ad4cb5630dc2d62911b5cdc
Reviewed-Content-Hash: design/gdd/storms.md c147d22d82c0eee6bbdf481c5cb0d2583e7143b0
Reviewed-Content-Hash: design/gdd/systems-index.md 1aca6a541916b08a0d87790b8b3f367bf8ebf20b
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 71987fe926d6c3f9750f1d9a5e4d28bbf959c7e3
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md 9347b8f90f7569c9873fa13a5899c5e92ca54c18
Reviewed-Content-Hash: docs/architecture/tr-registry.yaml c49d5e7a7fb5396355211e9c77bbeb4cf41f3133
Reviewed-Content-Hash: docs/architecture/architecture.md 8ce26375f780b5b805023b0057fc53b5a3e04bc7
Reviewed-Content-Hash: docs/engine-reference/unity/PLUGINS.md 8d99063a63269d629be11e9e00e9f460188b689a
Reviewed-Content-Hash: docs/engine-reference/unity/VERSION.md 93e9a6f3b692583add3b871525c920669ab688bb
Reviewed-Content-Hash: docs/engine-reference/unity/breaking-changes.md fb4b916b76b87bf474a4152ce8c64f7c02e7b747
Reviewed-Content-Hash: docs/engine-reference/unity/current-best-practices.md 764d12ee314452d4d814380074ea157d0984ec37
Reviewed-Content-Hash: docs/engine-reference/unity/deprecated-apis.md a8216efd06ba1b7f2ae3bb16ec8b6d3afe902eb8
Reviewed-Content-Hash: docs/engine-reference/unity/modules/animation.md e0601eeba72565d71e1dd2a8bb267eb966d10a5f
Reviewed-Content-Hash: docs/engine-reference/unity/modules/audio.md 56c04c15cb9a356b87a27df5d0fcf67f18db9302
Reviewed-Content-Hash: docs/engine-reference/unity/modules/input.md 252019088414277e8858bdb102f31bbf6f4f2491
Reviewed-Content-Hash: docs/engine-reference/unity/modules/navigation.md 5ad1eaf8341d6d08455b5f7e3ce7565bd1067280
Reviewed-Content-Hash: docs/engine-reference/unity/modules/networking.md d502eab3de8272e9ec63de762780e344eebc916f
Reviewed-Content-Hash: docs/engine-reference/unity/modules/physics.md 191e8d8d502363a99e80670942d251ef819a3976
Reviewed-Content-Hash: docs/engine-reference/unity/modules/rendering.md 4b59564bf252b6c0de8bb27debc7de1937ee33ad
Reviewed-Content-Hash: docs/engine-reference/unity/modules/ui.md f273c020fdc8568f6850761cb6f5860c5c8a8d49
Reviewed-Content-Hash: project.yaml e4b98fbe41c350d0e1b46c2cb4524b927849902a
Reviewed-Content-Hash: .claude/docs/technical-preferences.md 2f78ca754541c5a58b3fc14290f527287793e9e9
Reviewed-Content-Hash: .claude/skills/architecture-review/SKILL.md 8c1dd9d6f27f396e3b769b939de27d780d7c486a
Reviewed-Content-Hash: .claude/skills/architecture-review/references/1-load.md 9a65759ebdbb2cb1f9744775bfed18cb25e76347
Reviewed-Content-Hash: .claude/skills/architecture-review/references/2-extract-requirements.md d08ea0b0e9ab9760b0d8bfe0cd9115f0bc40f8e2
Reviewed-Content-Hash: .claude/skills/architecture-review/references/3-traceability.md bb7b6b65c5e5e5b8869fa692413aa831615dede7
Reviewed-Content-Hash: .claude/skills/architecture-review/references/4-conflicts.md 0d30f8173b23248a32523a365b606dd1ce9642ab
Reviewed-Content-Hash: .claude/skills/architecture-review/references/5-engine.md 9a0de3ccca214e473e9433450462e0c6e57f9de2
Reviewed-Content-Hash: .claude/skills/architecture-review/references/6-document-coverage.md dcce78482ec2ce60048989b6f9d1f797dd0a9a0e
Reviewed-Content-Hash: .claude/skills/architecture-review/references/7-report.md a43e17378df952791974dab5f10d7a98c16156fe
Reviewed-Content-Hash: .claude/skills/architecture-review/references/8-write.md bf6d8946fc7b9e19eda7f65503a5c8f593a0d2b1
Reviewed-Content-Hash: .claude/skills/architecture-review/references/9-handoff.md ade419da14b200ae3bc8d00ed3f2c04707a6275b
Reviewed-Content-Hash: .claude/skills/architecture-review/references/lens-engine.md d7770f2737d185cf51a338aaf550fa01b773fb07

---

Run under the designer's standing approval (autonomous): the recommended option was taken at each ask. Writes: this report, `docs/architecture/requirements-traceability.md`, `docs/architecture/tr-registry.yaml` (TR-hunter-007's text revised, no new ID; version 3; `registry.sh validate`: 0 duplicate, 0 tr_unknown, 0 path_missing, 0 status, 0 layout), the Traceability coverage counts in `architecture.md` (the counts the r2 review called stale; no other line of it changed), and the breadcrumb in `production/session-state/active.md`. **No ADR, GDD or systems-index row was edited, and no Status was changed.** Every action below is for the designer, the technical director or a later `/architecture-decision` / GDD pass.

**Freshness check (Phase 1a):** prior report `architecture-review-2026-12-01-r2.md` (Mode full, Workflow full, so it covers this run). Not stood on: ADR-0007, 0009, 0010, 0011, 0012 and 0014 `CHANGED`; `hunter-escalation.md` and `visual-feedback-and-lighting.md` `CHANGED`; `architecture.md` and engine-reference `modules/input.md` and `modules/networking.md` `CHANGED`. All of these come from one commit, `39f86ac` (the r2 fixes); the working tree has no other doc change. Full re-run, with the r2 matrix as the baseline and every changed line of `39f86ac` re-read. No `UNRESOLVED` glob. `docs/consistency-failures.md` does not exist (not stamped; nothing appended).

**Inputs:** 24 Approved MVP GDDs (systems-index rows 1–24; `design/gdd/` holds 37 `.md` files, of which rows 25–35, `game-concept.md`, `systems-index.md` and three cross-review reports are context only; `visual-feedback-and-lighting.md` was read for its ADR-0012 sync), `architecture.md`, 15 ADRs (each carries Status, Decision, GDD Requirements Addressed, Engine Compatibility, ADR Dependencies and Performance Implications; all `Accepted`), `docs/engine-reference/unity/` (VERSION, breaking-changes, deprecated-apis, modules rendering, networking, input, navigation, ui), `design/ux/hud.md` (for the rise notice).

Requirements are the registry's 272 TRs. The GDD delta since r2 is two files: Hunter Escalation R3 now names the run event `HunterRose{level}` (one TR text revised, TR-hunter-007), and Visual Feedback & Lighting (row 25, Vertical Slice, not in the registry) took ADR-0012's four syncs. **No new requirement.** No stories exist (`production/epics/` is absent), so Phase 3b is skipped.

### Traceability Summary
Total requirements: 272
- ✅ Covered (Accepted ADR): 240
- ➖ No ADR needed (rule fully specified by its GDD): 32
- 🟡 Covered (Proposed): 0 (all 15 ADRs are Accepted)
- ⚠️ Partial: 0
- ❌ Gaps: 0

| Layer | Total | ✅ | ➖ | ⚠️ | ❌ |
|---|---|---|---|---|---|
| Foundation (Game Data & Tuning, Session & Authority, Input) | 43 | 43 | 0 | 0 | 0 |
| Core | 91 | 79 | 12 | 0 | 0 |
| Feature | 118 | 99 | 19 | 0 | 0 |
| Presentation | 20 | 19 | 1 | 0 | 0 |

**TR-hunter-007 is now ✅.** ADR-0014 D4's change-list row lists `HunterRose{level}` among the run events (amendment note 2026-12-03). Hunter Escalation R3 raises it on each rise. ADR-0012 D4 consumes it for the dim step, and `design/ux/hud.md` reads it for the rank-1 notice through ADR-0009 D7's generic change-list presenters. The full per-TR matrix is in `docs/architecture/requirements-traceability.md`.

### Coverage Gaps (no ADR exists)

**None.** Foundation 0, Core 0, Feature 0, Presentation 0. No partial.

### Cross-ADR Conflicts

**No 🔴 conflict: no cycle, and no data-ownership, state-authority or budget conflict between ADRs.**

The r2 fixes, confirmed against the text:

| r2 item | Fix in `39f86ac` | Confirmed |
|---|---|---|
| 🔴 ADR-0010 ↔ ADR-0012 cycle | ADR-0010's Depends On row no longer lists ADR-0009, 0011 or 0012; they are under Enables / Related | ✅ `adr-dep-graph.sh`: no `CYCLE` |
| 1. `HunterRose{level}` missing from ADR-0014 D4 | ADR-0014 amendment note + D4 change-list row; Hunter Escalation R3 and Interactions; ADR-0012 D4 and its Depends On row | ✅ |
| 2. Home reflection cubemap owner | ADR-0010 D5: `ValleyLightState` owns it, `defaultReflectionMode = Custom`, `customReflectionTexture` per calm/storm look, set on look change. Same API and rule as ADR-0012 D2 and `modules/rendering.md` | ✅ |
| MEDIUM: home ambient writes | ADR-0010 D5: trilight written only when the blend changes by more than 1/1024 per channel (ADR-0012 D2's epsilon), never every frame in a steady state; ~0.2 ms per changed frame named | ✅ (see advisory A2) |
| 3. ADR-0007 navigation rows | ADR-0007 amendment note; rows for the Creature AI nav share, the Hunter rise check and the recovery choice; the refusal row lost "Proposed"; `Nav.*` markers under Key Interfaces | ✅ in content (see advisories A1, A3) |
| 4. Stale "Status stays Proposed" / "being drafted" notes | Removed from ADR-0009, 0010, 0011, 0012; ADR-0010 and 0011 Post-Cutoff rows now say what the spikes verified | ✅ (three leftovers, A4) |

The 2026-12-03 amendments introduce no new conflict:
- ADR-0010 D5's ambient rule matches ADR-0012 D2 word for word in the epsilon and the cost.
- Both ADRs set `RenderSettings` reflection and ambient modes in their own scenes. Each scene's director must set them when its scene activates, as r2 noted.
- The new ADR-0007 rows copy ADR-0011 D4, D6 and D7's values without changing them.

**Advisories (low; none changes a decision):**
- **A1. ADR-0007's tick table is split by a blank line** (line 106, between the refusal row and the three rows added 2026-12-03). In Markdown a blank line ends a table, so the three new rows render as plain text with no header. `/create-control-manifest` and readers will miss them as budget rows. Fix: delete the blank line.
- **A2. ADR-0010 D5 counts the ambient write "against D9's change-frame line".** D9's table has no line by that name; its nearest is "A frame applying one change list". The blend frames (F1 `storm_blend_s` 4 s, every frame) are not change-list frames. During F6's 600 s approach the epsilon limits writes to about one every 1.5 s at a 40% sun dim. Both fit the 1.0 ms and 2.0 ms lines. Fix: name the blend frames in D9's change-frame line.
- **A3. ADR-0011 D4's per-call ceilings add up to more than the budget they split.** Six `TryPath` at ≤ 0.05 ms (0.3 ms) plus 26 grounding `SampleNav` at ≤ 0.01 ms (0.26 ms) is 0.56 ms. That is over Creature AI's 0.5 ms p95 before any state logic. ADR-0007 now carries the same row. The N2 spike's IL2CPP numbers fit easily (0.196 ms all-longest plus 26 × 0.0005 ms). The ceilings are the problem, not the design. Fix: lower the grounding ceiling to ≤ 0.005 ms, or state the split as a total.
- **A4. Leftover stale text.**
  - ADR-0008 line 249 lists "ADR-0014 (Proposed)" under Related; ADR-0014 is Accepted.
  - ADR-0012 line 383 still calls `HunterRose{level}` a "follow-up" for ADR-0014.
  - ADR-0012 line 354 (GDD sync list) still says the event "needs" a name.
  - ADR-0011 D4 still says "(ADR-0007 rows on acceptance …)".
  - `design/ux/hud.md` line 619 cites "Hunter Escalation R5" for `HunterRose`; the GDD raises it in R3.

### ADR Dependency Order (`bash .claude/scripts/adr-dep-graph.sh`)

`ADRS: 15`, 62 edges (65 in r2; ADR-0010's three stale edges are gone). **No `CYCLE`, no `BLOCKED_BY_CYCLE`, no `NO_DEPS_SECTION`, no `UNFILLED_DEPS`.** Every edge points at an Accepted ADR.

`ORDER: adr-0001, adr-0007, adr-0002, adr-0003, adr-0006, adr-0013, adr-0004, adr-0005, adr-0015, adr-0008, adr-0014, adr-0009, adr-0010, adr-0011, adr-0012`

Recommended implementation order (as emitted):
- Foundation (no dependencies): ADR-0001 network model; ADR-0007 reference machine and budgets
- ADR-0002 persistence (0001) → ADR-0003 home and storm persistence (0001, 0002); ADR-0006 input and arbiter (0001, 0002)
- ADR-0013 save format v1 (0002, 0003)
- ADR-0004 data catalog and layout bake (0001, 0002, 0003, 0007, 0013)
- ADR-0005 tick order and determinism (0001, 0003, 0004, 0006, 0007, 0013)
- ADR-0015 save write path (0001, 0002, 0003, 0004, 0007, 0013); ADR-0008 physics mode and controller (0001, 0005, 0006, 0007)
- ADR-0014 network amendment (0001, 0003, 0004, 0005, 0008)
- ADR-0009 UI Toolkit HUD (0001, 0002, 0004, 0005, 0006, 0007, 0014); ADR-0010 home rendering (0003–0008, 0014); ADR-0011 navigation (0001, 0002, 0004, 0005, 0007, 0008, 0014)
- ADR-0012 run scene presentation (0001, 0004, 0005, 0007, 0008, 0009, 0010, 0014)

### GDD Revision Flags (Architecture → Design Feedback)

The r2 flags, rechecked:
- **visual-feedback-and-lighting.md: resolved.** The technical-artist note, R8, F3's `ambient` source and the Content row now match ADR-0012 D2, D3 and D5. The Last Updated note records the sync.
- **hunter-escalation.md: half resolved.** The `HunterRose{level}` half is applied (R3, Interactions). The other half is still open:

| GDD | Assumption | Reality (from ADR) | Action |
|---|---|---|---|
| hunter-escalation.md | R3 samples rise points with no sample radius; the Tuning Knobs have no `rise_sample_m` | ADR-0011 D8 calls `SampleNav(candidate, rise_sample_m, burrowerKind)` and calls `rise_sample_m` "Hunter Escalation's knob". Its GDD-sync list marks the item "*not yet applied*: this ADR gives no value for it" | Revise (doc sync): add `rise_sample_m` with a value to R3 and the Tuning Knobs before the first Hunter Escalation story (Milestone B) |

The systems index was **not** updated: the caller ruled out GDD and index edits. If the designer agrees, `hunter-escalation.md` takes Status `Needs Revision` for this one knob, or the knob is added in a narrow edit.

### Engine Compatibility Issues

**Engine Audit Results**
- **Engine:** Unity 6.3 LTS, editor 6000.3.29f1 (installed and pinned), URP 17.3.0, NGO 2.14.0, Input System 1.20.1, AI Navigation 2.0.16.
- **ADRs with an Engine Compatibility section:** 15 / 15; all name 6000.3.29f1.

**Deprecated API references: none in use.** Same as r2:
- `ScriptableRenderPass.Execute`, `CommandBuffer.DrawMesh` and `OnPreRender` are forbidden or unused.
- UGUI supplies `EventSystem` only.
- The legacy Particle System is a fallback only (ADR-0010 D5, ADR-0012). Advisory: falling back to it would mean using a deprecated system.
- ADR-0001's `[Rpc(SendTo.Server)]` is now the verified form in `modules/networking.md`, which prefers it to `[ServerRpc]`.

**Stale version references: both r2 items closed.**
- `modules/networking.md` now records NGO 2.14.0, `[Rpc(SendTo.Server)]`, `SinglePlayerTransport` and the update stages (closes ADR-0001 Verification 4's reference gap).
- `modules/input.md` now records Input System 1.20.1 and the update mode. It still says version-specific claims are unconfirmed for 1.20.1, so ADR-0006's Input spike stays open.

**Post-cutoff API conflicts: none.** The reflection override (`DefaultReflectionMode.Custom`, `customReflectionTexture`) is now used by both ADR-0010 and ADR-0012 with the same assumptions, and `modules/rendering.md` verifies it at runtime.

**Unverified engine claims.** These are verification gates, not conflicts; all are unchanged from r2:
- ADR-0009 U4–U13 and the root KeyDown/KeyUp swallow.
- ADR-0010 R4 offset, R5–R9.
- ADR-0011 N3–N5, N7, N8, N10, N11.
- ADR-0012 R2–R7. R4 is the joint VFX Graph spike; `com.unity.visualeffectgraph` is not in the manifest yet.
- ADR-0015 W1–W9, ADR-0008 V1–V6, ADR-0014 network spike 1–7, the ADR-0006 Input spike, ADR-0007 V1.

#### Engine Specialist Findings (Unity lens, `references/lens-engine.md`)

**Confirmed** (`modules/rendering.md`, `networking.md`, `input.md`):
- **r2's MEDIUM flag is closed.** ADR-0010 D5 throttles the trilight write exactly as ADR-0012 D2 does. The GPU Resident Drawer's probe re-upload is named and costed.
- **r2's reflection flag is closed.** Every scene now names who supplies its reflection cubemap.
- The amendments add no `Find`, `SendMessage`, `Resources.Load`, per-frame `GetComponent` or `NavMeshAgent`. Views still read `PublishedStateMirror` only. `HunterRose` travels on the reliable ordered change list, as every run event does.

**Flag (LOW, ADR-0010 D5): the timing of the reflection swap.** The cubemap is swapped when the look changes, "not blended". The calm → storm transition is a 4 s trilight blend, so the gloss reflection jumps once inside that blend. This is an art call, not an engine fault. `unverified`: the reference does not say whether a mid-frame `customReflectionTexture` swap costs a GRD re-upload. Measure it at the storm-show story.

**Carried from r2, unchanged:**
- ADR-0004 D7's `SHA256Managed` is obsolete in modern .NET (`unverified` against the reference; the hashing seam exists).
- `DontDestroyOnLoad` is used for bootstrap roots and `UiRoot` only. This is deliberate.
- ADR-0011 N9: the route graph bake and its CI re-bake run in the editor only.
- Allocation checks are measured in players only (N1, U3).

### Architecture Document Coverage (`architecture.md`)
- **Coverage holds.**
  - All 24 systems appear in the layer map, tier matrix and Module Ownership.
  - There is no orphaned architecture.
  - Data Flow 1–5 cover the GDDs' cross-system paths.
  - The `IWorldQuery` sketch now points to ADR-0011 for the navigation members.
- **r2 items closed:**
  - Line 502 now reads "ADR-0009–0012 were all Accepted 2026-12-01".
  - QQ-07 and QQ-11 are marked answered (ADR-0011 D1; ADR-0010 D4/D5).
  - The Traceability coverage counts are updated by this run to 240 / 32 / 0 / 0.
- **Still stale (doc sync, not coverage):**
  - The ADR Audit "Quality check" is the 2026-12-01 one. It says "11 ADRs, 33 edges"; the graph now has 15 ADRs and 62 edges.
  - In the ADR Audit, the ADR-0001 note says `modules/networking.md` "still lacks 2.14.0", which is now fixed.
  - In the ADR Audit, the ADR-0006 note says the reference is "written against 1.11", but `modules/input.md` now records 1.20.1.
  - The ADR-0007, 0010 and 0014 rows do not mention their 2026-12-03 amendments.
  - The `docs/registry/architecture.yaml` updates named by ADR-0011's and ADR-0012's Migration Plans still await approval. The file names ADR-0001–0003 and 0007 only.
  - Minor, carried: the systems-index Layer column says "Core" for rows 1–3, the three Foundation systems.

---

### Verdict: PASS

All 272 requirements are covered by Accepted ADRs or fully specified by their GDDs:
- 0 gaps in every layer.
- 0 partials.
- No coverage rests on a Proposed ADR.

The dependency graph has no cycle. No cross-ADR conflict remains. No deprecated API is in use, and every ADR is pinned to the installed editor.

The advisories (A1–A4), the one GDD revision flag (`rise_sample_m`) and the doc-sync items in `architecture.md` are recorded for follow-up. Each is a text fix that changes no decision.

### Blocking Issues
None.

### Recommended follow-ups (non-blocking, before the stories they touch)
1. ADR-0007: delete the blank line inside the tick table (A1).
2. ADR-0011 D4 / ADR-0007: make the per-call nav ceilings fit the 0.5 ms (A3). ADR-0010 D9: name the blend frames in the change-frame line (A2).
3. Hunter Escalation: add `rise_sample_m` with a value to R3 and the Tuning Knobs (before Milestone B's first Hunter Escalation story).
4. Text clean-up: ADR-0008 line 249, ADR-0012 lines 354 and 383, ADR-0011 D4's "on acceptance", `hud.md` line 619's R5 → R3. In `architecture.md`, resync the ADR Audit table (graph counts, ADR-0001/0006 notes, the 2026-12-03 amendments).

### Required ADRs
None new, and no amendment required for coverage.

### Handoff (Phase 9)
Pre-gate checklist (Glob, 2026-12-03):
- ✅ `StarHaul/Assets/Tests/EditMode/`, `StarHaul/Assets/Tests/PlayMode/` (the project's `engine.test_root`)
- ✅ `.github/workflows/tests.yml`
- ✅ `design/accessibility-requirements.md`
- ✅ `design/ux/interaction-patterns.md`

All pre-gate items exist and no blocking ADR gap remains. **Next: `/gate-check pre-production`.** Optionally, apply follow-ups 1–4 first (none blocks). Re-run `/architecture-review` after any ADR amendment.
