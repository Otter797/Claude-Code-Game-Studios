# Story 086: Catalog load median at most 0.5 s on the reference machine

> **Epic**: Game Data & Tuning
> **Status**: Blocked — BLOCKED: GDD marks AC33 provisional on MVP content existing (all sets populated); the release gate treats it as advisory until first measured on the reference machine (ADR-0007)
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-015`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0007)
**ADR Decision Summary**: Catalog load budget is 0.5 s median, no start over 1 s, 5 cold starts, on the one named reference machine (the designer's PC); fallback if exceeded: compact numeric route-graph encoding (ADR-0004 Risks).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: IL2CPP Windows development player; timing from the start of the `BeforeSceneLoad` hook to Ready; spike story 002's IL2CPP verdict should be in.

**Control Manifest Rules (this layer)**:
- Guardrail: catalog load median at most 0.5 s, no start over 1 s (5 cold starts) — ADR-0004, ADR-0007
- Required: the 0.5 s is a constant in the test, not game data (R1)

---

## Acceptance Criteria

*From GDD AC33:*

- [ ] **GIVEN** MVP content (all sets populated) in an IL2CPP Windows development player on the reference machine (ADR-0007) (its CPU, RAM and drive are recorded with the evidence), **WHEN** the player logs the time from the start of the `BeforeSceneLoad` hook to Ready (so the bootstrap scene's own loading is counted) once per start, over 5 cold starts (each the first launch after a reboot), **THEN** a script reads the 5 logged values and the check passes only if their median is at most 0.5 s and the maximum is at most 1 s; the script exits non-zero when either is exceeded (0.5 s and 1 s are constants in the script, not game data, R1).

---

## Implementation Notes

*Derived from the epic Overview and ADR-0004 D2:* the first catalog story (022) takes an early measurement; this story is the formal one. Record CPU, RAM and drive with the evidence.


Confirmed against the GDD (2026-12-12): AC 33 says median at most 0.5 s and no start over 1 s across 5 cold starts; ADR-0004 and ADR-0007 agree. The player writes one `catalog_load_ms` log line per start; the script parses the 5 lines from the 5 player logs and fails the check on a breach. The release gate treats the result as advisory until first measured on the reference machine (ADR-0007, as the GDD AC says).
---

## Out of Scope

- Story 022: the loader.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Data/CatalogLoadTimeTests.cs`
- `production/qa/evidence/catalog-load-time.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With MVP content in an IL2CPP Windows development player on the reference machine, over 5 cold starts, the median `BeforeSceneLoad`-to-Ready time is <= 0.5 s and the max <= 1 s; the script exits non-zero on breach. (DEFERRED: story Blocked on MVP content; advisory at the release gate until first measured)
  Given: MVP content (all sets populated); IL2CPP Windows development player; reference machine with CPU, RAM and drive recorded; the player writes one `catalog_load_ms` log line per start
  When: the machine is rebooted and the player launched, 5 times; the script reads the 5 player logs
  Then: the script parses exactly 5 values, prints median and max, exits 0 when median <= 0.5 s and max <= 1 s, non-zero otherwise; evidence records the 5 values and hardware
  Edge cases: script unit-tested on synthetic logs — 5 values median exactly 0.5 s passes, one value 1.001 s fails, fewer than 5 or unparsable lines fail; thresholds are script constants, not game data

---

## Test Evidence

**Story Type**: Integration (performance measurement)
**Required evidence**: `production/qa/evidence/catalog-load-time.md` with the five measurements and the machine record.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`, `production/epics/game-data-and-tuning/story-002-spike-v10-fingerprint-il2cpp.md`, `production/epics/game-data-and-tuning/story-046-bootstrap-scene-playmode-lifecycle.md`
- Unlocks: None
