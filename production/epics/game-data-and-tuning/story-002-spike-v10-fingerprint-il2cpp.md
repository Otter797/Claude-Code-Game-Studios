# Story 002: Spike V10 — golden fingerprint and SHA-256 vectors through IHash256 in EditMode and an IL2CPP release player

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-013`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: The fingerprint is `first_8_bytes(SHA256(canonical_bytes))` using `new SHA256Managed()` behind the `IHash256` seam; `SHA256.Create()` is never used because IL2CPP managed stripping can break it. Fallbacks (ADR-0004 Risks): `link.xml` or a hand-written hash behind `IHash256`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Spike V10 (2026-11-30) passed with throwaway code; it "still needs the real parser and `canonical_bytes`" (epic Overview, GDD AC24). Managed SHA-256 under IL2CPP at `Minimal` stripping is unverified against production code. This is the engine verification item for TR-data-013.

**Control Manifest Rules (this layer)**:
- Required: SHA-256 is `new SHA256Managed()` behind `IHash256` — ADR-0004 D7
- Forbidden: `SHA256.Create()` or `HashAlgorithm.Create(string)` — stripping risk under IL2CPP
- Guardrail: rules data is read only by `StrictJsonReader` (no `double.Parse`, `JsonUtility`)

---

## Acceptance Criteria

*Spike exit criteria (no GDD AC; the verification the epic Overview names; AC24 is the permanent player test, story 037):*

- [ ] The golden fingerprint test (story 034) and published SHA-256 test vectors run through `IHash256`/`SHA256Managed` in EditMode against the real `StrictJsonReader` and real `canonical_bytes`.
- [ ] The same run is made in an IL2CPP Windows release player at `Minimal` managed stripping, and the fingerprint and every vector equal the editor's.
- [ ] The result is a dated spike record under `docs/architecture/spikes/` stating PASS or FAIL; on FAIL the ADR-0004 Risks fallback (`link.xml`, or the hand-written hash behind `IHash256`) is chosen and recorded.

---

## Implementation Notes

*Derived from ADR-0004 D7 and Risks:*

Run when the real parser (story 003) and `canonical_bytes` (story 034) exist; this story then needs no new production code beyond a throwaway player-build harness under `StarHaul/Assets/Spikes/`. Stories 003 and 034 do not wait for this spike: they build the parser and bytes. Stories 037 (AC24) and 086 (AC33) wait for its verdict because they run in the IL2CPP player.

---

## Out of Scope

- Story 034 (AC23): the golden fixture and `canonical_bytes` implementation.
- Story 037 (AC24): the permanent automated IL2CPP player test.

---

## Files

- `StarHaul/Assets/Spikes/` (throwaway harness)
- `docs/architecture/spikes/2026-12-XX-v10-fingerprint-il2cpp.md` (spike record)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The golden fingerprint test (story 034) and published SHA-256 test vectors run through IHash256/SHA256Managed in EditMode against the real StrictJsonReader and real canonical_bytes.
  Given: the golden fixture catalog from story 034 and the NIST/FIPS 180 SHA-256 vectors ("" , "abc", the 448-bit "abcdbcdecdefdefg..." message, one 1,000,000 x "a" message) as hex constants
  When: each vector and the golden catalog's canonical bytes are hashed via IHash256 backed by SHA256Managed in an EditMode test
  Then: every digest equals its published hex constant and the fingerprint equals story 034's literal
  Edge cases: empty input; input exactly 55, 56 and 64 bytes (padding boundaries)

Test: The same run in an IL2CPP Windows release player at Minimal managed stripping gives the editor's fingerprint and every vector. (DEFERRED: needs an IL2CPP player build)
  Given: a Windows IL2CPP Release player built with Managed Stripping Level = Minimal containing the same test code
  When: the player runs the vectors and the golden test and writes results to a log/report file
  Then: every digest and the fingerprint are byte-for-byte equal to the EditMode results; no MissingMethodException / type-stripped exception occurs
  Edge cases: player started with a non-invariant OS culture (e.g. de-DE) gives the same results

Test: The result is a dated spike record under docs/architecture/spikes/ stating PASS or FAIL; on FAIL the ADR-0004 Risks fallback is chosen and recorded.
  Given: both runs complete
  When: the spike record is written
  Then: it exists with the run date, states PASS or FAIL, the editor version and stripping level; on FAIL names link.xml or the hand-written hash behind IHash256
  Edge cases: a stripping failure fixed by link.xml is FAIL-with-fallback, not PASS

---

## Test Evidence

**Story Type**: Integration (engine verification spike)
**Required evidence**: the dated spike record under `docs/architecture/spikes/` (a documented check).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-003-strict-json-reader-token-decimals.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`
- Unlocks: `production/epics/game-data-and-tuning/story-037-il2cpp-player-fingerprint-parity.md`, `production/epics/game-data-and-tuning/story-086-catalog-load-time-budget.md`
