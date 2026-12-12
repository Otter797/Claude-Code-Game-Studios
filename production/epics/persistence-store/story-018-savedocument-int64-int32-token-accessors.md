# Story 018: `SaveDocument.TryGetInt64` and `TryGetInt32` read integers from token digits, never through a double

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
**ADR Decision Summary**: `StrictJsonReader` keeps each number as its token text; `SaveDocument` gains `TryGetInt64` and `TryGetInt32` that build the value from the digits with an overflow check, never through `double` or a culture-aware parse. A token with a fraction, an exponent or out of range in an integer field is Malformed. Unsigned words are read with `unchecked((ulong)l)`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: int64 values are read by `SaveDocument.TryGetInt64` from token digits.
- Forbidden: never call `double.Parse`, `long.Parse` with a culture, `Convert.ToInt64(double)` or `ToString()` on a number in save code.

---

## Acceptance Criteria

*From ADR-0015 D5 and GDD R1:*

- [ ] `TryGetInt64` returns the exact value for `9223372036854775807`, `-9223372036854775808` and `9007199254740993` (2^53 + 1), and returns false (Malformed) for `1.0`, `1e3`, `9223372036854775808`, an empty token and a token with a leading plus or a separator; `TryGetInt32` returns false for any value outside the `int` range.

---

## Implementation Notes

*Derived from ADR-0015 D5:*

`SaveDocument` is created by the `save-and-load` epic (framing, migrations). If it does not exist when this story starts, create only the node type needed here and note the overlap in the story's close-out; do not design the framing. Accessors parse the token's characters directly with checked arithmetic.

---

## Out of Scope

- `SaveDocument` framing, `formatVersion`, migrations, retired ids (`save-and-load` epic).
- Treating a duplicate key as inconsistent (done by the reader, ADR-0004 D3).

---

## Files

- `StarHaul/Assets/Scripts/Simulation/Save/SaveDocument.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveDocumentIntegerTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: TryGetInt64 returns exact values for extremes and 2^53 + 1 and false for non-integer or out-of-range tokens; TryGetInt32 returns false outside the int range.
  Given: SaveDocument instances parsed from fixtures holding single number tokens
  When: TryGetInt64 / TryGetInt32 are called on each
  Then: 9223372036854775807, -9223372036854775808, 9007199254740993 return true with the exact long; 1.0, 1e3, 9223372036854775808, empty, +1, 1_000 return false (Malformed); TryGetInt32 on 2147483648 and -2147483649 returns false and on 2147483647 / -2147483648 returns true
  Edge cases: -9223372036854775809 false; -0 behaviour defined; leading zeros (007) behaviour defined; run under de-DE identical

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveDocumentIntegerTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`; the `game-data-and-tuning` epic's `StrictJsonReader` story (not yet written, so no path)
- Unlocks: `production/epics/persistence-store/story-027-culture-invariant-write-test.md`, `production/epics/persistence-store/story-043-load-and-wait-read-order-no-timeout.md`

## Open Questions

- `SaveDocument` is listed in this epic's Overview as part of the `save-and-load` framing, but ADR-0015 D5 puts its integer accessors in this write. Which epic creates the type first is for the producer to order.
