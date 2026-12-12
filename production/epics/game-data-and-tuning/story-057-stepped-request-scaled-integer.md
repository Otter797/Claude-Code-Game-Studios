# Story 057: A stepped request carries a scaled integer; "keep" writes its exact text

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: A request names a set and key (or definition id, field, list index) with the value as its text token or as exact scaled integer and scale `d`; "keep" writes the token as exact decimal text from the scaled integer.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# panel model; no engine API.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through `ILiveTuningSink.Submit(LiveTuningRequest)`
- Forbidden: a double carried in a request

---

## Acceptance Criteria

*From GDD AC 64:*

- [ ] **GIVEN** a float range 0 to 1 with step 0.1 and value 0.2, **WHEN** the panel model steps up once, **THEN** the request it sends carries the scaled integer 3 at scale d = 1 (not a double), D1 accepts it, and "keep" on that value writes the text `0.3`. *(Logic; R12 step 1, D1, D2)*

---

## Implementation Notes

*Derived from ADR-0004 D8:* defines `LiveTuningRequest` (in `StarHaul.Authority`'s `ILiveTuningSink` contract; if that epic has not landed, declare the type and interface in Core/Authority per ADR-0004 Key Interfaces and flag hand-over).

---

## Out of Scope

- Story 058: coarse panel grid.

---

## Files

- `StarHaul/Assets/Scripts/DevTools/PanelModel.cs`, `StarHaul/Assets/Scripts/Authority/LiveTuningRequest.cs`
- `StarHaul/Assets/Tests/EditMode/DevTools/SteppedRequestTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a float range 0 to 1 with step 0.1 and value 0.2, WHEN the panel model steps up once, THEN the request carries scaled integer 3 at scale d = 1, D1 accepts it, and "keep" writes the text 0.3.
  Given: a panel model over a test-local float key, min 0, max 1, step 0.1, current value 0.2; a capturing ILiveTuningSink
  When: the panel model steps up once
  Then: exactly one LiveTuningRequest is captured with scaled integer 3, scale d == 1, and no double value field set; D1 validation of the request returns accepted; the keep formatter renders that request's value as the exact text "0.3"
  Edge cases: step up from 1.0 is clamped/refused (no request above max); step down from 0 sends no request below min; value 0.7 stepped up gives 8 at d = 1 and text "0.8" (no 0.7999 drift)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DevTools/SteppedRequestTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-030-d2-step-positions.md`, `production/epics/game-data-and-tuning/story-056-keep-and-keep-set.md`
- Unlocks: story 058
