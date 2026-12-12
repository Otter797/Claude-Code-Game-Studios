# Story 030: The store takes its three tuning values as plain config and applies a change live

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R9, Tuning Knobs)
**Requirement**: `TR-save-009`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Data Catalog Format and Layout Bake (tuning delivery); ADR-0015 D2 (the values the store runs on)
**ADR Decision Summary**: Simulation-side systems receive tuning as plain config values passed in by the Authority layer, every tuning value comes from catalog data, and systems with tuning implement `ITunable<TTuning>.Retune`. The store's values are `note_interval_s`, `replace_retry_count`, `replace_retry_delay_s` (apply: live).
**ADR Version**: 2026-11-30 (ADR-0004); ADR-0015 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#. The `tuning.save_and_load` records are the `game-data-and-tuning` epic's data files.

**Control Manifest Rules (this layer)**:
- Required: tuning is plain config passed in by the Authority layer; every tuning value comes from catalog data.
- Forbidden: never hardcode a gameplay or store value that is tuning.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, Tuning Knobs (`tuning.save_and_load`):*

- [ ] The store reads `note_interval_s` (default 30), `replace_retry_count` (default 3) and `replace_retry_delay_s` (default 0.2) only from a config value passed in (no literal in store code), and a later `Retune` with new values changes the next write's budget and the next note interval without reopening the store.

---

## Implementation Notes

*Derived from the GDD Tuning Knobs table (ranges 5 to 120, 0 to 4, 0.05 to 0.5, all apply live) and ADR-0004 D8:*

Range validation is the catalog validator's (`game-data-and-tuning`). This story only consumes the values; it clamps nothing. The note is requested by Session & Authority on `note_interval_s`; the store exposes the value.

---

## Out of Scope

- The data files and validator rules (`game-data-and-tuning` epic).
- Story 031: the cross-set constraint test.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStoreTuning.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveStoreTuningTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: The store takes note_interval_s, replace_retry_count and replace_retry_delay_s only from passed config and Retune changes the next write's budget and next note interval without reopening.
  Given: a store opened with non-default config (note_interval_s 7, replace_retry_count 1, replace_retry_delay_s 0.35), an injected clock and a fake blocking every Replace
  When: a write runs; then Retune(note_interval_s 12, count 2, delay 0.1) is called and another write runs; the clock is advanced to observe note scheduling
  Then: first write: 2 attempts, delays [0.35]; second write: 3 attempts, delays [0.1, 0.1]; notes fire at 7 s before and 12 s after Retune; the store was not reopened
  Edge cases: Retune during an in-flight write applies to the next write only; defaults (30, 3, 0.2) applied when the config asset holds defaults

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveStoreTuningTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-029-per-write-retry-budget.md`; the `game-data-and-tuning` epic's `tuning.save_and_load` data story (not yet written, so no path)
- Unlocks: `production/epics/persistence-store/story-031-retry-budget-constraint-ci-test.md`
