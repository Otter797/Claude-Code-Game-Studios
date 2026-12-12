# Story 037: IL2CPP player parses text and matches the editor's fingerprint and decimals vectors

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-013`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The shipped text format is strict JSON read by `StrictJsonReader`; the fingerprint is IL2CPP-safe through `new SHA256Managed()` behind `IHash256`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Needs an IL2CPP Windows player build and an automated player test; the "provisional on ADR-0004 for the text format" note is resolved by D1 (JSON text). Spike story 002 must have passed.

**Control Manifest Rules (this layer)**:
- Required: SHA-256 is `new SHA256Managed()` behind `IHash256`
- Forbidden: `double.Parse` on the validation path

---

## Acceptance Criteria

*From GDD AC 24:*

- [ ] **GIVEN** the same golden fixture in the shipped text format (with tricky literals: `0.1`, `0.35` and a 17-significant-digit value), **WHEN** an IL2CPP Windows player build parses it from text and runs the golden test and the AC58 `decimals()` vectors, **THEN** the fingerprint equals the editor's literal and every vector gives the editor's result. *(Integration, automated player test; D1, D4)*

---

## Implementation Notes

*Derived from ADR-0004 D3/D7:* ship the golden fixture as JSON text under a test-only folder (not under `Data/Rules/`); a PlayMode or player test runs on the IL2CPP build.

---

## Out of Scope

- Story 002: the one-off spike. Stories 003 and 034: the logic under test.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Data/PlayerParityTests.cs`
- `StarHaul/Assets/Tests/PlayMode/Data/golden-catalog.json`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: An IL2CPP Windows player parsing the golden fixture from text gives the editor's fingerprint literal and every AC58 decimals() result. (DEFERRED: needs an IL2CPP player build)
  Given: the golden fixture as JSON text in a test-only folder (not Data/Rules/), containing 0.1, 0.35 and a fixed 17-significant-digit literal named in the test source; an IL2CPP Windows player with the test included
  When: the player test parses the text, runs the golden fingerprint test and the AC58 decimals() vectors, and reports results
  Then: fingerprint == the editor's literal from story 034; decimals() for "0.1","1e-9","0.000000001","1200","0.35" == 1,9,9,0,2; each parsed double bit-equal to the editor's
  Edge cases: player run under a non-invariant OS culture gives identical results; a run that fails to report counts as failure, not pass

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/PlayMode/Data/PlayerParityTests.cs` — must exist and pass in an IL2CPP player run, with the log kept in `production/qa/evidence/`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-002-spike-v10-fingerprint-il2cpp.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`, `production/epics/game-data-and-tuning/story-003-strict-json-reader-token-decimals.md`
- Unlocks: None
