# Story 013: SpotJitter32 is murmur3 fmix32 of the 32-bit FNV-1a of the id, and its share is h / 2^32

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitive; the one consumer is Home Valley F5, `design/gdd/home-valley.md`)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the primitive; consumer TR-valley-007 belongs to the home-valley epic)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6, `spotjitter32/1`, amended 2026-12-01)
**ADR Decision Summary**: `SpotJitter32(id) = Fmix32(Fnv1a32(id))`: FNV-1a over the id's UTF-8 bytes (32-bit, offset basis `0x811C9DC5`, prime `0x01000193`), then murmur3's `h ^= h >> 16; h *= 0x85EBCA6B; h ^= h >> 13; h *= 0xC2B2AE35; h ^= h >> 16`; the share is `u = h / 2^32`, a double in [0, 1), exact. It draws nothing and has no state.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# unsigned 32-bit arithmetic; no engine call.

**Control Manifest Rules (this layer)**:
- Required: `spotjitter32/1` is used only for Home Valley F5's regrow jitter; any other use, or any change to the constants, is a new name by amendment — ADR-0005 D6 (amended 2026-12-01)
- Forbidden: `GetHashCode` (string or object) in rules — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 D6 and Home Valley F5 (no GDD AC; Home Valley's AC 30 checks the regrow spread, not the primitive):*

- [ ] `SpotJitter32(id)` equals murmur3 `fmix32` applied to the published 32-bit FNV-1a hash of the id's UTF-8 bytes, matching reference vectors copied from the reference sources into the test fixture; the share `h / 2^32` is exactly representable and always in [0, 1); and for the ten ids `layout.valley.spot.rock.00` to `.09`, the spread of their ten shares (max share minus min share) is greater than 0.5.

---

## Implementation Notes

*Derived from ADR-0005 D6 and Home Valley F5 "Why the finalizer":*

Compute in `uint` with `unchecked`; the double share is `h / 4294967296.0`. The ADR gives no published vector for the combined function: derive each stage's vectors from the FNV-1a 32 and murmur3 `fmix32` reference sources and record where they came from in the fixture. The spread check is the property the finalizer exists for (Home Valley F5).

**Spread threshold**: "spread" is defined as max minus min of the ten shares (the ten ids `.00` to `.09`). The 0.5 threshold is not in ADR-0005, ADR-0007 or Home Valley (F5 gives only "about 0.06" for FNV-1a alone, the narrow band the finalizer exists to avoid; Home Valley's AC numbered 30 is a different check). Value chosen 2026-12-12 under the designer's standing approval; provisional, not in any design doc. Ten well-mixed shares span about 0.8 of the range in expectation, and the fixed ten ids give one deterministic value, so the test is not flaky; if the fixed ids happen to give less than 0.5 the owner should change the threshold, not the primitive.

---

## Out of Scope

- Home Valley F5's regrow arithmetic and its ACs: the home-valley epic.
- Story 016: the IL2CPP release-player run.

---

## Files

- `StarHaul/Assets/Scripts/Core/Determinism/SpotJitter32.cs`
- `StarHaul/Assets/Tests/EditMode/Core/SpotJitter32Tests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: `SpotJitter32(id)` = murmur3 `fmix32`(FNV-1a 32 of the id's UTF-8 bytes) matching fixture reference vectors; share `h / 2^32` exactly representable and in [0, 1); spread (max - min) of the shares for `layout.valley.spot.rock.00`..`.09` > 0.5.
  Given: a fixture holding FNV-1a 32 vectors and `fmix32` vectors copied from their reference sources (source cited per vector), plus combined expected values derived from them
  When: each stage and `SpotJitter32` are evaluated on the fixture ids, and on the ten rock ids
  Then: every output equals its expected `uint`; for each output `(double)h / 4294967296.0` multiplied back by 2^32 equals `h` exactly and lies in [0, 1); max share - min share over the ten rock ids > 0.5 (0.5 provisional, chosen 2026-12-12)
  Edge cases: empty id (FNV offset basis through fmix32); non-ASCII id (multi-byte UTF-8, not UTF-16 chars); `h = 0` gives share 0.0; `h = uint.MaxValue` gives share < 1.0; no overflow exception in any case

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/SpotJitter32Tests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-016-primitives-reference-vectors-il2cpp-release.md`
