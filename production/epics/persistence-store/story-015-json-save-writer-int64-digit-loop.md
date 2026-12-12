# Story 015: `JsonSaveWriter` writes every int64 as a plain integer literal by its own digit loop

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R1)
**Requirement**: `TR-save-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: `JsonSaveWriter` implements `ISaveWriter` over ADR-0004's `JsonTokenWriter` extended with an int64 path; integers are emitted by the writer's own digit loop into the reused byte buffer (no `ToString`, no culture, no allocation). Unsigned words are written as `unchecked((long)u)`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Reuses `JsonTokenWriter` from the `game-data-and-tuning` epic. Allocation measured with `ProfilerRecorder` or `GC.GetTotalMemory` deltas.

**Control Manifest Rules (this layer)**:
- Required: every 64-bit value is a `long` and a plain JSON integer literal, invariant culture.
- Required: int64 values are written by the writer's own digit loop.
- Forbidden: no `ToString()` on a number, no `double`, in save code.

---

## Acceptance Criteria

*From GDD R1 and ADR-0013 number rules:*

- [ ] `Int64` and `Int32` write `long.MaxValue`, `long.MinValue`, `0`, a negative value and 2^53 + 1 as plain JSON integer literals (no quotes, no exponent, no fraction, no separator), unsigned words written as `unchecked((long)u)` appear as the long bit pattern, and writing a value allocates 0 bytes once the buffer is sized.

---

## Implementation Notes

*Derived from ADR-0015 D5:*

Extend (or wrap) the `game-data-and-tuning` epic's `JsonTokenWriter`; if that story lacks the int64 path, the extension is part of this story. `long.MinValue` has no positive counterpart: the digit loop must not negate it.

---

## Out of Scope

- Story 016: string escaping, UTF-8 and layout.
- Story 027: the culture test.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/JsonSaveWriter.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/JsonSaveWriterIntegerTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Int64 and Int32 write extreme and ordinary values as plain JSON integer literals, unsigned words appear as their long bit pattern, and writing allocates 0 bytes once the buffer is sized.
  Given: a JsonSaveWriter with a pre-sized buffer
  When: Int64 writes long.MaxValue, long.MinValue, 0, -42, 9007199254740993 and unchecked((long)0x8000000000000001UL); Int32 writes int.MinValue and int.MaxValue; then 1,000 further Int64 writes run between GC.GetAllocatedBytesForCurrentThread readings
  Then: tokens are exactly 9223372036854775807, -9223372036854775808, 0, -42, 9007199254740993, -9223372036854775807, -2147483648, 2147483647 with no quote, exponent, fraction or separator; the allocation delta is 0
  Edge cases: long.MinValue (no negation overflow); single digit; run under de-DE gives identical bytes

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/JsonSaveWriterIntegerTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-014-isavewriter-interface-in-simulation.md`; the `game-data-and-tuning` epic's `JsonTokenWriter` story (not yet written, so no path)
- Unlocks: `production/epics/persistence-store/story-016-json-save-writer-utf8-strings-and-layout.md`, `production/epics/persistence-store/story-017-deterministic-member-and-key-order.md`, `production/epics/persistence-store/story-027-culture-invariant-write-test.md`
