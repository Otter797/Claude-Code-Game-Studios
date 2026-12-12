# Story 019: An architecture test bans double, culture-aware number calls and JSON libraries from save code

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R1)
**Requirement**: `TR-save-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: No save code may call `double.Parse`, `long.Parse` with a culture, `Convert.ToInt64(double)` or `ToString()` on a number; Newtonsoft, `JsonUtility` and `System.Text.Json` are never referenced by Persistence, Simulation or Core for saves.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `com.unity.nuget.newtonsoft-json` 3.2.2 is present as a transitive dependency of a tooling package; it must not be referenced.

**Control Manifest Rules (this layer)**:
- Forbidden: `Newtonsoft.Json.*`, `JsonUtility` and `System.Text.Json` are never referenced by Persistence, Simulation or Core for saves.
- Forbidden: never pass a 64-bit save value through `double`; never call `double.Parse`, culture `long.Parse`, `Convert.ToInt64(double)` or `ToString()` on a number in save code.

---

## Acceptance Criteria

*From ADR-0015 Implementation Guidelines:*

- [ ] An EditMode test scans every `.cs` file under `StarHaul/Assets/Scripts/Persistence/` and the save types in `StarHaul/Assets/Scripts/Simulation/` (files whose name starts with `Save`), plus the `.asmdef` references of the Persistence, Simulation and Core assemblies, and fails when a source file contains any of the texts `Newtonsoft`, `JsonUtility`, `System.Text.Json`, `double.Parse`, `Convert.ToInt64(`, `Convert.ToDouble(`, `long.Parse(` with a culture argument (`CultureInfo`), or `.ToString(` on a numeric value, or when an asmdef references an assembly named `Newtonsoft.Json*`; a seeded violation in a test fixture (a source string for each pattern) makes it fail (the test is watched failing first).

---

## Implementation Notes

*Derived from ADR-0015 Implementation Guidelines and the project's existing EditMode architecture scans (ADR-0005 D7 scans Simulation for banned APIs):*

Follow the same scan approach as the other architecture tests; keep the banned list in one place. Per `.claude/rules/test-standards.md`, run the test against a deliberately violating fixture and see it fail before trusting it.


Scanned files and patterns (2026-12-12 revision): the file set is the Persistence assembly's folder and the Simulation save types; the exact texts are the ADR-0015 Implementation Guidelines' bans (`double.Parse`, `long.Parse` with a culture, `Convert.ToInt64(double)`, `ToString()` on a number) and its Newtonsoft, `JsonUtility` and `System.Text.Json` bans. The scan is text-based on source with comments and string literals stripped first (so a comment that mentions a banned name does not fail it); any `.ToString(` call in the scanned files is reported as a violation unless it appears on the test's single allow-list (empty at the start; add a name only with a stated reason, for example a `StringBuilder` or an enum name). Keep the banned list in one place. The scan source list lives next to the test so it can grow with the folders.
---

## Out of Scope

- Story 014: the interface-level no-double check.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Persistence/SaveCodeBannedApiTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: EditMode scan of Persistence sources, Simulation `Save*` files and the Persistence/Simulation/Core asmdef references fails on `Newtonsoft`, `JsonUtility`, `System.Text.Json`, `double.Parse`, `Convert.ToInt64(`, `Convert.ToDouble(`, `long.Parse(` with `CultureInfo`, any `.ToString(` not on the allow-list, or an asmdef reference to `Newtonsoft.Json*`; a seeded violation per pattern makes it fail.
  Given: the scan source list next to the test; one banned list; comments and string literals stripped before matching; empty `.ToString(` allow-list
  When: the scan runs on the real folders, then on fixture source strings (one per pattern) and a fixture asmdef referencing `Newtonsoft.Json`
  Then: real code: zero violations; each fixture string: exactly the matching violation reported with file and pattern; fixture asmdef: violation
  Edge cases: banned name only in a comment or string literal passes; asmdef references written as `GUID:` resolved to assembly names before matching; `long.Parse(` without culture still caught by its own rule if banned; scan fails if a listed folder is missing (no silent zero-file pass). Note: AC says "`.ToString(` on a numeric value"; the spec follows the notes' rule (any `.ToString(` unless allow-listed) since a text scan cannot know types

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveCodeBannedApiTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-015-json-save-writer-int64-digit-loop.md`, `production/epics/persistence-store/story-018-savedocument-int64-int32-token-accessors.md`
- Unlocks: None
