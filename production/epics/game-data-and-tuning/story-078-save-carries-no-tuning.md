# Story 078: A save carries no tuning or revision; a differing `writtenBy` changes nothing

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0002: Persistence (with ADR-0004)
**ADR Decision Summary**: One versioned save; the save carries no tuning; at most the fingerprint appears in `writtenBy`; no rule reads it.
**ADR Version**: 2026-11-26

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# with a spy save store; ADR-0004 Knowledge Risk is HIGH, ADR-0002's own risk applies to the store itself, which is not built here.

**Control Manifest Rules (this layer)**:
- Required: the Simulation produces and consumes a plain `SaveModel`; collections keyed by stable string ids
- Forbidden: storing tuning or revision in a save

---

## Acceptance Criteria

*From GDD AC 40:*

- [ ] **GIVEN** a session at revision 3 and a spy save store, **WHEN** a save is written, **THEN** the saved model contains no tuning key and no revision, and a fingerprint appears at most in `writtenBy`; **AND** a load whose `writtenBy` fingerprint differs from the session's gives a loaded model field-for-field equal to the same save loaded with a matching fingerprint (no rule reads it); **AND WHEN** that save is loaded inside the same session, **THEN** the session's live values are unchanged. *(Logic; R12 step 6)*

---

## Implementation Notes

*Derived from ADR-0002 and ADR-0004 D7:* the `SaveModel`/`SaveDocument` types belong to the persistence epic; use their fakes or minimal stand-ins and flag hand-over.

---

## Out of Scope

- The store, serializer and writer (persistence epic).

---

## Files

- `StarHaul/Assets/Tests/EditMode/Authority/SaveCarriesNoTuningTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: GIVEN a session at revision 3 and a spy save store, WHEN a save is written, THEN the saved model contains no tuning key and no revision and a fingerprint appears at most in writtenBy; a load with a differing writtenBy fingerprint equals, field for field, the same save loaded with a matching one; loading it in the same session leaves live values unchanged.
  Given: catalog at revision 3 (live changes applied); minimal SaveModel/SaveDocument stand-ins; spy save store capturing the serialized document
  When: (1) a save is written; (2) the captured save is loaded twice, once with writtenBy fingerprint altered and once matching; (3) the save is loaded inside the same session
  Then: (1) serialized document contains no tuning set key, no definition numeric field override and no revision number; a fingerprint string occurs only under writtenBy (0 or 1 occurrence); (2) both loaded models are field-for-field equal; (3) every live tuning value and the revision number equal those before the load
  Edge cases: save at revision 1 is byte-identical in content (except timestamps excluded by the stand-in) to save at revision 3 for the same game state

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Authority/SaveCarriesNoTuningTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Open Questions

- AC40 needs `SaveModel` and `writtenBy` from the persistence epic; if its stories are not written when this one is picked up, stand-ins are needed.

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-039-catalog-immutable-revisions.md`, `production/epics/game-data-and-tuning/story-034-golden-fingerprint-canonical-bytes.md`
- Unlocks: None
