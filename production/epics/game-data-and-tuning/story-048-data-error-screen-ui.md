# Story 048: Data error screen — title, fingerprint, count, problem line, three actions

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: UI
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-006`, `TR-data-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: On Failed the data error screen (built in code: fixed English text, no localisation, no Addressables) covers everything; the only exit is quit.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: In-code UI (IMGUI or UI Toolkit; the ADR does not name one for this screen: see UI Requirements 1 in the GDD) is unverified for 6.3. Clipboard and "open log folder" calls are platform APIs.

**Control Manifest Rules (this layer)**:
- Required: the screen is reached through the bootstrap scene's direct reference
- Forbidden: Addressables or `Resources` for the screen

---

## Acceptance Criteria

*From GDD AC 27:*

- [ ] **GIVEN** a development build and a release build, each with one broken value, **WHEN** started, **THEN** screenshots show the data error screen with its title, fingerprint, problem count, the problem line and exactly three actions (copy, open log folder, quit), and the release one also shows the "verify the game files" line. The broken release build is made by a test build script that bypasses the release step's pre-check (R9 check 10), never by the real release step. *(UI; UI Requirements 1)*

---

## Implementation Notes

*Derived from ADR-0004 D2:* the screen's text and layout come from GDD "UI Requirements" (read by heading). The test build script is a separate editor menu, never `ReleaseBuild.Run`.

---

## Out of Scope

- Story 046: the screen's model holding failure records.

---

## Files

- `StarHaul/Assets/Scripts/Data/DataErrorScreen.cs`
- `StarHaul/Assets/Scripts/Data.Editor/TestBrokenReleaseBuild.cs`
- `production/qa/evidence/data-error-screen-dev.png`, `data-error-screen-release.png`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Manual test: data error screen, development and release builds (UI; needs full builds, DEFERRED to build time)
1. Using the test build script menu (never ReleaseBuild.Run), produce a development build and a release build of the same commit, each with exactly one value above its max in Data/Rules.
2. Start the development build.
   Expected: the data error screen covers the whole window; it shows the title "Game data could not be loaded", the build fingerprint, problem count "1", one problem line naming the asset, the id or key and the rule broken, and exactly three actions: copy, open log folder, quit. No "continue anyway" action. No "verify the game files" line.
   Retain: production/qa/evidence/story-048-error-screen-dev.png
3. Start the release build.
   Expected: same as step 2 plus the line asking the player to verify the game files; still exactly three actions.
   Retain: production/qa/evidence/story-048-error-screen-release.png
4. Record in the evidence note the build commit, the broken value used, and that the release build came from the test build script.

---

## Test Evidence

**Story Type**: UI
**Required evidence**: retained screenshots of both builds' error screens in `production/qa/evidence/`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-043-failed-state-terminal.md`, `production/epics/game-data-and-tuning/story-046-bootstrap-scene-playmode-lifecycle.md`
- Unlocks: None
