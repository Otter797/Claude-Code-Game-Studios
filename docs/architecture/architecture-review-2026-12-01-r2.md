# Architecture Review Report
Date: 2026-12-01 (second run, r2)
Mode: full
Workflow: full
Engine: Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Netcode for GameObjects 2.14.0, Windows x64 IL2CPP
GDDs Reviewed: 24 (systems-index rows 1–24, all Approved)
ADRs Reviewed: 15 (0001–0015; all Accepted)
Verdict: FAIL

Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md 17ce1ea72862fbbb680599e470bad180fd7aad37
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md f276e6e89cd4e9605188010b9ffd0616db017970
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 393c778437d6b201e79f86e6bca254aba119866a
Reviewed-Content-Hash: docs/architecture/adr-0004-data-catalog-format-and-layout-bake.md 019abed306dfc35334ff702794d19c761a5c5354
Reviewed-Content-Hash: docs/architecture/adr-0005-simulation-tick-order-and-determinism.md e04bfeb660085b0387ddca8cc4bba0b2c85af1d9
Reviewed-Content-Hash: docs/architecture/adr-0006-input-and-interact-arbiter.md 77c806d59d157dcd177fd08e18eb1a2d209a55f2
Reviewed-Content-Hash: docs/architecture/adr-0007-reference-machine-and-performance-budgets.md ff3104d7abb43e178a6f94d79ec1fbff32f090e5
Reviewed-Content-Hash: docs/architecture/adr-0008-physics-mode-and-player-controller.md ba7f8113f2225bbdc3c4f87c54111e99ce9d52e7
Reviewed-Content-Hash: docs/architecture/adr-0009-ui-toolkit-hud-framework.md 0c858db25d873c76e37eccfc4d3745805841d548
Reviewed-Content-Hash: docs/architecture/adr-0010-home-rendering-piece-views-stash-instancing-urp-feature-set.md 651bc890718ff9e03c94f8fc552d0061d358608c
Reviewed-Content-Hash: docs/architecture/adr-0011-asteroid-navigation-and-host-world-queries.md 654bd2042ce861b5b2146bd09c2f0b1ce0de7d65
Reviewed-Content-Hash: docs/architecture/adr-0012-run-scene-presentation.md ab837a43f4bf893ad798a96568cba24e81c44f04
Reviewed-Content-Hash: docs/architecture/adr-0013-save-format-v1-amendment.md 8a27e1235eb3c1e042f569c09c923c018fb07caa
Reviewed-Content-Hash: docs/architecture/adr-0014-network-model-amendment-tick-scenes-replication-world-query.md 45921cb49b3756fdaa155b399364002848556103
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
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 4d3ecc6e5fddeb0c48b26386098723b79e51a1c3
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
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md bdfa96aecc16b1712256993617cd008b1ae8ca6e
Reviewed-Content-Hash: docs/architecture/tr-registry.yaml 775d220b10504e1266b6d486d9bd140911584262
Reviewed-Content-Hash: docs/architecture/architecture.md 0a950d49deb4f0c1875a2ed96ed7fb0aebc1cf67
Reviewed-Content-Hash: docs/engine-reference/unity/PLUGINS.md 8d99063a63269d629be11e9e00e9f460188b689a
Reviewed-Content-Hash: docs/engine-reference/unity/VERSION.md 93e9a6f3b692583add3b871525c920669ab688bb
Reviewed-Content-Hash: docs/engine-reference/unity/breaking-changes.md fb4b916b76b87bf474a4152ce8c64f7c02e7b747
Reviewed-Content-Hash: docs/engine-reference/unity/current-best-practices.md 764d12ee314452d4d814380074ea157d0984ec37
Reviewed-Content-Hash: docs/engine-reference/unity/deprecated-apis.md a8216efd06ba1b7f2ae3bb16ec8b6d3afe902eb8
Reviewed-Content-Hash: docs/engine-reference/unity/modules/animation.md e0601eeba72565d71e1dd2a8bb267eb966d10a5f
Reviewed-Content-Hash: docs/engine-reference/unity/modules/audio.md 56c04c15cb9a356b87a27df5d0fcf67f18db9302
Reviewed-Content-Hash: docs/engine-reference/unity/modules/input.md 1b64a2381167d17c1b796d4d5f93a7e1fcc651e6
Reviewed-Content-Hash: docs/engine-reference/unity/modules/navigation.md 5ad1eaf8341d6d08455b5f7e3ce7565bd1067280
Reviewed-Content-Hash: docs/engine-reference/unity/modules/networking.md ab0ada43362406731784044326eed68fd25aa3b1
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

Run under the designer's standing approval (autonomous): the recommended option was taken at each ask. Writes: this report, `docs/architecture/requirements-traceability.md`, `docs/architecture/tr-registry.yaml` (4 requirement texts revised, no new ID; `registry.sh validate`: 0 duplicate, 0 tr_unknown, 0 status, 0 layout, 0 path_missing), and the breadcrumb in `production/session-state/active.md`. **No ADR, GDD or systems-index row was edited, and no ADR's Status was changed**; every action below is for the designer, the technical director or a later `/architecture-decision` / GDD pass.

**Freshness check (Phase 1a):** prior report `architecture-review-2026-12-01.md` (Mode full, Workflow full, so it covers this run's mode). Not stood on: 4 ADRs `NEW` (0009–0012); ADR-0001, 0004, 0005, 0006, 0007 `CHANGED`; 18 GDDs `CHANGED`; `tr-registry.yaml`, `architecture.md`, `project.yaml` and engine-reference `modules/ui.md`, `navigation.md`, `rendering.md` `CHANGED`. Full re-run. No `UNRESOLVED` glob. `docs/consistency-failures.md` does not exist (not stamped; nothing appended).

**Inputs:** 24 Approved MVP GDDs (systems-index rows 1–24; `design/gdd/` holds 37 `.md` files: rows 25–35, `game-concept.md`, `systems-index.md` and three cross-review reports are context only; `visual-feedback-and-lighting.md` was read for ADR-0012's sync items), `architecture.md` (Appendix A, 272 TRs), 15 ADRs (every one carries Status, Decision, GDD Requirements Addressed, Engine Compatibility, ADR Dependencies, Performance Implications; all `Accepted`), spike evidence `spikes/2026-11-30-engine-spikes.md`, `2026-12-01-ui-nav-spikes.md`, `2026-12-01-render-spikes.md`, `docs/engine-reference/unity/` (VERSION, breaking-changes, deprecated-apis, current-best-practices, modules ui, navigation, rendering, networking, input, physics).

Requirements are the registry's 272 TRs, delta-checked against the GDD changes since the prior review (`6196283..HEAD`, 364 added lines across 21 GDDs: the ADR-0009–0012 syncs, UX decisions and the prior review's fixes). **No new requirement.** Four TR texts were revised to the current wording: TR-session-010, TR-homehud-003, TR-stash-006 and TR-storms-012. No stories exist (`production/epics/` is absent), so Phase 3b is skipped.

### Traceability Summary
Total requirements: 272
- ✅ Covered (Accepted ADR): 239
- ➖ No ADR needed (rule fully specified by its GDD): 32
- 🟡 Covered (Proposed): 0 (all 15 ADRs are Accepted)
- ⚠️ Partial: 1
- ❌ Gaps: 0

| Layer | Total | ✅ | ➖ | ⚠️ | ❌ |
|---|---|---|---|---|---|
| Foundation (Game Data & Tuning, Session & Authority, Input) | 43 | 43 | 0 | 0 | 0 |
| Core | 91 | 79 | 12 | 0 | 0 |
| Feature | 118 | 98 | 19 | 1 | 0 |
| Presentation | 20 | 19 | 1 | 0 | 0 |

All 53 rows that were ⚠️ or ❌ on the prior run were re-traced against the new ADRs' `GDD Requirements Addressed` tables and decision text:

| Source | Rows covered | Includes |
|---|---|---|
| ADR-0009 | 27 | Core TR-pack-010, Foundation TR-input-002 |
| ADR-0010 | 9 | Core TR-valley-011/013, TR-player-011, TR-pack-008 |
| ADR-0011 | 9 | Foundation TR-session-010, Core TR-asteroid-002/003/006 |
| ADR-0012 | 2 of its 3 | — |
| ADR-0007 budget amendment | 4 | TR-economy-011, TR-tools-012, TR-mining-008, TR-oxygen-007 |
| ADR-0005 D6 amendment | 1 | TR-valley-007 (`spotjitter32/1`) |

The full per-TR matrix is in `docs/architecture/requirements-traceability.md`.

### Coverage Gaps (no ADR exists)

**None.** Foundation 0, Core 0, Feature 0, Presentation 0.

One partial, in the Feature layer:
- ⚠️ **TR-hunter-007** (hunter-escalation.md → Hunter Escalation → "each rise dims the fill light one step; notice event").
  - ADR-0012 D4 decides the dim step and consumes a `HunterRose{level}` run event.
  - ADR-0014 D4's change list is the replication contract, and it names no rise event. Its run events are `Damaged`, `Died`, `Woke`, `Stirred`, "use ended" and run end.
  - ADR-0012 itself records this as a follow-up for ADR-0014's next amendment.
  - Owner: technical director / network programmer (ADR-0014 D4 amendment). Domain Networking, Engine Risk LOW.
  - Needed before the first Hunter Escalation story (Milestone B).

### Cross-ADR Conflicts

**One 🔴 dependency cycle (declared; see the dependency section below). No data-ownership, state-authority or budget conflict.** The checks that came back consistent:
- **ADR-0006 and ADR-0009.** ADR-0009 partly amends ADR-0006 Decision 1: the UI module reads pointer actions only. ADR-0006 carries the dated "in effect" note. ADR-0009 also closes ADR-0006 Verification 7.
- **One quality authority.** ADR-0010 D9's presets set ADR-0012's `RunLookQuality` starting step; both ADRs say so.
- **Shared renderer.** `RunScreenFxFeature` sits on the shared `PC_Renderer`: ADR-0010 D1 lists it and ADR-0012 uses it.
- **Navigation members.** ADR-0011 implements ADR-0014 D8's members without renaming them.
- **GPU budgets.** The splits fit inside ADR-0007's 16.6 ms frame: home ≤ 12.0 ms calm and ≤ 13.0 ms show 1% low (ADR-0010 D9); Deep world ≤ 4.0 ms plus effects ≤ 3.0 ms (ADR-0012 D8).
- **Death drain.** It runs on ADR-0009's HUD clock (D5), as ADR-0012 D6 says.

Four low-severity items remain; none of them changes a decision:

1. **ADR-0012 vs ADR-0014 (Integration, low).**
   - ADR-0012 D4 consumes `HunterRose{level}`, and so does the Run HUD rise notice under ADR-0009 D7.
   - The event is missing from ADR-0014 D4's published run events.
   - Resolution: (a) amend ADR-0014 D4's list, or (b) state in ADR-0014 that D4's run-event list is open to additive kinds.
   - This is TR-hunter-007's partial.
2. **ADR-0010 vs ADR-0012 (Ownership, low).**
   - ADR-0012 D2 says every light rig supplies its own reflection cubemap, the home's included ("its rig is ADR-0010's `ValleyLightState`").
   - ADR-0010 D5 lists `ValleyLightState`'s outputs (sun, ambient gradient, fog, sky tint, Volume weights) without the reflection cubemap, and relies on the default sky reflection.
   - The spike showed that default stays daylight in a dark scene, and the storm show darkens the home.
   - Resolution: add `customReflectionTexture` (one per calm/storm look) to `ValleyLightState`'s outputs in ADR-0010 D5, or narrow ADR-0012 D2's rule to the run.
3. **ADR-0007 vs ADR-0011 (Performance record, low).**
   - ADR-0011's Migration Plan says that on acceptance ADR-0007 gains its remaining navigation rows: Hunter rise check, refusal p95, recovery choice and the `Nav.*` markers.
   - It also says the refusal worst-tick row loses its "Proposed" mark.
   - ADR-0007 still reads "ADR-0011 D7 (Proposed)" and has only the worst-tick row.
   - The budgets exist in ADR-0011 itself, so coverage holds.
4. **Stale status text inside Accepted ADRs (Doc, low).**
   - ADR-0009, 0010, 0011 and 0012 each keep a dated note ending "Status stays Proposed".
   - ADR-0010's and ADR-0012's `Depends On` rows still call sibling ADRs "Proposed (being drafted)".
   - ADR-0010's and ADR-0011's Post-Cutoff rows say no API is verified by a spike, though their spikes have run.
   - These notes are historical, but `/create-control-manifest` and `/story-readiness` read these rows.

### ADR Dependency Order (`bash .claude/scripts/adr-dep-graph.sh`)

`ADRS: 15`, 65 edges. **No `NO_DEPS_SECTION` and no `UNFILLED_DEPS` line**: every ADR declares its dependencies. **Two `CYCLE` lines:**

```
CYCLE: adr-0010 -> adr-0012
CYCLE: adr-0012 -> adr-0010
```

🔴 **DEPENDENCY CYCLE: ADR-0010 → ADR-0012 → ADR-0010.**
- ADR-0012 genuinely depends on ADR-0010: it works within D1's URP asset, renderer and presets.
- The edge to cut is **ADR-0010 → ADR-0012**. ADR-0010's `Depends On` row lists "ADR-0011 and ADR-0012 — Proposed (being drafted): no input from them is needed here". It lists ADR-0009 the same way ("this ADR assumes ADR-0007's 0.5 ms"). So the script reads three edges that the ADR itself says are not dependencies.
- The fix is a one-row text edit in ADR-0010: move ADR-0009, 0011 and 0012 to Related or Enables. It changes no decision.
- Until then **ADR-0010 and ADR-0012 are missing from `ORDER`**, and the record gives no implementation order for the two rendering ADRs.

No `BLOCKED_BY_CYCLE` line, and no edge points at a Proposed or missing ADR.

`ORDER: adr-0001, adr-0007, adr-0002, adr-0003, adr-0006, adr-0013, adr-0004, adr-0005, adr-0015, adr-0008, adr-0014, adr-0009, adr-0011` (ADR-0010 and ADR-0012 are on the cycle and not in it)

Recommended implementation order, reading the cycle as the ADRs' own text intends:
- Foundation (no dependencies): ADR-0001 network model; ADR-0007 reference machine and budgets
- ADR-0002 persistence (0001) → ADR-0003 home and storm persistence (0001, 0002); ADR-0006 input and arbiter (0001, 0002)
- ADR-0013 save format v1 (0002, 0003)
- ADR-0004 data catalog and layout bake (0001, 0002, 0003, 0007, 0013)
- ADR-0005 tick order and determinism (0001, 0003, 0004, 0006, 0007, 0013)
- ADR-0015 save write path (0001, 0002, 0003, 0004, 0007, 0013); ADR-0008 physics mode and controller (0001, 0005, 0006, 0007)
- ADR-0014 network amendment (0001, 0003, 0004, 0005, 0008)
- ADR-0009 UI Toolkit HUD (0001, 0002, 0004, 0005, 0006, 0007, 0014); ADR-0011 navigation (0001, 0002, 0004, 0005, 0007, 0008, 0014); ADR-0010 home rendering (0003–0008, 0014; its 0009/0011/0012 edges are the stale ones)
- ADR-0012 run scene presentation (0001, 0004, 0005, 0007, 0008, 0009, 0010, 0014)

### GDD Revision Flags (Architecture → Design Feedback)

The prior run's three flags are resolved:
- Session & Authority R9 now has the report-based frame order and NGO's `PreLateUpdate` apply.
- Session & Authority R8/R4 chunking is synced.
- Home Valley F5's hash is named by ADR-0005 D6 `spotjitter32/1`.

| GDD | Assumption | Reality (from ADR / spike) | Action |
|---|---|---|---|
| visual-feedback-and-lighting.md (row 25, Vertical Slice) | The technical-artist lens and a Content row say "baked lightmaps for the static asteroid"; F3 takes `ambient` from a "light probe sample at the player"; R8 says "URP Volumes, blended by weight from their owners" | ADR-0012 D2: no lightmaps, runtime SH fill (spike R1 PASS). D5: ambient from the rig's fill plus a sun-visibility ray. D3: one run profile written by one director. ADR-0012 lists these four syncs for the GDD's owners | Revise (doc sync) |
| hunter-escalation.md | R3 names no `rise_sample_m`; Interactions name "rise events" that Presentation reads, with no published event | ADR-0011 marks this GDD sync "not yet applied" (it gives no value); ADR-0012 D4 uses `HunterRose{level}`; ADR-0014 D4 has no such event | Revise (doc sync) after the ADR-0014 D4 decision |

The systems index was **not** updated: the caller ruled out GDD and index edits. If the designer agrees, `hunter-escalation.md` takes Status `Needs Revision`. Visual Feedback & Lighting is a Vertical Slice row (Designed); revise it before its stories.

### Engine Compatibility Issues

**Engine Audit Results**
- **Engine:** Unity 6.3 LTS, editor 6000.3.29f1 (installed and pinned), URP 17.3.0, NGO 2.14.0, Input System 1.20.1, AI Navigation 2.0.16, uGUI 2.0.0 (for `EventSystem` only).
- **ADRs with an Engine Compatibility section:** 15 / 15; all name 6000.3.29f1.
- **Spike results:** the new ADRs' results are recorded in the engine reference (the "Verified … 2026-12-01" sections of `modules/ui.md`, `navigation.md` and `rendering.md`), as their Verification rows required.

**Deprecated API references: none in use.** Every hit on a `deprecated-apis.md` name is a prohibition or a fallback:
- `ScriptableRenderPass.Execute`: ADR-0012 forbids it; custom passes use Render Graph `RecordRenderGraph` only.
- `CommandBuffer.DrawMesh` and `OnPreRender`: not used.
- UGUI `Canvas`: ADR-0009 uses UI Toolkit. `com.unity.ugui` supplies only `EventSystem` and `InputSystemUIInputModule`, which are not deprecated.
- Legacy Particle System: VFX Graph is chosen. The Particle System is only a fallback (ADR-0010 Alternative 6, ADR-0012). Advisory: falling back to it would mean using a deprecated system.

**Stale version references:** none new. Two are still open from the prior run:
- `modules/networking.md` does not record NGO 2.14.0 (ADR-0001 Verification 4).
- `modules/input.md` is written against Input System 1.11; the project uses 1.20.1 (Input spike pending).

**Post-cutoff API conflicts: none.** ADR-0010 uses trilight ambient for the home and ADR-0012 uses `AmbientMode.Custom` with `ambientProbe` for the run: two ambient modes on the global `RenderSettings`, in different scenes. This is consistent with the spike (both apply in the same frame with no `DynamicGI` call), but each scene's director must set the mode when its scene activates.

**Unverified engine claims.** These are verification gates, not conflicts:
- ADR-0009: U4–U13 and the root KeyDown/KeyUp swallow (first HUD story).
- ADR-0010: R4's position offset and hand depth; R5–R9; R3's grass, rain and show lines (their first stories).
- ADR-0011: N3–N5, N7, N8, N10, N11.
- ADR-0012: R2–R7. R4 is the joint VFX Graph spike with ADR-0010 R9; `com.unity.visualeffectgraph` is not in the manifest yet.
- Carried from the prior run: ADR-0015 W1–W9 (IL2CPP), ADR-0008 V1–V6, ADR-0014 network spike 1–7, the Input spike (ADR-0006), ADR-0007 V1.

#### Engine Specialist Findings (Unity lens, `references/lens-engine.md`)

**Confirmed** (`modules/rendering.md`, `ui.md`, `navigation.md`):
- No `Find`, `SendMessage` or `GetComponent`-in-`Update` wiring in the new ADRs. Presenters are driven by the mirror's change lists (ADR-0009 D2), and views read `PublishedStateMirror` only.
- No `Resources.Load`.
- New Input System only. Keyboard UI events are kept out of UI Toolkit by `sendNavigationEvents = false` plus a root swallow (U1).
- No `NavMeshAgent` anywhere (ADR-0011 D1). Static queries allocate 0 B in players (N1).
- Pieces are pooled (ADR-0010 D2). The 4,800 display models have no GameObjects and are drawn with `RenderMeshInstanced` (R2: 0.05 ms).
- Custom passes use Render Graph only.
- UI owns no game state (ADR-0009 D2).
- `GraphicsSettings` already has BatchRendererGroup Variants = Keep All (`m_BrgStripping: 2`). The GPU Resident Drawer is still off in `PC_RPAsset` (`m_GPUResidentDrawerMode: 0`), which ADR-0010's Migration Plan switches at the first story.

**Confirmed with a note: measure allocations in players only.** ADR-0011 records that the editor allocates on NavMesh queries (about 1.1 KB per `CalculatePath`), so stories' 0 B checks must run in a development player (`modules/navigation.md` N1). The same applies to ADR-0009's revised 0 B rule (`modules/ui.md` U3).

**Flag (MEDIUM, ADR-0010 D5): home ambient writes during the storm.**
- `ValleyLightState` blends the trilight ambient through the storm approach and the 60 s show (VF&L F1/F6).
- Per `modules/rendering.md`, assigning trilight colours recomputes `ambientProbe`. On every frame where it changes, the GPU Resident Drawer re-uploads every instance's probe: about +0.2 ms main thread per 7.6 k instances, outside the view markers.
- ADR-0012 D2/D8 throttles its run writes for exactly this reason. ADR-0010 has no such rule, and its steady-frame line (≤ 1.0 ms) does not include the cost.
- Recommendation: write the home ambient only when the blended value changes by a displayed step, and add the cost to D9's storm-show line.

**Flag (LOW, ADR-0010 D5 / ADR-0012 D2):** the home's reflection in the dark storm show; this is conflict 2 above. Per `modules/rendering.md`, the default reflection stays the daylight cubemap when there is no skybox.

**Flag (LOW, ADR-0011 D5):** IL2CPP's route graph differs from the editor/Mono graph by one edge (N9). The bake and the CI re-bake must run in the editor only, as D5 says; a CI job that runs the check in an IL2CPP player would fail spuriously.

**Carried from the prior run, unchanged:**
- ADR-0004 D7 uses `SHA256Managed`, which is obsolete in modern .NET (SYSLIB0021). This is `unverified` against the engine reference; the hashing seam already exists.
- `DontDestroyOnLoad` bootstrap roots, now also ADR-0009's `UiRoot`. Deliberate, and limited to bootstrap roots.

### Architecture Document Coverage (`architecture.md`)
- **Coverage holds.**
  - All 24 systems of rows 1–24 appear in the layer map, tier matrix and Module Ownership.
  - No orphaned architecture: the Persistence store, tick driver, bootstrap, and now `UiRoot`/`HudDriver`, are infrastructure.
  - Data Flow 1–5 cover the GDDs' cross-system paths. The rendering and UI data flows live in ADR-0009/0010/0012, where views read the mirror, consistent with Data Flow 1.
- **Stale after acceptance** (doc sync, not a coverage gap):
  - Line 502, "ADR-0009–0012 are Accepted 2026-12-01 (2026-12-01); none is Accepted yet", contradicts itself.
  - The Traceability counts are still the prior run's; they are now 239 / 32 / 1 / 0.
  - QQ-07 (host navigation) and QQ-11 (Terrain vs meshes, VFX Graph) still read "Open", though ADR-0011 D1 and ADR-0010 D4 decide them.
  - The API Boundaries `IWorldQuery` sketch should point to ADR-0011 for the navigation members (ADR-0011 Migration Plan).
  - The `docs/registry/architecture.yaml` updates named by ADR-0011's and ADR-0012's Migration Plans await approval.
- **Minor, carried:** the systems-index Layer column says "Core" for rows 1–3, the three Foundation systems.

---

### Verdict: FAIL

This skill's rule is "FAIL: … or blocking cross-ADR conflicts detected", and a `CYCLE` "must be broken before either can be implemented". There is **one 🔴 declared dependency cycle, ADR-0010 ↔ ADR-0012.** It is a text defect, not a design conflict: ADR-0010's own `Depends On` row says it needs no input from ADR-0012.

Everything else is in good order:
- **0 gaps in every layer** (Foundation 0, Core 0); the prior run's 8 Core gaps are closed.
- One Feature partial.
- No Proposed coverage.
- No deprecated API in use.
- Every ADR is pinned to the installed editor.

With the ADR-0010 row corrected, the verdict would be **CONCERNS**, for: the TR-hunter-007 partial, the four low-severity items, the GDD revision flags, and the MEDIUM ambient-write flag.

### Blocking Issues (must resolve before PASS)
1. **Break the cycle.** Edit ADR-0010's `ADR Dependencies → Depends On` row so that ADR-0009, ADR-0011 and ADR-0012 are not listed as dependencies; move them to Related or Enables (ADR-0010 assumes only ADR-0007's 0.5 ms HUD budget). Owner: designer / technical director. This is an ADR text fix with no Status change. Re-run `bash .claude/scripts/adr-dep-graph.sh` to confirm no `CYCLE`.

To reach PASS after that:

2. Decide the hunter rise event: an ADR-0014 D4 amendment, or an explicit clause allowing additive event kinds. This closes TR-hunter-007.
3. ADR-0010 D5: throttle trilight writes during the storm approach and show, budget the GPU Resident Drawer re-upload, and name the owner of the home's reflection cubemap (conflict 2).
4. Bring ADR-0007's navigation rows in line with ADR-0011's Migration Plan. Clear the stale "Proposed" notes in ADR-0009–0012, and in `architecture.md` fix line 502, QQ-07 and QQ-11.

### Required ADRs
None new. Amendments only:
- ADR-0010: the Depends On row; D5's ambient write rule and the reflection owner.
- ADR-0014 D4: the rise event.
- ADR-0007: ADR-0011's navigation rows.

### Handoff (Phase 9)
Pre-gate checklist (Glob, 2026-12-01):
- ✅ `StarHaul/Assets/Tests/EditMode/`, `StarHaul/Assets/Tests/PlayMode/` (the project's `engine.test_root`)
- ✅ `.github/workflows/tests.yml`
- ✅ `design/accessibility-requirements.md`
- ✅ `design/ux/interaction-patterns.md`

All pre-gate items exist. `/gate-check pre-production` is not recommended until the ADR-0010 dependency row is fixed and this review is re-run, because the gate reads this verdict. Re-run `/architecture-review` after each ADR amendment to confirm that the cycle and the partial are closed.
