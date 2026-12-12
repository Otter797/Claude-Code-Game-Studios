# Story 068: Live requests naming a layout or its spots are refused

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Sequencing**: after `session-and-authority` provides what AC70 tests. The GDD's provisional note is stale: that design doc was Approved on 2026-11-30 (unblocked 2026-12-12)
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-012`, `TR-data-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Layout records are restart-only rules data written only by `LayoutBake`; a live request naming one gets `layout_is_fixed`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Forbidden: hand-editing a layout record or baking automatically

---

## Acceptance Criteria

*From GDD AC 70:*

- [ ] **GIVEN** a Ready catalog, **WHEN** a live request names `layout.valley` or one of its spots, **THEN** it is refused with a layout-is-fixed result, logged once, and the revision is unchanged. *(Logic; R1, R12)*

---

## Implementation Notes

*Derived from ADR-0004 D6/D8:* reuses story 067's refusal path.

---

## Out of Scope

- Layout bake and CI re-bake (owner epics).

---

## Files

- `StarHaul/Assets/Scripts/Core/Catalog/CatalogRevisionBuilder.cs`
- `StarHaul/Assets/Tests/EditMode/Authority/LayoutIsFixedTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a Ready catalog, WHEN a live request names layout.valley or one of its spots, THEN it is refused with a layout-is-fixed result, logged once, and the revision is unchanged.
  Given: Ready catalog from the test factory containing layout.valley with at least one spot record (layout.valley.spot.*); capturing log sink; tick stub
  When: [TestCase] (a) request naming layout.valley; (b) request naming a layout.valley.spot.* record; each queued and the tick runs
  Then: result == layout_is_fixed; exactly one log event; revision number and fingerprint unchanged
  Edge cases: a request for a nonexistent layout spot id is refused (not crash) and does not create a revision

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/LayoutIsFixedTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-067-limits-are-fixed.md`, `production/epics/game-data-and-tuning/story-020-layout-numbers-checks.md`
- Unlocks: None
