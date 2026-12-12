# Story 080: Live tuning panel shows keys, values, units, ranges, modes, markers, revision and fingerprint

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: UI
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: `StarHaul.DevTools` holds the panel and builds requests; it starts itself from its own `RuntimeInitializeOnLoadMethod`, builds its UI entirely in code (IMGUI), and no scene or prefab serializes any of its types.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: IMGUI built in code and `RuntimeInitializeOnLoadMethod` are unverified on 6.3. The panel layout and text come from GDD "UI Requirements" 2; read it by heading.

**Control Manifest Rules (this layer)**:
- Forbidden: serializing a `StarHaul.DevTools` type in a scene or prefab; shipped assemblies referencing DevTools

---

## Acceptance Criteria

*From GDD AC 41:*

- [ ] **GIVEN** a development build with one value changed live and one pending, **WHEN** the panel is opened, **THEN** a screenshot shows each value's key, value, unit, range, apply mode and provisional marker, the changed value highlighted with its original, the pending marker, the revision and the fingerprint marked `modified`. *(UI; UI Requirements 2)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* builds the IMGUI view over the panel model from stories 032, 057, 058, 072, 073, 074. Retain the screenshot in `production/qa/evidence/`.

---

## Out of Scope

- Panel model logic (earlier stories). The toggle (story 052).

---

## Files

- `StarHaul/Assets/Scripts/DevTools/TuningPanelView.cs`
- `production/qa/evidence/live-tuning-panel.png`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Manual test: development tuning panel (UI; needs a development build, DEFERRED to build time)
1. Start a development build in a solo session with a data set that includes at least one tuning value marked provisional, one live key and one key with apply next_run.
2. Open the panel; change the live key (wait one tick so it applies) and change the next_run key (do not launch a run).
3. With the panel open showing both keys, capture a screenshot.
   Expected: each listed value shows key, current value, unit, range, apply mode and the provisional marker where provisional; the changed live key is highlighted and shows its original value; the next_run key is marked pending; the panel header shows the catalog revision (2) and the fingerprint marked "modified".
   Retain: production/qa/evidence/story-080-tuning-panel.png
4. Record the build commit and the two keys changed in an evidence note beside the screenshot.

---

## Test Evidence

**Story Type**: UI
**Required evidence**: retained screenshot of the panel in `production/qa/evidence/live-tuning-panel.png`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-052-devtools-toggle-off.md`, `production/epics/game-data-and-tuning/story-058-panel-grid-coarsening.md`, `production/epics/game-data-and-tuning/story-073-reset-fingerprint-not-modified.md`, `production/epics/game-data-and-tuning/story-032-big-step-multiplier.md`
- Unlocks: story 079
