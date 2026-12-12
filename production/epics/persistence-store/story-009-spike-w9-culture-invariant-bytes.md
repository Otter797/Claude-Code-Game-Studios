# Story 009: Spike W9 — writer and reader give byte-identical files and identical values under `de-DE` and `tr-TR`

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R1, OQ17)
**Requirement**: `TR-save-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The serializer is ADR-0004's `StrictJsonReader` plus a streaming token writer extended for int64, with integers emitted by the writer's own digit loop and read from token digits; no double and no culture-aware call.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Run in an IL2CPP release player and in the editor. Also ADR-0013 Verification 1.

**Control Manifest Rules (this layer)**:
- Required: every 64-bit value is a C# `long` and a plain JSON integer literal, invariant culture.
- Forbidden: never pass a 64-bit save value through `double` or write it as a string.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 Verification Required, item W9 (ADR-0013 Verification 1):*

- [ ] A writer and reader built on the `StrictJsonReader` and a token writer with an int64 path produce byte-identical files and identical values with `CurrentCulture` and `CurrentUICulture` set to `de-DE` and `tr-TR` on both threads, with every int64 field at `long.MaxValue`, `long.MinValue` and 2^53 + 1, and a generator word above 2^63.

---

## Implementation Notes

*Derived from ADR-0015 D5 and W9:*

Spike over the `game-data-and-tuning` epic's `StrictJsonReader` and `JsonTokenWriter` (or a throwaway copy if they are not yet built; say which in the record). Write the same fixture under `en-US`, `de-DE` and `tr-TR`, set on the main thread and on the writer thread, and compare bytes. A generator word above 2^63 is stored as `unchecked((long)u)` and read back as `unchecked((ulong)l)`. Record the result in the shared spike record.

---

## Out of Scope

- Story 015: the product int64 digit loop.
- Story 027: the AC 44 EditMode test through the real writer thread.

---

## Files

- `StarHaul/Assets/Spikes/SaveWritePath/` (throwaway spike code)
- `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Writer and reader give byte-identical files and identical values under de-DE and tr-TR, with int64 fields at extremes and a generator word above 2^63.
  Given: a writer on the token writer with its int64 path and a reader on StrictJsonReader; a fixture with every int64 field at long.MaxValue, long.MinValue and 9007199254740993, and a ulong generator word 0x8000000000000001 written as unchecked((long)u)
  When: the fixture is written and read back with CurrentCulture and CurrentUICulture set to en-US (baseline), de-DE and tr-TR on both the main and writer threads, in the IL2CPP player and the editor
  Then: the de-DE and tr-TR files are byte-identical to the en-US file; every read-back value equals the fixture; the generator word reads back to the same ulong bit pattern
  Edge cases: culture restored after each run; dotted/dotless I in tr-TR in member names; no digit grouping or decimal separator appears in any number token

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: documented spike record (W9 section, IL2CPP and editor) in `docs/architecture/spikes/<run-date>-save-write-path-w1-w9.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: the `game-data-and-tuning` epic's `StrictJsonReader` and `JsonTokenWriter` stories (not yet written, so no path; say which build was used in the spike record)
- Unlocks: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
