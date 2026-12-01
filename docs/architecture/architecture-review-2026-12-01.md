# Architecture Review Report
Date: 2026-12-01
Mode: full
Workflow: full
Engine: Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3.0, C#, Netcode for GameObjects 2.14.0, Windows x64 IL2CPP
GDDs Reviewed: 24 (systems-index rows 1–24, all Approved)
ADRs Reviewed: 11 (0001–0008, 0013–0015; all Accepted)
Verdict: FAIL

Reviewed-Content-Hash: docs/architecture/adr-0001-network-model.md f91bbe1519a13ad9eb956e692237783a5ae43b01
Reviewed-Content-Hash: docs/architecture/adr-0002-persistence.md f276e6e89cd4e9605188010b9ffd0616db017970
Reviewed-Content-Hash: docs/architecture/adr-0003-home-and-storm-persistence.md 393c778437d6b201e79f86e6bca254aba119866a
Reviewed-Content-Hash: docs/architecture/adr-0004-data-catalog-format-and-layout-bake.md 58c72b263ea44b907a1f831bc332aabd780b0b13
Reviewed-Content-Hash: docs/architecture/adr-0005-simulation-tick-order-and-determinism.md f5727591c2ceab61ae26f4ceb6cf2f08c8131e5f
Reviewed-Content-Hash: docs/architecture/adr-0006-input-and-interact-arbiter.md 1b9a863454dc0bb62e560d46ba50d91ba4c955a7
Reviewed-Content-Hash: docs/architecture/adr-0007-reference-machine-and-performance-budgets.md b91e1eb63ad57c9dd46000e91f9ab8ece49c2183
Reviewed-Content-Hash: docs/architecture/adr-0008-physics-mode-and-player-controller.md ba7f8113f2225bbdc3c4f87c54111e99ce9d52e7
Reviewed-Content-Hash: docs/architecture/adr-0013-save-format-v1-amendment.md 8a27e1235eb3c1e042f569c09c923c018fb07caa
Reviewed-Content-Hash: docs/architecture/adr-0014-network-model-amendment-tick-scenes-replication-world-query.md 45921cb49b3756fdaa155b399364002848556103
Reviewed-Content-Hash: docs/architecture/adr-0015-save-write-path-and-serializer.md b090d8492173aa0aa0e4bd324e78700e16291916
Reviewed-Content-Hash: design/gdd/accessibility-and-options.md e935d97a0f7fd73c30748acd8f8a65373ee3ec8d
Reviewed-Content-Hash: design/gdd/asteroid-world.md f10ef4a581f972ee736c9fe11a567bb03334f313
Reviewed-Content-Hash: design/gdd/audio.md 134d7aeba3bf19d9f6ddc301d8d8da6f1694b5de
Reviewed-Content-Hash: design/gdd/building.md 3388a7f7b62502b99d61bb0efaa8f1d760102a12
Reviewed-Content-Hash: design/gdd/crafting.md 0b9343688b55ce2afee99fcbe6d56678e6e35aea
Reviewed-Content-Hash: design/gdd/creature-ai.md faaaa593ced95450cdd7b21e42ec4262d5dbdcc8
Reviewed-Content-Hash: design/gdd/farming.md bcb2d7e9917276a748479e6a402d9ee5a07f9cd9
Reviewed-Content-Hash: design/gdd/first-run-guidance.md 291a4c9f36c7c1da1b58d1c983ccf0792da314e6
Reviewed-Content-Hash: design/gdd/game-concept.md 941328a575ccb8b2a87b92859978df24cdfcc73a
Reviewed-Content-Hash: design/gdd/game-data-and-tuning.md 0d30321738dce108261fed41be9c32e46f6500b2
Reviewed-Content-Hash: design/gdd/gathering.md 545ae2790ce61ea02afb4cc5231f43a3e6a889cc
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-30-r2.md 95052ee930619183ae6be78bea3175e8af98e6cc
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-30-r3.md 36eb7eafa45df0749bd65734d7cf9d58f1f8345a
Reviewed-Content-Hash: design/gdd/gdd-cross-review-2026-11-30.md 408642ebd56e7c0d391e88da3a02a0de10e04a38
Reviewed-Content-Hash: design/gdd/health-and-damage.md 981a4f43a01258d0e2d1923cae8282784e4f9b8e
Reviewed-Content-Hash: design/gdd/home-hud-and-panels.md a60ffcfe99f9f9c11cb84cde38193b2f65629c0c
Reviewed-Content-Hash: design/gdd/home-valley.md 6e20cc1355c3b08bd42c8d378cd2e7da5a1483d9
Reviewed-Content-Hash: design/gdd/hunter-escalation.md 4d3ecc6e5fddeb0c48b26386098723b79e51a1c3
Reviewed-Content-Hash: design/gdd/input.md c7631dc31de301611e77f10b10309c39903480d9
Reviewed-Content-Hash: design/gdd/market-and-trading.md 82288bbaaa6d70f54b76bd7621251e3cd0bf88ba
Reviewed-Content-Hash: design/gdd/melee-combat-and-bosses.md 7531bfd5872f059dcad6cb53bc7700aacecc3b71
Reviewed-Content-Hash: design/gdd/menus-and-settings.md 55b39bffafc65eac45475f8b398826ab71a72c7a
Reviewed-Content-Hash: design/gdd/mining.md b764a075ba47c1fe431b78adf9f5600c88e5c88a
Reviewed-Content-Hash: design/gdd/ore-and-item-economy.md 46fed74f11dcad4a25dbb7e5be95c8ad4c14acef
Reviewed-Content-Hash: design/gdd/oxygen.md 70a0200371f6e58aa5170b07c5723c0b5f38bec8
Reviewed-Content-Hash: design/gdd/pack.md 4a5c232806f886df9897fb14f755a9a040edfc37
Reviewed-Content-Hash: design/gdd/perception.md ea2c66f540a74e3cd71c85ce31c41cf899d3ce61
Reviewed-Content-Hash: design/gdd/player-controller.md a823e550c4743d984cb9f56271596e8a8a44d570
Reviewed-Content-Hash: design/gdd/run-flow.md ac8612cda0f5f4b9623eb31afab4f948a12c06e5
Reviewed-Content-Hash: design/gdd/run-hud.md fc2cd5da52450b623d989133179aa1cdbb7286d0
Reviewed-Content-Hash: design/gdd/save-and-load.md 4c81b6c7215a07ff303d5e99c3bbb07ecd6b8b94
Reviewed-Content-Hash: design/gdd/session-and-authority.md a9226868b5625a797d6fdcfecf578321ea4acd44
Reviewed-Content-Hash: design/gdd/ship-and-destination-map.md 8880fdb1ba7f70805516c49006de1ea13e497580
Reviewed-Content-Hash: design/gdd/stash.md c200cd230ed5555006d7b4394c46087f64a92f74
Reviewed-Content-Hash: design/gdd/stealth-and-guard-ai.md 995fc71dcca990933ad4cb5630dc2d62911b5cdc
Reviewed-Content-Hash: design/gdd/storms.md fe61c5330755ac4a75c18c137549d0cf4b791343
Reviewed-Content-Hash: design/gdd/systems-index.md 1aca6a541916b08a0d87790b8b3f367bf8ebf20b
Reviewed-Content-Hash: design/gdd/tools-and-gear.md 71987fe926d6c3f9750f1d9a5e4d28bbf959c7e3
Reviewed-Content-Hash: design/gdd/visual-feedback-and-lighting.md a8f75e9a3d211f9b6128a3365d7f95784c6361d9
Reviewed-Content-Hash: docs/architecture/tr-registry.yaml cca10ff4e5f7eed10ace00a11a389a29a3e85736
Reviewed-Content-Hash: docs/architecture/architecture.md e4f72bd7750d4ebe0704a33989a6d0804b90dc3f
Reviewed-Content-Hash: docs/engine-reference/unity/PLUGINS.md 8d99063a63269d629be11e9e00e9f460188b689a
Reviewed-Content-Hash: docs/engine-reference/unity/VERSION.md 93e9a6f3b692583add3b871525c920669ab688bb
Reviewed-Content-Hash: docs/engine-reference/unity/breaking-changes.md fb4b916b76b87bf474a4152ce8c64f7c02e7b747
Reviewed-Content-Hash: docs/engine-reference/unity/current-best-practices.md 764d12ee314452d4d814380074ea157d0984ec37
Reviewed-Content-Hash: docs/engine-reference/unity/deprecated-apis.md a8216efd06ba1b7f2ae3bb16ec8b6d3afe902eb8
Reviewed-Content-Hash: docs/engine-reference/unity/modules/animation.md e0601eeba72565d71e1dd2a8bb267eb966d10a5f
Reviewed-Content-Hash: docs/engine-reference/unity/modules/audio.md 56c04c15cb9a356b87a27df5d0fcf67f18db9302
Reviewed-Content-Hash: docs/engine-reference/unity/modules/input.md 1b64a2381167d17c1b796d4d5f93a7e1fcc651e6
Reviewed-Content-Hash: docs/engine-reference/unity/modules/navigation.md 484a867a2fe1acf86b2071f7950b10afaab8ffab
Reviewed-Content-Hash: docs/engine-reference/unity/modules/networking.md ab0ada43362406731784044326eed68fd25aa3b1
Reviewed-Content-Hash: docs/engine-reference/unity/modules/physics.md 191e8d8d502363a99e80670942d251ef819a3976
Reviewed-Content-Hash: docs/engine-reference/unity/modules/rendering.md 292081320361b18c12715f7ed11dae2a38ba5f2d
Reviewed-Content-Hash: docs/engine-reference/unity/modules/ui.md 87de2ff30ce1c8d9499b6bcf084947201852e6ab
Reviewed-Content-Hash: project.yaml 320ca02528eda8c2bbdf3bc565f68402a2f49909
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

Run under the designer's standing approval (autonomous): the recommended option was taken at each ask. Writes: this report, `docs/architecture/requirements-traceability.md`, `docs/architecture/tr-registry.yaml` (272 entries registered; `registry.sh validate`: 0 duplicate, 0 status, 0 layout, 0 path_missing). **No ADR, GDD or systems-index row was edited, and no ADR's Status was changed**; every action below is for the designer or a later `/architecture-decision` / GDD pass.

**Freshness check (Phase 1a):** prior report `architecture-review-2026-11-27.md` (Mode full, Workflow full). Not stood on: 8 ADRs and 23 GDDs `NEW`, ADR-0001/0002/0003, `architecture.md` (`NEW`) and `project.yaml` `CHANGED`. No `UNRESOLVED` glob. `docs/consistency-failures.md` does not exist (not stamped; nothing appended).

**Inputs:** 24 Approved MVP GDDs (systems-index rows 1–24; `design/gdd/` holds 37 `.md` files: rows 25–35, `game-concept.md`, `systems-index.md` and three cross-review reports are context only), `architecture.md` (Appendix A, 272 TRs), 11 ADRs (all with every scanned section: Status, Decision, GDD Requirements Addressed, Engine Compatibility, ADR Dependencies, Performance Implications), spike evidence `spikes/2026-11-30-engine-spikes.md`, `docs/engine-reference/unity/` (VERSION, breaking-changes, deprecated-apis, current-best-practices, modules/networking, input, physics, navigation). Requirements are Appendix A's baseline, delta-checked against the GDD changes since `architecture.md` v1 (`6fb8e8a..HEAD`, 206 added lines across 20 GDDs): no new requirement; five TR texts registered at the GDDs' current wording (see the traceability index).

### Traceability Summary
Total requirements: 272
- ✅ Covered (Accepted ADR): 187
- ➖ No ADR needed (rule fully specified by its GDD): 32
- 🟡 Covered (Proposed): 0 — all 11 ADRs are Accepted
- ⚠️ Partial: 21
- ❌ Gaps: 32

| Layer | Total | ✅ | ➖ | ⚠️ | ❌ |
|---|---|---|---|---|---|
| Foundation (Game Data & Tuning, Session & Authority, Input) | 43 | 41 | 0 | 2 | 0 |
| Core | 91 | 67 | 12 | 4 | 8 |
| Feature | 118 | 77 | 19 | 11 | 11 |
| Presentation | 20 | 2 | 1 | 4 | 13 |

Full per-TR matrix: `docs/architecture/requirements-traceability.md`.

### Coverage Gaps (no ADR exists)

All 32 gaps fall to the four ADRs `architecture.md` already schedules "before the relevant system is built" (ADR-0009–0012). None is in Foundation.

**Foundation — 0 gaps, 2 partial**
- ⚠️ TR-session-010 (NavMesh path/sample queries; agent never moves): `IWorldQuery` nav members' shape fixed by ADR-0014 D8; implementation is ADR-0011's. Domain Navigation, Engine Risk MEDIUM.
- ⚠️ TR-input-002 (UI actions via the UI module in Panel/Run Pack/Menu): ADR-0006 D3 covers the map; Navigate repeat and UI-module routing are left to ADR-0009. Domain Input/UI, Engine Risk HIGH.

**Core — 8 gaps (blocking under this skill's FAIL rule)**
- ❌ TR-asteroid-002 route graph with baked walk distance; ❌ TR-asteroid-003 NavMesh baked per creature body, safe ground non-walkable; ❌ TR-asteroid-006 recovery-point choice from walk distance. Suggested: `/architecture-decision asteroid-navigation-and-host-world-queries` (ADR-0011). Navigation, MEDIUM.
- ❌ TR-valley-011 live menu view camera; ❌ TR-valley-013 no day/night, storm look, terrain vs meshes; ❌ TR-player-011 first-person camera, FOV, hands layer; ❌ TR-pack-008 glow fraction. Suggested: ADR-0010 home rendering and URP feature set. Rendering, HIGH.
- ❌ TR-pack-010 pack states and panel modality. Suggested: ADR-0009 UI Toolkit HUD framework. UI, HIGH.
- Partial: TR-economy-011 (zero-alloc 10,000 ops: not in ADR-0007's budget table), TR-valley-007 (regrow jitter hash, see GDD Revision Flags), TR-asteroid-008 (ADR-0012 half), TR-health-006 (strings/UI half, ADR-0009).

**Feature — 11 gaps, 11 partial**
- ADR-0009 (UI): TR-gathering-012, TR-stash-005, TR-stash-008, TR-stash-012, TR-crafting-008, TR-storms-009, TR-runflow-008.
- ADR-0010 (rendering): TR-building-014, TR-building-015, TR-stash-006.
- ADR-0012 (run presentation): TR-hunter-007.
- Partial: ADR-0011 half of TR-creature-003/004/009, TR-runflow-010, TR-hunter-003; ADR-0010 half of TR-stash-007, TR-storms-012; ADR-0009 half of TR-oxygen-005; budgets missing from ADR-0007's table: TR-tools-012, TR-mining-008, TR-oxygen-007.

**Presentation — 13 gaps, 4 partial**
- ADR-0009: TR-homehud-001, 005, 006, 007, 008, 011, 012, 013; TR-runhud-002, 003, 004, 006. ADR-0012: TR-runhud-005.
- Partial: TR-homehud-002, 003, 010; TR-runhud-001.

### Cross-ADR Conflicts

**No blocking conflict (no 🔴).** Amendment pairs (0001↔0014, 0002↔0015, 0003↔0013) each list the clauses they replace and the base ADRs carry an "Amended by" banner; ownership checks (`IWorldQuery` → ADR-0014 only; `InteractBlock` → ADR-0006, referenced by ADR-0008's mask table; snapshot pooling → ADR-0013/0015; preferences store vs save → ADR-0002/0006) are consistent. Three low-severity text inconsistencies, none changes a decision:

1. **ADR-0007 vs ADR-0005 (Performance/State, low).** ADR-0007's tick-budget heading calls `tick_rate_hz` "provisional"; ADR-0005 D5 fixed it at 30 Hz with the tick source. Resolution: drop "provisional" in ADR-0007 at its next amendment.
2. **ADR-0007 internal budget split (Performance, low).** Storm show 1% low ≤ 16.7 ms vs the 16.6 ms frame budget everywhere else (ADR-0007 already names the Storms owner to align it). Still open.
3. **ADR-0001 vs ADR-0014 (Integration, superseded).** ADR-0001's Engine Compatibility still describes NGO 3.2.1 docs and "no Unity project exists yet"; ADR-0014 re-verified on the installed 2.14.0 and governs. Resolution: none needed beyond reading ADR-0014 first; optionally note it in ADR-0001's banner.

### ADR Dependency Order (`bash .claude/scripts/adr-dep-graph.sh`)

`ADRS: 11`, 33 edges. **No `CYCLE`, no `BLOCKED_BY_CYCLE`, no `NO_DEPS_SECTION`, no `UNFILLED_DEPS` line** — every ADR declares its dependencies, so the clean graph is real. No edge points at a Proposed or missing ADR (ADR-0009–0012 appear only under "Enables", not "Depends On").

`ORDER: adr-0001, adr-0007, adr-0002, adr-0003, adr-0006, adr-0013, adr-0004, adr-0005, adr-0015, adr-0008, adr-0014`

- Foundation (no dependencies): ADR-0001 network model; ADR-0007 reference machine and budgets
- ADR-0002 persistence (0001) → ADR-0003 home and storm persistence (0001, 0002); ADR-0006 input and arbiter (0001, 0002)
- ADR-0013 save format v1 (0002, 0003)
- ADR-0004 data catalog and layout bake (0001, 0002, 0003, 0007, 0013)
- ADR-0005 tick order and determinism (0001, 0003, 0004, 0006, 0007, 0013)
- ADR-0015 save write path and serializer (0001, 0002, 0003, 0004, 0007, 0013); ADR-0008 physics mode and controller (0001, 0005, 0006, 0007)
- ADR-0014 network amendment (0001, 0003, 0004, 0005, 0008)

### GDD Revision Flags (Architecture → Design Feedback)

| GDD | Assumption | Reality (from ADR / spike) | Action |
|---|---|---|---|
| session-and-authority.md | R9 frame order on every peer: "network receive → NetworkTransform applies received state → frame `SyncTransforms` → `Move` → tick" | Spike S1-bis (source read, NGO 2.14.0): NetworkTransform's per-frame apply runs in `PreLateUpdate`, **after** the `StarHaulFrame` entry; ADR-0014 D2 makes NetworkTransform display-only (host reads the owner report); ADR-0005 defers the co-op order to ADR-0014 Verification 7 | Revise R9 (solo unaffected: the host owns its player) |
| session-and-authority.md | R8 and R4 text: full-state chunking "is for the ADR-0001 amendment"; OQ1's question still worded as open | ADR-0014 D4 decides chunking (`full_state_chunk_bytes`); OQ1 decided by ADR-0005/0014 (R6/R9 already synced) | Revise (doc sync) |
| home-valley.md | F5: regrow jitter `u(s)` = 32-bit FNV-1a of the spot id, then murmur3 `fmix32` | ADR-0005 D6 declares FNV-1a 64 "the one hash of string ids" and `hash64/1` the one integer hash; a new primitive is added only by amending D6 | Designer choice: amend ADR-0005 D6 to name the 32-bit pair, or revise F5 to use `Fnv1a64`/`Mix64` |

The systems index was **not** updated (the caller ruled out GDD/index edits); if the designer agrees, `session-and-authority.md` and `home-valley.md` take Status `Needs Revision`.

### Engine Compatibility Issues

**Engine Audit Results** — Engine: Unity 6.3 LTS, editor 6000.3.29f1 (installed and pinned), URP 17.3.0, NGO 2.14.0, Input System 1.20.1, AI Navigation 2.0.16. ADRs with Engine Compatibility section: 11 / 11; all name 6000.3.29f1.

Deprecated API references: **none in use.** Every hit on `deprecated-apis.md` names is a prohibition: `[ServerRpc]`/`[ClientRpc]` (ADR-0001, ADR-0014 "must never"), `Rigidbody.velocity` (ADR-0008 "not used"), `SendMessage` (ADR-0006 rejected alternative); `Physics.autoSyncTransforms`, obsolete in 6.3 per spike S2, is banned by ADR-0008.

Stale version references:
- ADR-0001 Post-Cutoff APIs: NGO 3.2.1 manual, "resolved version NOT ASSESSED" — installed is 2.14.0 (re-verified in ADR-0014/0005).
- ADR-0004 Engine row: "Netcode for GameObjects (not yet in the manifest)" — it is (2.14.0); `architecture.md` Document Status says the same.
- Engine reference `modules/networking.md` shows only `[ServerRpc]`/`[ClientRpc]` samples and does not record NGO 2.14.0 — ADR-0001 Verification 4 requires that before the control manifest mandates any NGO API. Open.
- Engine reference `modules/input.md` is written against Input System 1.11; the project resolves 1.20.1 (ADR-0006 records this; Input spike pending).

Post-cutoff API conflicts: none. ADR-0005, 0008, 0014 and 0015 agree on the PlayerLoop entry, `SimulationMode.Script`, `[Rpc(SendTo.…)]`, `SinglePlayerTransport` and `wantsToQuit` as recorded in the spike.

Unverified engine claims (verification gates, not conflicts): IL2CPP `wantsToQuit` and the .NET file/thread calls (ADR-0015 W1–W9; S4 ran on Mono only); controller spike items incl. IL2CPP (ADR-0008 V1–V6); network spike 1–7 (ADR-0014); Input spike (ADR-0006); `ProfilerRecorder`/`FrameTimingManager` on IL2CPP (ADR-0007 V1); V6 Build Profile sub-item (ADR-0004).

#### Engine Specialist Findings (Unity lens, `references/lens-engine.md`)
- **Confirmed:** no `Find`/`FindObjectOfType`/`SendMessage` wiring (ADR-0006 rejects callbacks; ADR-0014 resolves hits through a collider→id map, "never by `GetComponent`"); no `Resources.Load` or Addressables on the catalog path (ADR-0004, direct references per `plugins/addressables.md`); new Input System only (ADR-0006); init order is one pipeline object with slots, not script execution order (ADR-0005); no per-entity MonoBehaviour logic — rules are plain C# in engine-free assemblies (ADR-0004 D4).
- **Accepted with a note:** `DontDestroyOnLoad` bootstrap roots (ADR-0004 D2, ADR-0014 D5) — the lens's "DDOL as the scene pattern" anti-pattern, but deliberate, limited to the bootstrap scene's roots and verified by S3/V2; teardown with domain reload off relies on ADR-0005's remove-then-insert and the `SubsystemRegistration` resets.
- **Flag (advisory, `unverified`):** ADR-0004 D7 mandates `new SHA256Managed()`. It passes V10 under IL2CPP `Minimal`, but the class is obsolete in modern .NET (SYSLIB0021) — not stated by the engine reference; it matters only if Unity's announced CoreCLR move lands within the project's life. The `IHash256` seam already allows the hand-written fallback.
- **Flag:** URP is a HIGH-risk domain (`architecture.md`) with no rendering ADR: 4,800 instanced stash models and 2,000 home pieces at p95 ≤ 16.6 ms (TR-stash-007) rest on ADR-0010, unwritten. GPU Resident Drawer / instancing choice is unassessed.
- **Flag:** S&A R9's NetworkTransform order (GDD Revision Flags above) is engine behaviour the GDD assumes and NGO 2.14.0 does not have by default.

### Architecture Document Coverage (`architecture.md`)
- All 24 systems of rows 1–24 appear in the layer map, tier matrix and Module Ownership. No orphaned architecture: the Persistence store, tick driver and bootstrap are infrastructure explicitly marked "no GDD". Data Flow 1–5 cover the GDDs' cross-system paths.
- **Stale after acceptance (doc sync, not a coverage gap):** Document Status (NGO "not yet in manifest"; ADRs Referenced list); ADR Audit table (ADR-0013 "Proposed", rows "awaiting the designer"); Traceability coverage counts (71/35/134/32 — now 187/0/32 gaps/32, see index); API Boundaries `IWorldQuery` sketch (superseded by ADR-0014 D8, which says so); Assemblies table (`StarHaul.Simulation` only; ADR-0004 D4 adds engine-free `StarHaul.Core`); Open Questions QQ-01–QQ-08 "awaiting acceptance"; Appendix A header "0 registered, 272 provisional" (now registered).
- Minor: systems-index row 1–3 Layer column says "Core" for Game Data & Tuning, Session & Authority and Input while its own later table and `architecture.md` say Foundation.

---

### Verdict: FAIL

Per this skill's rule ("FAIL: critical gaps — Foundation/Core layer requirements uncovered"): **8 Core-layer TRs have no ADR** (asteroid navigation ×3, Core-system camera/rendering ×4, Pack panel ×1). Everything else is in good order: Foundation fully decided (0 gaps), no cross-ADR conflict, no dependency cycle, no Proposed coverage, no deprecated API in use, every ADR pinned to the installed editor. The FAIL is a sequencing finding: `architecture.md` deliberately schedules ADR-0009–0012 "before the relevant system is built", and the verdict is advisory.

### Blocking Issues (must resolve before PASS)
1. Core gaps TR-asteroid-002/003/006 → ADR-0011 (before the first Creature AI / Asteroid story, Milestone B).
2. Core gaps TR-valley-011/013, TR-player-011, TR-pack-008 → ADR-0010 (before the first home view / camera story).
3. Core gap TR-pack-010 → ADR-0009 (before the first HUD/panel story, Milestone A).
   Alternative for the designer: record an explicit deferral of these Core rows to their scheduled ADRs, so a later gate reads them as planned rather than missing.

### Required ADRs (most foundational first)
1. **ADR-0009 UI Toolkit HUD framework** — 20 gaps + 7 partials (incl. Core TR-pack-010, Foundation-partial TR-input-002); needed in Milestone A.
2. **ADR-0010 Home rendering, piece views, stash instancing, URP feature set** — 7 gaps + 2 partials (4 Core gaps).
3. **ADR-0011 Asteroid navigation and host world queries** (implements ADR-0014 D8's nav members) — 3 gaps + 6 partials (incl. Foundation-partial TR-session-010).
4. **ADR-0012 Run scene presentation** — 2 gaps + 1 partial.
5. Amend **ADR-0007**: add budgets for TR-economy-011, TR-tools-012, TR-mining-008, TR-oxygen-007; drop "provisional" on `tick_rate_hz`; align the storm 1% low figure.
6. Amend **ADR-0005 D6** or revise Home Valley F5 (regrow-jitter hash).

### Handoff (Phase 9)
Pre-gate checklist (Glob, 2026-12-01):
- ❌ `StarHaul/Assets/Tests/EditMode/`, `StarHaul/Assets/Tests/PlayMode/` — run `/test-setup`
- ❌ `.github/workflows/tests.yml` — run `/test-setup`
- ❌ `design/accessibility-requirements.md` — run `/ux-design`
- ❌ `design/ux/interaction-patterns.md` — run `/ux-design`

These are required before `/gate-check`; it is not offered while any is ❌. Next steps: write ADR-0009 first (largest gap set, Milestone A), then ADR-0010 and ADR-0011; `/test-setup`; `/ux-design`.

Re-run `/architecture-review` after each new ADR is written to verify coverage improves.
