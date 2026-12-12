# Story 014: `ISaveWriter` and `ISavePartWriter<T>` in `StarHaul.Simulation`, with no double method and no reference to Persistence

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R1)
**Requirement**: `TR-save-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Owners write their part directly from immutable snapshot buffers to `ISaveWriter`, a narrow interface in `StarHaul.Simulation` (begin/end object and array, member name, `Int64`, `Int32`, `Bool`, `String`, `Null`); there is no double method because format 1 holds none.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in an engine-free assembly (`noEngineReferences: true`).

**Control Manifest Rules (this layer)**:
- Required: `StarHaul.Simulation` holds `SaveModel`, `SaveDocument`, `ISaveWriter`; the store, serializer and writer live in `StarHaul.Persistence`.
- Forbidden: never add a double method to `ISaveWriter` while the format holds no double.
- Forbidden: never let a serializer library type appear in an interface.

---

## Acceptance Criteria

*From ADR-0015 Key Interfaces and Implementation Guidelines:*

- [ ] `ISaveWriter` declares `BeginObject`, `EndObject`, `BeginArray`, `EndArray`, `Name(string)`, `Name(long)`, `Int64`, `Int32`, `Bool`, `String` and `Null` and nothing that takes or returns a `double` or `float`, and `StarHaul.Simulation` does not reference `StarHaul.Persistence` (an EditMode test reads the assembly definitions and fails if it does, or if the interface gains a floating-point member).

---

## Implementation Notes

*Derived from ADR-0015 D5, Key Interfaces:*

`ISavePartWriter<TSnapshot>` is `void Write(in TSnapshot s, ISaveWriter w)`: pure, reads only its snapshot. `Name(long key)` writes a keyed-part key as an invariant decimal string. The interface carries doc comments; no library type appears in a signature.

---

## Out of Scope

- Story 015 and 016: the implementation over `JsonTokenWriter`.
- The per-system part writers (each owner's epic and `save-and-load`).

---

## Files

- `StarHaul/Assets/Scripts/Simulation/Save/ISaveWriter.cs`
- `StarHaul/Assets/Scripts/Simulation/Save/ISavePartWriter.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveWriterInterfaceTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: ISaveWriter declares exactly the listed members, none with double or float, and StarHaul.Simulation does not reference StarHaul.Persistence.
  Given: the compiled ISaveWriter and ISavePartWriter<T> types and the StarHaul.Simulation .asmdef file
  When: an EditMode test reflects over the interface members and parses the asmdef references
  Then: ISaveWriter's members are exactly BeginObject, EndObject, BeginArray, EndArray, Name(string), Name(long), Int64, Int32, Bool, String, Null; no parameter or return type is double, float or decimal; the Simulation asmdef lists no Persistence reference (by name or GUID)
  Edge cases: a fixture interface with an added Double(double) member makes the check fail; a GUID-form reference is resolved and caught

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveWriterInterfaceTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-011-save-root-name-constants-guard.md`
- Unlocks: `production/epics/persistence-store/story-015-json-save-writer-int64-digit-loop.md`
