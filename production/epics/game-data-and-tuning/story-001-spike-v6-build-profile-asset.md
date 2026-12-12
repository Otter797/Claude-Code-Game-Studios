# Story 001: Spike V6 — real Build Profile asset path (scene index 0, BuildReport result)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-009` (release reads shipped content only), `TR-data-008` (bootstrap scene in every build profile)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `Scenes/Bootstrap.unity` must be scene index 0 of the build profile's scene list, enforced by the release step and an `IPreprocessBuildWithReport` check; `ReleaseBuild.Run` checks the `BuildReport` result itself because a preprocess refusal fails the build but exits 0.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Spike V6 (2026-11-30) is PARTIAL: the Build Profile asset path was not exercised, and `GetActiveBuildProfile()` returned null in this project. No build-pipeline API is confirmed by `docs/engine-reference/unity/`. This story is the engine verification item named in the epic Overview; it has no GDD acceptance criterion of its own and closes with a spike record.

**Control Manifest Rules (this layer)**:
- Required: `ReleaseBuild.Run` checks the `BuildReport` result itself (a preprocess refusal fails the build but exits 0) — ADR-0004 Status (spike V6)
- Required: `Scenes/Bootstrap.unity` is build scene index 0, enforced by the release step and an `IPreprocessBuildWithReport` check — ADR-0004 D2
- Forbidden: reading release-candidate from a scripting define — ADR-0004

---

## Acceptance Criteria

*Spike exit criteria (no GDD AC; derived from the epic Overview and ADR-0004 Status, nothing invented beyond them):*

- [ ] A real Build Profile asset in the project is exercised: a build whose profile scene list lacks `Scenes/Bootstrap.unity`, or has it elsewhere than index 0, is refused with a named error.
- [ ] A refusal raised from `IPreprocessBuildWithReport` is shown to be detectable from the `BuildReport` result (not the process exit code), and the finding for `GetActiveBuildProfile()` returning null is resolved or worked around and recorded.
- [ ] The result is written to a dated spike record under `docs/architecture/spikes/` stating PASS, PARTIAL or FAIL and, on FAIL, which ADR-0004 Risks fallback applies.

---

## Implementation Notes

*Derived from ADR-0004 D2 and the epic Overview:*

Use throwaway code under `StarHaul/Assets/Spikes/` (see `THROWAWAY-SPIKES.txt`); production code is written in later stories. The release step (`StarHaul.Data.Editor.ReleaseBuild.Run`) and the `IPreprocessBuildWithReport` check are built in story 050 (AC54) using this finding. Do not call the real release step with a broken build to test refusal; use a scratch profile.

---

## Out of Scope

- Story 049 (AC50): the CI check that the bootstrap scene is in every profile's list.
- Story 050 (AC54): the release step itself.

---

## Files

- `StarHaul/Assets/Spikes/Editor/` (throwaway spike code)
- `docs/architecture/spikes/2026-12-XX-v6-build-profile.md` (spike record; date set when run)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A real Build Profile asset is exercised; a profile whose scene list lacks Scenes/Bootstrap.unity, or has it at an index other than 0, is refused with a named error. (DEFERRED: needs a real Editor build run)
  Given: a scratch Build Profile asset under StarHaul/Assets/Spikes/ (never the release profile), cases (a) Bootstrap.unity at index 0, (b) Bootstrap.unity absent, (c) Bootstrap.unity at index 1
  When: the spike's IPreprocessBuildWithReport check runs via a build of each profile
  Then: (a) proceeds; (b) and (c) are refused and the error text names Scenes/Bootstrap.unity and the offending condition (missing / wrong index); the spike record quotes the error text
  Edge cases: Bootstrap.unity present twice (index 0 and 3); scene entry present but disabled; empty scene list

Test: A refusal from IPreprocessBuildWithReport is detectable from BuildReport.summary.result, not the process exit code; the GetActiveBuildProfile() null finding is resolved or worked around and recorded.
  Given: case (b) above built through BuildPipeline.BuildPlayer with a Build Profile, run in batchmode
  When: the build call returns and the process exits
  Then: BuildReport.summary.result != BuildResult.Succeeded is observed and recorded; the process exit code is recorded alongside (expected 0, proving the exit code alone is unusable); the record states whether GetActiveBuildProfile() still returns null and names the workaround used to obtain the profile
  Edge cases: profile set active via API vs via the Build Profiles window; a successful build's result is Succeeded (control case)

Test: The result is a dated spike record under docs/architecture/spikes/ stating PASS, PARTIAL or FAIL, and on FAIL which ADR-0004 Risks fallback applies.
  Given: the two runs above complete
  When: docs/architecture/spikes/YYYY-MM-DD-v6-build-profile.md is written
  Then: the file exists, its date is the run date, it contains exactly one of PASS / PARTIAL / FAIL, the editor version 6000.3.29f1, and on FAIL names the ADR-0004 Risks fallback
  Edge cases: PARTIAL must list which of the two criteria above was not exercised

---

## Test Evidence

**Story Type**: Integration (engine verification spike)
**Required evidence**: the dated spike record under `docs/architecture/spikes/` (a documented check).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/game-data-and-tuning/story-049-ci-data-folder-manifest-check.md`, `production/epics/game-data-and-tuning/story-050-release-gate-provisional-value.md`, `production/epics/game-data-and-tuning/story-051-release-compile-excludes-devtools.md`
