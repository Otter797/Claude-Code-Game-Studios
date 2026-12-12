# Story 084: A live storm interval change leaves the scheduled storm alone

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `the Storms epic (Feature, not yet written)` provides what AC45 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake (with ADR-0003)
**ADR Decision Summary**: A storm already scheduled keeps its time and strength; the one development-only storm reschedule request goes through the same gated path, implemented by Storms.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#. ADR-0003 is cited by the GDD criterion but not by the epic's governing list; checked only for its name here.

**Control Manifest Rules (this layer)**:
- Required: live tuning goes only through the request queue

---

## Acceptance Criteria

*From GDD AC 45:*

- [ ] **GIVEN** `tuning.storms` interval 3,000 to 4,200 s and the next storm scheduled at 3,500,000 ms, **WHEN** a live change sets `interval_min_s` 5,000 and `interval_max_s` 6,000 (a range that does not overlap the old one, within `interval_min_s` 600 to 7,200 and `interval_max_s` up to 10,800, above `warning_lead_s` 600) and a scripted generator returns 0 for the next draw, **THEN** the storm at 3,500,000 ms keeps its time and strength, and the storm after it is scheduled at 3,500,000 + 5,000,000 = 8,500,000 ms (interval exactly 5,000,000 ms, outside the old 3,000,000 to 4,200,000 ms range).

---

## Implementation Notes

*Derived from ADR-0004 D8:* lives in the Storms epic's code; this story is the GD&T-side check.


Values (2026-12-12 revision): the old range (3,000 to 4,200 s) and the bounds (`interval_min_s` 600 to 7,200, `interval_max_s` `interval_min_s` to 10,800, `warning_lead_s` below `interval_min_s`) are from `storms.md` Tuning/F1. The new range 5,000 to 6,000 s is chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc (it only has to avoid the old range and stay inside the bounds). A generator value of 0 gives `interval_ms = 1000 x interval_min_s` exactly (F1: `floor(r x (span_ms + 1) / 2^32)` is 0), the same trick GDD AC 44 uses, so the next interval is an exact ms value. Apply the change at a clock well before 3,500,000 ms so the `resolveAtMs + 1000 x warning_lead_s` term of F1's `max` does not bind. The Storms owner should confirm that the storm after the scheduled one is measured from the scheduled storm's time (`previousStormAtMs`).
---

## Out of Scope

- Story 085: forecast equals arrival.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Simulation/StormRescheduleLiveTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With `tuning.storms` interval 3,000-4,200 s and next storm at 3,500,000 ms, a live change to 5,000-6,000 s with a scripted generator returning 0 keeps the scheduled storm and schedules the next at 8,500,000 ms.
  Given: Storms scheduler with old interval range 3,000-4,200 s, `warning_lead_s` 600, next storm at 3,500,000 ms with known strength; scripted generator returning 0; sim clock well before 3,500,000 ms (so the `resolveAtMs + 1000 x warning_lead_s` term does not bind)
  When: a live change sets `interval_min_s` 5,000 and `interval_max_s` 6,000 (new values provisional, 2026-12-12), then the clock advances past 3,500,000 ms
  Then: the storm at 3,500,000 ms keeps its time and strength; the following storm is at exactly 8,500,000 ms (interval 5,000,000 ms, outside 3,000,000-4,200,000)
  Edge cases: change rejected if outside bounds (`interval_min_s` < 600 or > 7,200, `interval_max_s` > 10,800 or < min, min <= `warning_lead_s`); generator value `uint.MaxValue` gives 6,000,000 ms; integer ms math only, no double

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Simulation/StormRescheduleLiveTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-083-storm-interval-ms.md`, `production/epics/game-data-and-tuning/story-060-change-applies-next-tick.md`
- Unlocks: story 085
