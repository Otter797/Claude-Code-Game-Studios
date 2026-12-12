# Story 003: Strict JSON reader keeps number tokens; decimals() from the token

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Rules data is read only by a hand-written `StrictJsonReader` in engine-free `StarHaul.Core` that keeps every number as its exact source text; D1's scaled integers are built from the token's digits and the double is scaled integer divided by 10^d, never `double.Parse` on the validation path.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in a `noEngineReferences: true` assembly; no engine API. The unit test uses `double.Parse` with `CultureInfo.InvariantCulture` only as the oracle.

**Control Manifest Rules (this layer)**:
- Required: rules data is read only by `StrictJsonReader` with D1's scaled integers — ADR-0004 D3
- Forbidden: `JsonUtility`, Unity serialization, `double.Parse` or any culture-dependent call on rules data; no JSON package (`Newtonsoft.Json`, `System.Text.Json`)
- Required: every validator rule has an EditMode test using factory-built `DataFile`s

---

## Acceptance Criteria

*From GDD `design/gdd/game-data-and-tuning.md`, AC 58:*

- [ ] **GIVEN** the text tokens `"0.1"`, `"1e-9"`, `"0.000000001"`, `"1200"` and `"0.35"`, **WHEN** `decimals()` is computed from the token, **THEN** the results are 1, 9, 9, 0 and 2, and each token parses to the stored double; **AND GIVEN** a float range 0 to `1e20`, **THEN** D1 fails the magnitude bound (check 8). *(Logic; D1)*

---

## Implementation Notes

*Derived from ADR-0004 D3 and D4:*

`StrictJsonReader` and `JsonTokenWriter` live in `StarHaul.Core`. The reader produces a small tree (`JsonNode`: object, array, string, number, true, false, null) in which a number is its exact source text plus byte span, and every node records line and column. It rejects malformed JSON, trailing commas, comments, `NaN`/`Infinity`, numbers outside the token grammar `-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?`, duplicate member names (check 4) and non-UTF-8 bytes (check 1). The ADR's required unit test: for a table of tokens, the double produced as scaled integer / 10^d equals `double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture)` bit for bit. This story creates the reader, the scaled-decimal type and the first slice of the D1 magnitude check that AC58 needs; the full D1 table is stories 004 to 007. The first loader story (022) takes a first catalog-load measurement, so keep the reader allocation-light.

---

## Out of Scope

- Story 004 to 007: the rest of D1 (ranges, invalid-case table, steps, units).
- Story 022: the loader that reads `TextAsset.bytes`.

---

## Files

- `StarHaul/Assets/Scripts/Core/Json/StrictJsonReader.cs`, `JsonNode.cs`, `JsonTokenWriter.cs`
- `StarHaul/Assets/Scripts/Core/Numbers/ScaledDecimal.cs`
- `StarHaul/Assets/Tests/EditMode/Core/StrictJsonReaderTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: decimals() from the token gives 1, 9, 9, 0, 2 for "0.1", "1e-9", "0.000000001", "1200", "0.35"; each token parses to the stored double; a float range 0 to 1e20 fails D1's magnitude bound (check 8).
  Given: StrictJsonReader reading each token as a JSON number; ScaledDecimal built from the token text
  When: decimals() is computed and the double is formed as scaled integer / 10^d
  Then: decimals = 1, 9, 9, 0, 2 respectively; each double is bit-equal (BitConverter.DoubleToInt64Bits) to double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture) used only as the oracle; validating a float value with min 0, max 1e20 gives exactly one check-8 record
  Edge cases: test runs with CurrentCulture set to de-DE and gives the same results; "1E-9" (upper-case E) gives 9; "-0.35" gives 2; tokens outside the grammar (".5", "1.", "01", "NaN") are rejected by the reader

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/StrictJsonReaderTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: stories 004 to 011, 034, and spike `production/epics/game-data-and-tuning/story-002-spike-v10-fingerprint-il2cpp.md`
