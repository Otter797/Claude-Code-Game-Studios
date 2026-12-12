# Story 052: Panel does not open when the development-settings toggle is off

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
**Requirement**: `TR-data-012`, `TR-data-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `StarHaul.DevTools` starts itself from its own `RuntimeInitializeOnLoadMethod` and builds its UI in code (IMGUI); a development setting outside the catalog (`PlayerPrefs` key `starhaul.dev.live_tuning`, default on) can switch it off.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `RuntimeInitializeOnLoadMethod` (HIGH risk); the key press uses the toggle key GDD UI Requirements 2 names.

**Control Manifest Rules (this layer)**:
- Required: the `starhaul.dev.live_tuning` dev flag may use `PlayerPrefs` (settings only, never progress)

---

## Acceptance Criteria

*From GDD AC 42b:*

- [ ] **GIVEN** a development build with `PlayerPrefs` key `starhaul.dev.live_tuning` set to off, **WHEN** the DevTools toggle action (F10) is pressed, **THEN** the panel does not open: `TuningPanel.IsOpen` stays false (read through a development-build log line or debug hook) and one retained screenshot taken after the press shows no panel.

---

## Implementation Notes

*Derived from ADR-0004 D8:* record the check in `production/qa/evidence/`.


Toggle key (2026-12-12): neither the GDD (UI Requirements 2 and ACs 42b/43 say only "the panel's toggle key"), ADR-0004 D8, ADR-0006 nor input.md names one, and `input.md`'s default bindings use no F10 (its F-numbers are formula names and the letter F; checked, no `F10` anywhere in the design docs). Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc: the toggle is F10, a DevTools-only Input action ("Toggle Tuning Panel", defined only under `UNITY_EDITOR || DEVELOPMENT_BUILD`, so ADR-0006's rule that Input owns all device reads holds and release builds contain no such action). Input's owner should confirm or move it.

"Not open" is observed two ways, both recorded in `production/qa/evidence/`: the panel's `IsOpen` flag is false after the press, and the screenshot taken after the press shows no panel. For contrast the same press with the key on (default) opens it (story 080).
---

## Out of Scope

- Story 080: the panel's look. Story 053: release players.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/LiveTuningHost.cs`
- `production/qa/evidence/devtools-toggle-off.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: In a development build with PlayerPrefs `starhaul.dev.live_tuning` off, pressing the DevTools toggle (F10, provisional) does not open the panel: `TuningPanel.IsOpen` stays false and a retained screenshot after the press shows no panel.
  Given: a Windows development build; PlayerPrefs `starhaul.dev.live_tuning` set to off before launch; game at a state where the panel could open
  When: F10 is pressed once and `TuningPanel.IsOpen` is read via the development log line or debug hook
  Then: `IsOpen` = false after the press (log line recorded); screenshot `production/qa/evidence/gdt-052-devtools-toggle-off.png` shows no panel; evidence note records build id and the PlayerPrefs value
  Edge cases: contrast — key on (default) the same press opens the panel (story 080); repeated presses keep it closed; key absent from PlayerPrefs behaves as on (default)

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: documented check in `production/qa/evidence/devtools-toggle-off.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-051-release-compile-excludes-devtools.md`
- Unlocks: story 080
