# Story 050: Release-candidate build fails before a player on a provisional value

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-007`, `TR-data-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: A release-candidate build is one built by `StarHaul.Data.Editor.ReleaseBuild.Run`: it calls the validator with `releaseCandidate: true`, runs checks 1 to 10, checks the bootstrap scene is build index 0 and returns non-zero before `BuildPipeline.BuildPlayer` if any fails; it checks the `BuildReport` result itself.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `IPreprocessBuildWithReport`, `BuildFailedException`, `BuildPipeline.BuildPlayer` and Build Profiles are unverified by the engine reference; a preprocess refusal fails the build but exits 0 (spike V6, story 001).

**Control Manifest Rules (this layer)**:
- Required: `ReleaseBuild.Run` checks the `BuildReport` result itself
- Forbidden: reading release-candidate from a scripting define

---

## Acceptance Criteria

*From GDD AC 54:*

- [ ] **GIVEN** a release-candidate build and one provisional value, **WHEN** `ReleaseBuild.Run` runs (check 10, before `BuildPipeline.BuildPlayer`), **THEN** it fails: `ReleaseBuild.Run` returns a non-zero exit code, no player is written to the output folder, and a log line names the provisional value's id. *(Integration, build script; R9 check 10; provisional on ADR-0004 for how a release-candidate build is recognised)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* ADR-0004 now fixes recognition: built by `ReleaseBuild.Run` (resolves the "provisional" note). The `IPreprocessBuildWithReport` check runs on every build (release or not) for the scene-index rule; check 10 runs only through `ReleaseBuild.Run`.


Failure signal (2026-12-12 revision): the observable failure is `ReleaseBuild.Run`'s non-zero return, an empty output folder and the named id in the log. A refusal thrown from an `IPreprocessBuildWithReport` callback is not enough: spike V6 (story 001) found that a `BuildFailedException` in the preprocess callback fails the build but the process still exits 0, so the exit code cannot be the check there. Check 10 therefore runs inside `ReleaseBuild.Run` before `BuildPlayer` and the script returns non-zero itself (ADR-0004 D5: it also checks the `BuildReport` result).
---

## Out of Scope

- Story 011: check 10 itself. Story 048: the broken release build for screenshots uses a separate test script.

---

## Files

- `StarHaul/Assets/Scripts/Data.Editor/ReleaseBuild.cs`, `PreprocessBuildCheck.cs`
- `StarHaul/Assets/Tests/EditMode/DataValidation/ReleaseGateTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With a release-candidate build and one provisional value, `ReleaseBuild.Run` (check 10, before `BuildPipeline.BuildPlayer`) fails: non-zero exit code, no player in the output folder, a log line naming the provisional value's id.
  Given: a test data set with exactly one tuning value marked provisional (known id); an empty temp output folder; `ReleaseBuild.Run` invoked from an editor test or `-executeMethod` batch run
  When: `ReleaseBuild.Run` executes
  Then: return/exit code != 0; output folder contains no player files; the log contains a line with the provisional id (`LogAssert.Expect` or parsed batch log); `BuildPlayer` is never called
  Edge cases: control — same set with no provisional value proceeds past check 10; two provisional values both named; a non-release build (plain Build) is not blocked by check 10; a `BuildFailedException` from a preprocess callback is not accepted as the signal (exits 0 per spike V6)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DataValidation/ReleaseGateTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-001-spike-v6-build-profile-asset.md`, `production/epics/game-data-and-tuning/story-011-provisional-check-10.md`, `production/epics/game-data-and-tuning/story-028-committed-data-validates.md`
- Unlocks: story 051
