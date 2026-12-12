# Story 034: Golden fixture — canonical bytes and 16-character fingerprint (D4)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: L
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-013`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Fingerprint is `first_8_bytes(SHA256(canonical_bytes(rules_view)))`, big-endian, 16 lowercase hex; `canonical_bytes` and the one-method `IHash256` seam over `new SHA256Managed()` live in `StarHaul.Core`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Managed SHA-256 under IL2CPP stripping is unverified until spike story 002 passes. `SHA256.Create()` and `HashAlgorithm.Create(string)` are forbidden.

**Control Manifest Rules (this layer)**:
- Required: SHA-256 is `new SHA256Managed()` behind `IHash256`
- Forbidden: `SHA256.Create()` / `HashAlgorithm.Create(string)`
- Required: expected bytes and the literal are hand-written constants in the test source, from D4's layout

---

## Acceptance Criteria

*From GDD AC 23:*

- [ ] **GIVEN** the golden fixture catalog, built in the test by a factory function (the expected canonical bytes and the 16-character fingerprint literal are constants in the test source, written by hand from D4's layout), **WHEN** its canonical bytes and fingerprint are computed, **THEN** the bytes equal the constant hex and the fingerprint equals the constant literal. *(Logic; D4)*

---

## Implementation Notes

*Derived from GDD D4 and ADR-0004 D7:* rules view = every definition, tuning value, limits record, layout record and `set` record; excluded: display data, `rationale`, `provisional`, `owner`, schema author defaults, `file_format`, a layout's `"bake"` header, development settings. Layout fields are written by the definition rule (a record-typed field as its parts in declared order; a list is tag 5 in data order). Do not generate the expected bytes with the code under test.

---

## Out of Scope

- Stories 035 and 036: what changes or does not change the fingerprint. Story 037: the IL2CPP player run.

---

## Files

- `StarHaul/Assets/Scripts/Core/Fingerprint/CanonicalBytes.cs`, `IHash256.cs`, `Sha256ManagedHash.cs`
- `StarHaul/Assets/Tests/EditMode/Core/GoldenFingerprintTests.cs`, `StarHaul/Assets/Tests/EditMode/Core/GoldenCatalogFactory.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The golden fixture catalog's canonical bytes equal the hand-written constant hex and its fingerprint equals the 16-character constant literal.
  Given: the golden catalog built by a factory function in the test; expected hex and fingerprint literal as constants written from D4's layout
  When: canonical_bytes and the fingerprint are computed
  Then: bytes == constant hex (byte-by-byte, first differing offset reported on failure); fingerprint == literal; fingerprint length 16
  Edge cases: computing twice gives identical bytes (determinism)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/GoldenFingerprintTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-003-strict-json-reader-token-decimals.md`, `production/epics/game-data-and-tuning/story-022-unreadable-asset-fails-catalog.md`
- Unlocks: stories 035, 036, 037, 044, and spike `production/epics/game-data-and-tuning/story-002-spike-v10-fingerprint-il2cpp.md`
