# Story 031: The F4 constraint CI test: retry time stays under half the waited-write timeout (AC 23)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (F4, R9, AC 23)
**Requirement**: `TR-save-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence (waited writes with a time limit); ADR-0004 (constraints spanning two tuning sets are owner-written CI tests)
**ADR Decision Summary**: The constraint `replace_retry_count x replace_retry_delay_s < waited_write_timeout_s / 2` spans two tuning sets, so it is an owner-written CI test, not catalog validation.
**ADR Version**: 2026-11-27 (ADR-0003); ADR-0004 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; the test also reads the shipped ranges so a later change to any range is caught.

**Control Manifest Rules (this layer)**:
- Required: per-write retry budget with the constraint against the waited-write timeout is CI-checked (TR-save-009).

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 23:*

- [ ] GIVEN Save & Load's tuning-constraint CI test (not catalog validation), WHEN run on the range maxima, count 4 and delay 0.5, with `waited_write_timeout_s` at its minimum 5, THEN it passes (2.0 < 2.5); AND WHEN run on 3 and 0.2 with 10, THEN it passes; AND WHEN run on a fixture outside the ranges, count 10 and delay 0.5 with 10 (5 = 10 / 2, the strict boundary), THEN it fails naming F4.

---

## Implementation Notes

*Derived from GDD F4:*

The comparison is strict (less than). The failure message names F4. The test reads the actual ranges from the catalog so that changing any of the three ranges re-runs the check; the fixture case uses explicit numbers.

---

## Out of Scope

- Story 029: the retry budget code.
- Session & Authority's own `waited_write_timeout_s` data (`session-and-authority` epic).

---

## Files

- `StarHaul/Assets/Tests/EditMode/Persistence/RetryConstraintTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The F4 constraint CI test passes at the range maxima and MVP values and fails at the strict boundary, naming F4.
  Given: the tuning-constraint test over (replace_retry_count, replace_retry_delay_s, waited_write_timeout_s)
  When: evaluated on (4, 0.5, 5), (3, 0.2, 10) and the fixture (10, 0.5, 10)
  Then: (4, 0.5, 5) passes (2.0 < 2.5); (3, 0.2, 10) passes; (10, 0.5, 10) fails (5 is not < 5) with a message containing "F4"
  Edge cases: count 0 passes; floating-point comparison uses the exact strict inequality on decimal-representable inputs

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/RetryConstraintTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-030-store-tuning-values-applied-live.md`; Session & Authority's `waited_write_timeout_s` range (`session-and-authority` or `game-data-and-tuning` data story, not yet written)
- Unlocks: None

## Open Questions

- The `waited_write_timeout_s` range (5 to 30) is Session & Authority's data. If its record does not exist yet, the test reads the GDD's stated range as constants until it does.
