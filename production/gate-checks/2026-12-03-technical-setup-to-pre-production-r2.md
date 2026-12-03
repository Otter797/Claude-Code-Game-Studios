## Gate Check: Technical Setup → Pre-Production (r2)

**Date**: 2026-12-03
**Checked by**: gate-check skill
**Game**: Star Haul. Unity 6.3 LTS (editor 6000.3.29f1), URP 17.3, C#
**Config (resolve_config)**: review_mode full, workflow full, qa.level full, team.size studio (all from `modes.rigor: full`); testing.strict unset (Logic and Integration default to BLOCKING); performance.enforce warn (default); system_overrides none; project.stage Technical Setup.
**Tier reduction applied**: none (`full` baseline). Panel: 4 of 4.
**Previous gate**: `2026-12-03-technical-setup-to-pre-production.md` (CONCERNS, 8 concerns). This re-run follows commit `9dbbaba` (fixes for concerns 1 and 2) and `architecture-review-2026-12-03-r2.md`.

`docs/consistency-failures.md` does not exist, so there was no Architecture or Engine pattern to carry.

### Required Artifacts: 13/13 present

- [x] Engine chosen: `CLAUDE.md` Technology Stack and `project.yaml` read Unity 6.3 LTS, URP.
- [x] `project.yaml` sets engine, naming and performance (60 fps, 16.6 ms).
- [x] Art bible `design/art/art-bible.md`: all 9 sections (§1–4 required), Status Draft, AD-ART-BIBLE last revised 2026-11-27.
- [x] 15 ADRs (`adr-0001` to `adr-0015`), all Accepted, covering Foundation: scene and session (0001, 0014), events and tick (0005), save/load (0002, 0003, 0013, 0015), data (0004).
- [x] Engine reference: `docs/engine-reference/unity/`.
- [x] Test root: `StarHaul/Assets/Tests/EditMode/` and `PlayMode/`, each with an asmdef.
- [x] CI workflow: `.github/workflows/tests.yml`.
- [x] Example tests: `TestFrameworkTests.cs`, `PlayModeFrameworkTests.cs`.
- [x] `docs/architecture/architecture.md`
- [x] `docs/architecture/requirements-traceability.md` (updated by the r2 review)
- [x] `/architecture-review` has been run: `architecture-review-2026-12-03-r2.md`, Mode full, verdict PASS.
- [x] `design/accessibility-requirements.md`, tier committed (Standard plus seven Comprehensive features).
- [x] `design/ux/interaction-patterns.md` (42 patterns, Draft).

`artifact-check.sh --phase technical-setup`: NO_CHECK 0; six steps PRESENT; **control-manifest ABSENT**. The workflow catalog lists it under Technical Setup, but this gate file does not require it and schedules `/create-control-manifest` as Pre-Production step 1. It stays a concern, not a blocker.

### Quality Checks: 14/14 passing (with carried advisories)

- [x] ADRs cover the core systems: rendering (0010, 0012), input (0006), state and tick (0005), UI (0009), physics (0008), navigation (0011).
- [x] Naming conventions and performance budgets are set. Caveats: `naming.constants` is marked UNVERIFIED (`project.yaml` line 62), and `draw_call_limit` and `memory_ceiling_mb` are unset (line 53).
- [x] The accessibility tier is defined.
- [x] At least one screen UX spec is started: `design/ux/hud.md` (In Review, no `/ux-review` yet).
- [x] All 15 ADRs have `## Engine Compatibility`, each pinning 6000.3.29f1.
- [x] All 15 ADRs have `## GDD Requirements Addressed`.
- [x] No ADR uses an API in `deprecated-apis.md` (r2 engine audit). Carried advisory: ADR-0004 D7's `SHA256Managed`.
- [x] HIGH-risk domains (Networking, Core/scripting runtime, UI, Rendering URP) are addressed in `architecture.md` and spiked 2026-12-01.
- [x] Traceability: 0 Foundation gaps (43/43). All layers: 272 TRs, 240 covered, 32 no ADR needed, 0 gaps, 0 partials.
- [x] Post-cutoff ADRs carry Knowledge Risk HIGH, or MEDIUM for 0006 Input and 0011 Navigation.
- [x] The engine audit found no deprecated API in use (r2 review, full).
- [x] Every ADR names the same engine version.
- [x] ADR dependency check: `adr-dep-graph.sh` found 15 ADRs and 62 edges, with no CYCLE, BLOCKED_BY_CYCLE, NO_DEPS_SECTION or UNFILLED_DEPS.
- [x] Tests: headless run on 2026-12-01 passed EditMode 5/5 and PlayMode 1/1. No commit has touched `StarHaul/` since then (95aa821, 2026-12-01). This gate did not re-run them because its tools do not include the Unity runner.

Review freshness: `architecture-review-2026-12-03-r2.md` took its receipts after this session's registry and index writes. A re-check shows every input UNCHANGED.

### Previous concerns: status

| # | Concern (2026-12-03) | Status |
|---|---|---|
| 1 | Nav budget arithmetic, 0.56 ms > 0.5 ms | **Closed.** ADR-0007 and ADR-0011 D4 set grounding `SampleNav` to ≤ 0.005 ms, so 6 × 0.05 + 26 × 0.005 = 0.43 ms. The r2 review and TD confirmed this. |
| 2 | Stale architecture docs, A2/A4, `rise_sample_m`, ranges | **Closed**, with small text leftovers: ADR-0011 line 306 still says "not yet applied" (B1), and four "(planned)" labels remain (B2). Both are folded into concern 1 below. |
| 3 | No control manifest | Open (concern 2) |
| 4 | CI never run on GitHub | Open (concern 3). This gate could not check: `gh` is not available. |
| 5 | Nothing measured | Open (concern 4) |
| 6 | Art sign-off and UX review pending | Open (concern 5) |
| 7 | Schedule | Open (concern 6) |
| 8 | Working tree | **Partly closed.** The two ProjectSettings files were restored (line endings only). The untracked spike files remain (concern 7). |

### Blockers

None.

### Concerns (the stage advances only if the designer explicitly accepts these)

1. **Small architecture leftovers.** None of these changes a decision:
   - ADR-0011 line 306 still says the `rise_sample_m` sync is "not yet applied" (B1).
   - The "(planned)" labels in ADR-0008, ADR-0013 and ADR-0014 point at ADRs that are now Accepted (B2).
   - ADR-0011 D4 does not say whether roam-point samples count inside the 0.43 ms. Counted inside, state logic keeps only about 0.045 ms (B3).
   - `architecture.md` Appendix A still has the old TR-hunter-003 text.
   - `docs/registry/architecture.yaml` lacks the ADR-0011/0012 Migration Plan entries. `/architecture-decision` writes these.
2. **No control manifest yet.** Fix: run `/create-control-manifest` as the first Pre-Production step.
3. **CI has never run on GitHub.** Fix: the designer adds the Unity secrets and confirms one green run before the first Logic story closes.
4. **Nothing is measured yet.**
   - Every ADR-0007 budget is unmeasured.
   - `draw_call_limit` and `memory_ceiling_mb` are unset, and `naming.constants` is UNVERIFIED.
   - These verification spikes are still open: ADR-0008 V1–V6, ADR-0015 W1–W9, ADR-0014 net 1–7, the ADR-0006 Input spike, and ADR-0007 V1.
   - Two new LOW engine flags are open: `SamplePosition` at `rise_sample_m` 2 m, and a live `hands_fov_vertical_deg` change.
   - Fix: schedule these as the first spike stories.
5. **Art sign-off and UX review are pending.**
   - AD-ART-BIBLE has not been re-run since 2026-11-27 (Status Draft, §6–7 changed since).
   - The colourblind pairs are untested, and the §8 budgets are unmeasured.
   - No spike has tested grass, rain and storm VFX or Terrain Lit mask maps.
   - Look item (h), the reflection pop during the storm blend, is still to be judged.
   - `hud.md` has not been through `/ux-review`, and the home-layout spec (Pillar 5) is unwritten.
6. **Schedule.**
   - Milestone A has not been sized with `/estimate`.
   - Systems 25–28 fall outside every estimate.
   - The vertical slice is not defined against the valley-first order: Milestone A has no run.
   - Fix: run `/estimate`, then have the designer decide the slice's scope.
7. **Working tree.** `StarHaul/Assets/Spikes/` (and `Spikes.meta`) and `StarHaul/Assets/DefaultNetworkPrefabs.asset` (and its `.meta`) are still untracked. This session cannot delete them; the designer has the command. Fix: the designer deletes them, or deliberately keeps them, before the first code-root story.

### Director Panel Assessment

Panel: 4 of 4 (`workflow: full`). All four ran in parallel.

**Creative Director (CD-PHASE-GATE): READY.**
- `rise_sample_m` closes the half-resolved knob and makes hunter reach readable, which serves Pillar 2.
- The pillars and core fantasy are intact. Look item (h) has the right owner.
- Carried: `/ux-review hud`; the home-layout spec should come first because Pillar 5 depends on it; the art bible still needs re-signing.

**Technical Director (TD-PHASE-GATE): CONCERNS.**
- TD verified the nav fix (0.43 ms of 0.5 ms; N2 measured 10× under the ceiling). Foundation is complete.
- Open: CI never run; B3 leaves about 0.045 ms for state logic (tight but fits; AC15 must confirm); budgets unmeasured, with the limits unset; verification spikes and the two LOW flags; `naming.constants` UNVERIFIED; B1, B2 and `architecture.yaml`; untracked spike files and the uncommitted review outputs.
- No blockers.

**Producer (PR-PHASE-GATE): CONCERNS.**
- The schedule position is unchanged since the first 2026-12-03 gate, because `9dbbaba` fixed documents only.
- Open: Milestone A unsized (the main risk); systems 25–28 outside every estimate; the vertical slice undefined; the manifest, CI and `/ux-review hud` carried; the spike files need triage; this is the designer's first 3D FPS, so feel tuning is likely to overrun.
- No blockers. Suggested order: manifest, `/estimate`, the slice decision, `/vertical-slice`, `/create-epics`.

**Art Director (AD-PHASE-GATE): CONCERNS.**
- Art bible §1–4 are complete and substantive, and the URP 17.3 feature set is verified.
- `9dbbaba` is acceptable: look item (h) is deferred to its latest responsible moment, and the hands field-of-view range conflicts with nothing.
- Open: AD-ART-BIBLE not re-run; colourblind check not started; §8 unmeasured; grass, rain and storm VFX and Terrain Lit untested; item (h) still to judge; two open colour-coding questions (teal vs amber rarity, storm pip count).
- No blockers.

### Recommendations (priority order)

1. Run `/create-control-manifest`. Fix B1–B3 first if convenient; they are one-line ADR edits.
2. Add the CI secrets and confirm one green GitHub run.
3. Run `/estimate` on Milestone A, and decide whether the vertical slice includes a run.
4. Schedule the ADR verification spikes (0006, 0007 V1, 0008, 0014, 0015) and the two LOW flags as the first stories. Set `draw_call_limit` and `memory_ceiling_mb`, or record a deferral.
5. Re-run AD-ART-BIBLE, then `/ux-review hud`, then `/ux-design` for the home layout.
6. Delete or deliberately keep the untracked spike files. Commit this session's review outputs when the designer chooses.

### Verdict: CONCERNS

All 13 required artifacts are present and all 14 quality checks pass. There is no blocker, no director returned NOT READY, and nothing is NOT ASSESSED. One director returned READY and three returned CONCERNS. Previous concern 1 is closed, previous concern 2 is closed apart from text leftovers, and previous concern 8 is partly closed. Seven concerns remain, and all of them are Pre-Production work.

**Stage not written.** `project.yaml` and `production/stage.txt` still read Technical Setup. Nothing was accepted on the designer's behalf. The write through `set-stage.sh "Pre-Production"` waits for the designer to explicitly accept concerns 1–7, which will then be recorded below as `### Accepted Risks`.

Chain-of-Verification: 5 questions checked, verdict unchanged.
- [TOOL ACTION] Is the nav fix real? The r2 review re-read ADR-0007 line 108 and ADR-0011 D4 line 109, and TD checked them independently: both give 0.43 ms. `adr-dep-graph.sh` re-run: 0 CYCLE lines.
- [TOOL ACTION] Are the carried concerns still true? Re-read `art-bible.md` lines 3–6 (Status Draft, AD-ART-BIBLE 2026-11-27) and `project.yaml` lines 53 and 62 (limits unset, constants UNVERIFIED). `grep` found ADR-0011 still contains "not yet applied" (B1). `git status` shows the untracked spike files. All confirmed.
- Could any concern become a blocker? CI not running is not a required check here: the workflow file exists. B3 still fits the 0.5 ms. No.
- Did I soften a FAIL? The control manifest is outside this gate's checklist and scheduled in Pre-Production. No.
- Do the concerns together block? They are documentation, measurement, review and sizing work that Pre-Production exists to do. None prevents a vertical slice.

### Accepted Risks

Accepted by the designer on 2026-12-03 ("Accept and advance"):

1. Architecture text leftovers: ADR-0011's "not yet applied" note on `rise_sample_m`, four "(planned)" labels on Accepted ADRs, roam-point samples not stated against the 0.43 ms nav total, old TR-hunter-003 text in `architecture.md` Appendix A, missing ADR-0011/0012 entries in `docs/registry/architecture.yaml`.
2. No control manifest yet (`/create-control-manifest` is the first Pre-Production step).
3. CI has never run on GitHub (UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD secrets not confirmed).
4. Nothing measured on game content: budgets, draw-call and memory limits unset, `naming.constants` unverified, per-ADR verification spikes and two LOW engine flags open.
5. Art bible not re-signed, colourblind check not started, VFX untested, no `/ux-review` of `design/ux/hud.md`, no home-layout spec.
6. Schedule: Milestone A unsized, systems 25–28 outside every estimate, vertical slice undefined.
7. `StarHaul/Assets/Spikes/` and `StarHaul/Assets/DefaultNetworkPrefabs.asset` still untracked in the project (deletion command given to the designer).

Stage advanced to Pre-Production on 2026-12-03.
