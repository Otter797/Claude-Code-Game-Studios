# Story 053: Release player ignores a modified data file and opens no panel

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-009`, `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The catalog never loads from a loose file, `StreamingAssets` or a download, so a player could not change tuning and make the fingerprint lie; the release player contains no panel.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Release player build and persistent data folder path are engine behaviours not covered by the engine reference. The "provisional on ADR-0004" note is resolved by D1 (JSON text).

**Control Manifest Rules (this layer)**:
- Forbidden: loading the catalog through a loose file or `StreamingAssets`

---

## Acceptance Criteria

*From GDD AC 43:*

- [ ] **GIVEN** a release player, **WHEN** a modified tuning data file (JSON text, the format ADR-0004 D1 chooses) is placed beside the executable and in the player's persistent data folder and the game is started, **THEN** the logged fingerprint equals that of an unmodified start, and pressing the DevTools toggle action (F10) opens nothing: one retained screenshot after the press shows no panel, and the player's assemblies contain no `StarHaul.DevTools` (story 051).

---

## Implementation Notes

*Derived from ADR-0004 D1/D2:* record the check with one retained screenshot of the toggle press in `production/qa/evidence/`.


Toggle key (2026-12-12): neither the GDD (UI Requirements 2 and ACs 42b/43 say only "the panel's toggle key"), ADR-0004 D8, ADR-0006 nor input.md names one, and `input.md`'s default bindings use no F10 (its F-numbers are formula names and the letter F; checked, no `F10` anywhere in the design docs). Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc: the toggle is F10, a DevTools-only Input action ("Toggle Tuning Panel", defined only under `UNITY_EDITOR || DEVELOPMENT_BUILD`, so ADR-0006's rule that Input owns all device reads holds and release builds contain no such action). Input's owner should confirm or move it.

"Opens nothing" in a release player is observed as: a retained screenshot after the F10 press with no panel drawn, and no `StarHaul.DevTools` assembly in the player (story 051), so there is also no `IsOpen` flag to read. Record the check in `production/qa/evidence/`.
---

## Out of Scope

- Story 051: the compile check.

---

## Files

- `production/qa/evidence/release-ignores-modified-data.md`, `release-ignores-modified-data.png`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: In a release player with a modified tuning JSON beside the executable and in persistent data, the logged fingerprint equals an unmodified start's, F10 opens nothing (retained screenshot), and the player contains no `StarHaul.DevTools` assembly.
  Given: a Windows release player; the fingerprint logged on an unmodified start recorded first
  When: a modified tuning JSON file is placed beside the executable and in `Application.persistentDataPath`, the game is started, and F10 is pressed
  Then: logged fingerprint == unmodified fingerprint; screenshot `production/qa/evidence/gdt-053-release-f10-no-panel.png` after the press shows no panel; the player's managed assemblies (Data/Managed or IL2CPP metadata) contain no `StarHaul.DevTools` (story 051)
  Edge cases: modified file with a valid change vs a malformed file — both ignored, neither shows the data error screen; both copies removed after the check

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: documented check with a retained screenshot in `production/qa/evidence/`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-051-release-compile-excludes-devtools.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`
- Unlocks: None
