# Story 055: `LoadAndWait` median is under 1,000 ms for a 2,000-piece save in a built player (AC 25)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (F3, AC 25)
**Requirement**: `TR-save-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0007: Reference Machine and Performance Budgets (with ADR-0015 Performance Implications)
**ADR Decision Summary**: `LoadAndWait` median under 1,000 ms for a 2,000-piece save of the previous format, measured in a built player on the reference machine (i9-10850K, RTX 5060 Ti, 64 GB, Windows 11 Pro), not the editor. Load is one file read, a single-pass parse and a `SaveDocument` build.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Timing uses `Stopwatch` timestamps inside the player (load budgets, ADR-0007). Not in the CI suite.

**Control Manifest Rules (this layer)**:
- Guardrail: `LoadAndWait` median under 1,000 ms, 2,000-piece save, previous format.
- Required: every performance AC is measured on the reference machine in the build type the AC names; evidence records CPU, GPU, RAM, OS, drive, build type, resolution.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 25:*

- [ ] GIVEN the 2,000-piece test save at format 1 (the only format that exists; the previous-format clause waits for format 2) on the reference machine, WHEN `LoadAndWait()` runs 5 times on a warm cache, THEN the median is under 1,000 ms (read, reconcile, parse, check ids, build the model; scene spawning excluded; the migrate step is a no-op at format 1), measured in a built player, not the Editor.

---

## Implementation Notes

*Derived from AC 25 and ADR-0007:*

At the time of this epic the store's part of the measured path is read, reconcile and parse into `SaveDocument`; migrate, ids check and model build are `save-and-load`'s. Run the measurement once with the store's part alone (record it), and again when `save-and-load` completes the path, so the full AC is closed by the later run. Store the 2,000-piece sample under `StarHaul/Assets/Tests/`.


Which save (2026-12-12 revision): format 1 is the first format, so no "previous format" save exists. The measurement uses the 2,000-piece format 1 sample stored under `StarHaul/Assets/Tests/Samples/Save/2000-piece.save.json`; it already exercises read and parse, and migration costs nothing. When format 2 ships, the same test is re-run on a format 1 save so the migrate step is counted, which is what GDD AC 25's "previous format" asks; that re-run is picked up by the format 2 story, not here.
---

## Out of Scope

- Story 054: file size.
- Migrations, ids check and model build timing (`save-and-load`).

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Persistence/LoadAndWaitPerfTests.cs`
- `StarHaul/Assets/Tests/Samples/Save/2000-piece.save.json`
- `production/qa/evidence/load-and-wait-perf.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With the 2,000-piece format 1 test save on the reference machine, `LoadAndWait()` run 5 times on a warm cache has median < 1,000 ms (read, reconcile, parse, ids check, model build; scene spawning excluded), measured in a built player. (DEFERRED: built player on the reference machine)
  Given: `StarHaul/Assets/Tests/Samples/Save/2000-piece.save.json` copied into the player's save folder; built player on the reference machine; `Stopwatch` around `LoadAndWait()`
  When: one warm-up load, then 5 timed loads
  Then: median of the 5 < 1,000 ms; values and hardware recorded; first run covers the store's part (read, reconcile, parse), rerun when save-and-load completes the path
  Edge cases: Editor timing not accepted; warm-up not counted; previous-format (migrate) run belongs to the format 2 story

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: a documented performance run `production/qa/evidence/load-and-wait-perf.md` with machine details and five timings (not in the CI suite).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-043-load-and-wait-read-order-no-timeout.md`
- Unlocks: None

## Open Questions

- The AC measures migrate, ids check and model build, which are `save-and-load` code. Whether this story closes AC 25 alone or only with that epic is for the lead to decide; the story is written to run twice.
