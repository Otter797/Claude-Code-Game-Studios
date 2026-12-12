# Story 005: Tuning value invalid-case table (D1, R5)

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
**ADR Decision Summary**: One validator code path in `StarHaul.Core` with checked arithmetic and token grammar; malformed numbers, magnitude and decimals failures are structured records, never exceptions or wrapped comparisons.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in `StarHaul.Core`; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Forbidden: `double.Parse`, `JsonUtility` or culture-dependent calls on rules data
- Required: floats are 64-bit everywhere (TR-data-002)

---

## Acceptance Criteria

*From GDD AC 12 (parameterised, one case per line):*

- [ ] **GIVEN** one fixture value per case below, **WHEN** validated, **THEN** each gives exactly one record, with the check number shown. *(Logic; D1, R5; parameterised, one case per line)*

  | Case | Check |
  |---|---|
  | a `share` of type `int`; a `bool` with unit `s`; unit `percent` | 7 (unit not allowed for the type) |
  | NaN; +infinity | 8 |
  | a float range of −1.7 × 10³⁰⁸ to 1.7 × 10³⁰⁸; a float range 0 to `1e20` with no step | 8 (message `magnitude too large`; no exception, no wrapped comparison) |
  | min 0, max 10⁸, step 1 with the value 3.14159265359 | 8 (message `too many decimals for this range`; no exception, no wrapped comparison) |
  | a value with 12 decimals (0.123456789012) in a range 0 to 1 | 8 |
  | an `int` range of −2,000,000,000 to 2,000,000,000 with step 3,000,000,000 | 8 (32-bit bound on the step) |
  | an `int` tuning value of 2.5; an `int` definition field of 2.5; an `int` min of 0.5; an `int` step of 0.5 | 4 (type) |
  | an `int` value of 3,000,000,000 | 8 |
  | a `share` with max 1.2; a `share` with min −0.1; a `count` with min −1; a `multiplier` with min 0; an `hz` with min 0 | 8 (unit's allowed range) |
  | a float range of 0 to 0.00000005 with no step | 8 (message `range too narrow; write a step`) |
  | min 10 with max 5; step 0; step −1; step greater than max − min; step 10⁻¹⁰; a min of 0.1234567891 (10 decimals) | 8 |
  | a range of 0 to 1 with step 10⁻⁶ (1,000,000 steps); a range of 0 to 1 with step 10⁻⁵ (exactly 100,000 steps) | passes (no record; no step-count cap in D1) |
  | a float pinned at min = max = 0.5 with no step | passes (no `range too narrow` record) |
  | the tokens `.5`, `5.`, `+5`, and `1e3` as an `int` | 4 (malformed token) |
  | a `bool` with a min | 8 |

---

## Implementation Notes

*Derived from ADR-0004 D3 and D5:*

Use checked 64-bit arithmetic at the value's scale (D1 magnitude bound), so an overflow becomes a check-8 record. A malformed token (`.5`, `5.`, `+5`, `1e3` as `int`) is a check-4 type record from the reader's token grammar. Parameterise one NUnit `TestCase` per row. The table's unit rows cross-reference the R5 unit table (story 007).

---

## Out of Scope

- Story 004: boundary passes. Story 006: effective steps. Story 007: the all-units-valid case (AC14).

---

## Files

- `StarHaul/Assets/Scripts/Core/Validation/TuningValueCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/TuningValueInvalidCasesTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: D1 invalid-case table — each fixture value gives exactly one record with the stated check number. (parameterised, one test case per table row item)
  Given: one factory-built fixture per case in the AC 12 table
  When: each fixture is validated
  Then: each gives exactly one record whose check number matches the row (7, 8 or 4); where the row names a message ("magnitude too large", "too many decimals for this range", "range too narrow; write a step") the message equals it; no exception is thrown for any case; the two "passes" rows (step 1e-6 and 1e-5 in [0,1]; pinned 0.5 with no step) give zero records
  Edge cases: ±1.7e308 range and 0..1e20 no-step must not overflow or wrap (assert no OverflowException and record present); int step 3,000,000,000 trips the 32-bit bound; exactly 100,000 steps passes; tokens ".5", "5.", "+5", "1e3"-as-int each give check 4; a bool with a min gives check 8

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/TuningValueInvalidCasesTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-004-tuning-value-range-boundaries.md`
- Unlocks: story 006, story 007
