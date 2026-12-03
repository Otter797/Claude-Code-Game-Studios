## Gate Check: Technical Setup → Pre-Production

**Date**: 2026-12-03
**Checked by**: gate-check skill
**Game**: Star Haul. Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3, C#
**Config (resolve_config)**: review_mode full, workflow full, qa.level full, team.size studio (all from `modes.rigor: full`); testing.strict unset (Logic and Integration default to BLOCKING); performance.enforce warn (default); system_overrides none; project.stage Technical Setup.
**Tier reduction applied**: none (`full` baseline). Panel: 4 of 4.

`docs/consistency-failures.md` does not exist, so there was no Architecture or Engine pattern to carry.

### Required Artifacts: 13/13 present

- [x] Engine chosen. `CLAUDE.md` Technology Stack reads Unity 6.3 LTS. `project.yaml` sets engine Unity 6.3 LTS, rendering URP.
- [x] `project.yaml` sets engine, naming and performance (60 fps, 16.6 ms).
- [x] Art bible `design/art/art-bible.md` has all 9 sections (§1–4 required). Status is Draft. AD-ART-BIBLE was last revised 2026-11-27.
- [x] 15 ADRs (`adr-0001` to `adr-0015`), all Accepted. They cover Foundation: scene and session (0001, 0014), events and tick (0005), save/load (0002, 0003, 0013, 0015), data (0004).
- [x] Engine reference: `docs/engine-reference/unity/` (VERSION, breaking-changes, deprecated-apis, current-best-practices, modules/).
- [x] Test framework: `StarHaul/Assets/Tests/EditMode/` and `PlayMode/`, each with an asmdef (`engine.test_root`).
- [x] CI workflow: `.github/workflows/tests.yml` (game-ci/unity-test-runner@v4, EditMode and PlayMode).
- [x] Example tests: `TestFrameworkTests.cs`, `PlayModeFrameworkTests.cs`.
- [x] `docs/architecture/architecture.md`
- [x] `docs/architecture/requirements-traceability.md`
- [x] `/architecture-review` has been run. `architecture-review-2026-12-03.md` reports Mode: full and verdict PASS.
- [x] `design/accessibility-requirements.md`, tier committed: Standard plus seven Comprehensive features, decided by the designer 2026-12-01.
- [x] `design/ux/interaction-patterns.md`: 42 patterns, all Draft.

`artifact-check.sh --phase technical-setup` reported NO_CHECK 0. Six of its seven steps were PRESENT. The seventh, **control-manifest, was ABSENT**: the workflow catalog lists it under Technical Setup. This gate file does not require it and schedules `/create-control-manifest` as Pre-Production step 1, so it is recorded as a concern, not a blocker.

### Quality Checks: 14/14 passing (with carried advisories)

- [x] ADRs cover the core systems: rendering (0010, 0012), input (0006), state and tick (0005), UI (0009), physics (0008), navigation (0011).
- [x] Naming conventions and performance budgets are set. Caveats: `naming.constants` is marked UNVERIFIED, and `draw_call_limit` and `memory_ceiling_mb` are unset.
- [x] The accessibility tier is defined.
- [x] At least one screen UX spec is started: `design/ux/hud.md` (Run HUD, Status In Review, no `/ux-review` yet).
- [x] All 15 ADRs have `## Engine Compatibility`, and each pins 6000.3.29f1.
- [x] All 15 ADRs have `## GDD Requirements Addressed`.
- [x] No ADR uses an API listed in `deprecated-apis.md`, per the review's engine audit. Carried advisory: ADR-0004 D7 uses `SHA256Managed`, which is obsolete in .NET but not in the reference list.
- [x] HIGH-risk domains are addressed. `architecture.md` "Engine Knowledge Gap Summary" covers Networking, Core/scripting runtime, UI and Rendering (URP). Render and UI-nav spikes ran on 2026-12-01.
- [x] The traceability matrix has 0 Foundation gaps (43/43). Across all layers: 272 TRs, 0 gaps, 0 partials.
- [x] ADRs that touch post-cutoff APIs carry Knowledge Risk: HIGH, or MEDIUM for 0006 Input and 0011 Navigation.
- [x] The engine audit found no deprecated API in use (review 2026-12-03, full).
- [x] Every ADR names the same engine version. The Unity 6.4 mention in ADR-0006 is a forward-compatibility note on `EntityId`, not a stale reference.
- [x] ADR dependency check: `adr-dep-graph.sh` found 15 ADRs and 62 edges. No CYCLE, no BLOCKED_BY_CYCLE, no NO_DEPS_SECTION, no UNFILLED_DEPS.
- [x] Tests. The headless run on 2026-12-01 passed EditMode 5/5 and PlayMode 1/1 (`test-results/editmode.xml` and `playmode.xml`, gitignored). No commit has touched `StarHaul/` since then (last commit 95aa821, 2026-12-01 16:23). This gate did not re-run them, because its tool permissions do not include the Unity runner.

Review freshness: since the review took its content hashes, two files changed. ADR-0007 and ADR-0008 were both edited in commit 3a14e50, and the edits are exactly the review's own fixes: A1 (a blank line removed) and the ADR-0008 line-249 status text. No decision changed.

### Blockers

None.

### Concerns (the stage advances only if the designer explicitly accepts these)

1. **Nav budget arithmetic (review A3) is still open.** ADR-0011 D4 and ADR-0007 allow 6 × 0.05 + 26 × 0.01 = 0.56 ms against Creature AI's 0.5 ms p95. Fix: in both ADRs, lower the `SampleNav` ceiling to ≤ 0.005 ms or state the split as a total, before `/create-control-manifest` copies the budgets.
2. **Architecture docs are stale.** The `architecture.md` ADR Audit still says 11 ADRs / 33 edges, still says networking.md lacks NGO 2.14.0, and still says the input reference was written against Input System 1.11. Also open: review A2, the rest of A4 (ADR-0012 lines 354 and 383, ADR-0011 D4 "on acceptance", `hud.md` line 619 R5 → R3), and the Hunter Escalation `rise_sample_m` knob. Fix: resync them, then re-run `/architecture-review`.
3. **No control manifest yet.** The workflow catalog lists it under Technical Setup. Fix: run `/create-control-manifest` as the first Pre-Production step, after concerns 1 and 2.
4. **CI has never run on GitHub.** `tests.yml` needs the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` secrets, and no workflow run exists. Fix: the designer adds the secrets and confirms one green run.
5. **Nothing is measured yet.** Every ADR-0007 budget is unmeasured. `draw_call_limit` and `memory_ceiling_mb` are unset. Engine verification spikes are open: ADR-0008 V1–V6, ADR-0015 W1–W9, ADR-0014 net 1–7, the ADR-0006 Input spike, and ADR-0007 V1. Fix: schedule them as the first Pre-Production spike stories, and set the limits or record a deferral.
6. **Art sign-off and UX review are pending.** AD-ART-BIBLE has not been re-run since 2026-11-27, and §6–7 changed after it. Art bible Status is Draft. The art bible's §8 asset budgets are unmeasured. The colourblind pairs are untested. `hud.md` has not been through `/ux-review`. All 42 interaction patterns are Draft. The home-layout spec (Pillar 5) is unwritten. Fix: re-run AD-ART-BIBLE, then `/ux-review hud`, then `/ux-design` for the home layout.
7. **Schedule.** Milestone A has not been sized with `/estimate`, and systems 25–28 (Vertical Slice) fall outside every estimate. The vertical slice is not defined against the valley-first milestone order: Milestone A has no run. Fix: run `/estimate` on Milestone A, and have the designer decide whether the slice includes a run, before scoping `/vertical-slice`.
8. **Working tree.** `StarHaul/ProjectSettings/EditorBuildSettings.asset` and `ShaderGraphSettings.asset` are modified, and `DefaultNetworkPrefabs.asset` is untracked. These are probably spike leftovers; the spike code in `Assets/Spikes/` is throwaway by design. Fix: the designer reverts or deliberately commits them before the first code-root story.

### Prior accepted risks (2026-11-30) status

| # | Status |
|---|---|
| 4 | **Closed.** ADR-0005, ADR-0013, ADR-0015, ADR-0007 and ADR-0006 cover it. |
| 5 | **Partly closed.** URP features were verified by the 2026-12-01 render spikes. Budgets, colourblind pairs and AD-ART-BIBLE remain open. |
| 3 | **Still open** (concern 7). |
| 1, 2 | Not re-examined by this gate; still open as accepted. |

### Director Panel Assessment

Panel: 4 of 4 (`workflow: full`). All four ran in parallel.

**Creative Director (CD-PHASE-GATE): READY.**
- The pillars carry through to the HUD spec. The haul value is the largest text (Pillar 1), hit chevrons point to their source (Pillar 2), and magenta means threat only.
- UX coverage is thin: `hud.md` has not been through `/ux-review`, and nine screen specs, including the home layout, are unwritten.
- The Hunter Escalation knob is only half resolved.
- Before the first epics: re-run AD-ART-BIBLE, run `/ux-review hud`, and write the home-layout spec.

**Technical Director (TD-PHASE-GATE): CONCERNS.**
- The architecture is sound: 15 Accepted ADRs, 272/272 TRs covered, no cycle, the version pinned everywhere, and the HIGH-risk domains spiked.
- Open: the A3 nav arithmetic, the stale `architecture.md` audit, the Foundation/Core verification spikes, unmeasured budgets with unset draw-call and memory limits, working-tree leftovers, CI never run, and the UNVERIFIED constants naming rule.
- No blockers.

**Producer (PR-PHASE-GATE): CONCERNS.**
- Accepted risk 4 is closed.
- Accepted risk 3 is the main schedule risk: Milestone A is unsized, and systems 25–28 are outside every estimate.
- The vertical slice is undefined against the valley-first order.
- Accepted risk 5 is partly closed.
- CI, `/ux-review hud` and the manifest are carried.
- No blockers.

**Art Director (AD-PHASE-GATE): CONCERNS.**
- The URP features are verified (GRD, instancing, the 2,000-piece proxy at p95 4.25 ms, SSAO, runtime ambient changes).
- Still untested: grass, rain and storm VFX, and Terrain Lit mask maps.
- §8 budgets are unmeasured. The colourblind check has an owner but is not started. AD-ART-BIBLE has not been re-run.
- No blockers. All three art items are needed before the first asset spec, not to enter the phase.

### Recommendations (priority order)

1. Fix A3 and resync `architecture.md` and the A2/A4 text, then re-run `/architecture-review`.
2. Run `/create-control-manifest`.
3. Add the CI secrets and confirm one green GitHub run.
4. Run `/estimate` on Milestone A, and decide the vertical slice's scope (does it include a run?).
5. Schedule the ADR verification spikes (0006, 0007 V1, 0008, 0014, 0015) as the first stories.
6. Re-run AD-ART-BIBLE, then `/ux-review hud`, then `/ux-design` for the home layout.
7. Clean up the working tree: the ProjectSettings changes and `DefaultNetworkPrefabs.asset`.

### Verdict: CONCERNS

All 13 required artifacts are present and all 14 quality checks pass. No blocker was found and no director returned NOT READY. Three directors returned CONCERNS. Nothing is NOT ASSESSED, so the designer may advance by explicitly accepting concerns 1–8.

**Stage not written.** `project.yaml` and `production/stage.txt` still read Technical Setup. Nothing was accepted on the designer's behalf. The write via `set-stage.sh "Pre-Production"` waits on the designer's explicit acceptance of the listed risks, which will then be recorded below as `### Accepted Risks`.

Chain-of-Verification: 5 questions checked, verdict unchanged.
- [TOOL ACTION] Is A3 real? Re-read ADR-0007 line 100 (Creature logic p95 < 0.5 ms) against the nav row. 0.56 ms > 0.5 ms is confirmed. It is a budget-text error with spike numbers far under it, so it is not a blocker.
- [TOOL ACTION] Is the art bible's sign-off stale? Re-read `art-bible.md` lines 3–6: Status Draft, AD-ART-BIBLE revised 2026-11-27, and §7 updated 2026-12-01. Confirmed, and kept as a concern because the gate requires only §1–4.
- [TOOL ACTION] Is the review stale? Re-hashed every Reviewed-Content-Hash file. Only ADR-0007 and ADR-0008 differ, and those diffs are the review's own text fixes.
- Did I soften a FAIL? The control manifest is not in this gate's checklist, and the gate file schedules it in Pre-Production. CI never running is not a required check here, since the workflow file exists. No.
- Do the concerns together block? They cluster into doc resync, measurement and review work that Pre-Production exists to do. No single one prevents a vertical slice.
