# Story 027: CI script — retired list is append-only against git history

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: CI-only check (b): the retired list is append-only against the merge base (git diff).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: A CI script, not engine code; it reads git history.

**Control Manifest Rules (this layer)**:
- Required: automated tests run on every push and PR; no merge if they fail (`.claude/docs/coding-standards.md` CI rules)

---

## Acceptance Criteria

*From GDD AC 9b:*

- [ ] **GIVEN** a commit whose retired list has one line removed, and another whose retired list has one line changed, compared with the parent commit, **WHEN** the CI retired-list script runs, **THEN** it fails for both and passes for a commit that only appends a line. *(Integration, CI script reading git history; R14)*

---

## Implementation Notes

*Derived from ADR-0004 D5:* test the script against a scratch git repository created in the test, never against this repository's history. The CI workflow wiring is the devops epic's if one exists; this story ships the script and its test.

---

## Out of Scope

- Story 026: released-ids check. CI workflow configuration beyond calling the script.

---

## Files

- `tools/ci/check-retired-ids-append-only.sh` (or `.ps1`)
- `StarHaul/Assets/Tests/EditMode/DataValidation/RetiredListAppendOnlyTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The CI retired-list script fails for a commit removing a line and for one changing a line, and passes for an append-only commit.
  Given: a scratch git repository created by the test in a temp folder (never this repository), with a parent commit holding a 3-line retired list; three child commits: line removed, line changed, line appended
  When: the CI retired-list script runs against each child vs its parent
  Then: removed -> non-zero exit naming the removed line; changed -> non-zero exit naming the changed line; appended -> exit 0
  Edge cases: first commit with no parent passes; whitespace-only change to a line fails; temp repo is deleted in teardown

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: `StarHaul/Assets/Tests/EditMode/DataValidation/RetiredListAppendOnlyTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-023-retired-ids-checks.md`
- Unlocks: story 028
