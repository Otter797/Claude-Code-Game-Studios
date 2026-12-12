# Story 016: `JsonSaveWriter` output is UTF-8 without BOM, LF, two-space indented, with JSON string escaping

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R1)
**Requirement**: `TR-save-001`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Output is one human-readable JSON document in UTF-8 without BOM, LF line endings and two-space indentation; strings are written by the writer's own UTF-8 and JSON escape loop.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#.

**Control Manifest Rules (this layer)**:
- Required: output is UTF-8 without BOM, LF, deterministic member and key order.
- Forbidden: `Newtonsoft.Json.*`, `JsonUtility` and `System.Text.Json` are never referenced for saves.

---

## Acceptance Criteria

*From ADR-0015 D5 (Output form):*

- [ ] A document written through `ISaveWriter` starts with no byte-order mark, uses only `\n` line endings (also under a `\r\n` environment), indents with two spaces per level, and escapes quotes, backslashes, control characters and non-ASCII text so that the bytes read back as the same string through `StrictJsonReader`.

---

## Implementation Notes

*Derived from ADR-0015 D5:*

The writer writes bytes into a reused buffer; strings go through its own UTF-8 plus escape loop (no `Encoding.GetBytes` allocation in steady state). Round-trip with the reader from the `game-data-and-tuning` epic.

---

## Out of Scope

- Story 017: member and key ordering.
- Story 015: integers.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/JsonSaveWriter.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/JsonSaveWriterLayoutTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A document written through ISaveWriter has no BOM, only \n line endings, two-space indentation, and string escaping that round-trips through StrictJsonReader.
  Given: a JsonSaveWriter and a document with nested object/array three levels deep and strings containing ", \, \u0001, \t, "é", "日本", and an emoji (surrogate pair)
  When: the document is written to bytes and read back with StrictJsonReader
  Then: the first bytes are not EF BB BF; no 0x0D byte appears; each nesting level indents by exactly two more spaces; every string reads back ordinally equal to the input
  Edge cases: empty string; empty object and empty array; Environment.NewLine is \r\n on Windows yet no \r is emitted; lone surrogate handling defined and asserted

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/JsonSaveWriterLayoutTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-015-json-save-writer-int64-digit-loop.md`
- Unlocks: `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`
