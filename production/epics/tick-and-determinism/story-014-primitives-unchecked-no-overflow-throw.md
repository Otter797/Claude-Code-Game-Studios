# Story 014: The primitives never throw on overflow, even when the caller compiles checked

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/session-and-authority.md` (primitives have no GDD of their own)
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism primitives)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D6, Implementation Guidelines)
**ADR Decision Summary**: The primitives are plain C# in `StarHaul.Core` in `unchecked` integer arithmetic only, so wrap-around is defined behaviour in every build setting.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: A project or editor setting that turns on overflow checking (`checked` by default) would make a multiply or add that wraps throw; the explicit `unchecked` in the primitives must hold regardless.

**Control Manifest Rules (this layer)**:
- Required: primitives use `unchecked` arithmetic — ADR-0005 Implementation Guidelines, D6
- Required: clocks, seeds, counters and ids are `long`/`int` — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 Implementation Guidelines (no GDD AC):*

- [ ] The `StarHaul.Core` assembly compiles with overflow checking off (the project's setting; no `checked` compiler option, no file-level `checked` context), and an IL scan of every method of `Pcg32`, `Hash64`, `Fnv1a64` and `SpotJitter32` finds no overflow-checking opcode (`add.ovf`, `add.ovf.un`, `sub.ovf`, `sub.ovf.un`, `mul.ovf`, `mul.ovf.un`, `conv.ovf.*`), so every multiply, add and shift that wraps does so as defined wrap-around arithmetic.

---

## Implementation Notes

*Derived from ADR-0005 D6:*

Put `unchecked` on each arithmetic expression or method body, not on a file-level setting that a project define could change. Run the same test file in the editor; story 016 covers an IL2CPP release player.


Why an IL scan (2026-12-12 revision): a `checked { }` block in the test only changes the test's own arithmetic and does not reach the called primitives, so a wrapping call could never fail it. ADR-0005 D6 and Implementation Guidelines require the primitives to be unchecked integer arithmetic that wraps (defined behaviour in every build setting); the scan is the proof, run in an EditMode test over the compiled `StarHaul.Core` assembly with `Mono.Cecil` or `System.Reflection.Metadata` (the method used by ADR-0004's IL scan; reuse its helper). Add a negative control: a fixture method compiled with `checked` that the scan flags. Keep a small fixed table of wrap inputs (state, `inc`, seeds and ids at `ulong.MaxValue`, `long.MinValue`, `long.MaxValue`) whose expected outputs come from the reference vectors of stories 006 to 013 as supporting checks, not as the criterion.
---

## Out of Scope

- Stories 006 to 013: each primitive's own reference results.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Core/DeterminismPrimitivesCheckedContextTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: `StarHaul.Core` compiles with overflow checking off, and an IL scan of every method of `Pcg32`, `Hash64`, `Fnv1a64`, `SpotJitter32` finds no `add.ovf`, `add.ovf.un`, `sub.ovf`, `sub.ovf.un`, `mul.ovf`, `mul.ovf.un` or `conv.ovf.*` opcode.
  Given: the compiled `StarHaul.Core` assembly and its asmdef/csc settings; the IL-scan helper from ADR-0004's scan (Mono.Cecil or System.Reflection.Metadata)
  When: the EditMode test reads the assembly's compile options and scans every method body (including nested/compiler-generated types, getters, constructors) of the four types
  Then: no `checked` compiler option is set; zero overflow-checking opcodes are found; negative control: a fixture method compiled with `checked` arithmetic in the test assembly is flagged by the same scan
  Edge cases: supporting wrap table (not the criterion) — state, `inc`, seeds and ids at `ulong.MaxValue`, `long.MinValue`, `long.MaxValue` return the expected values from stories 006-013 without throwing; a type with no methods besides fields still scanned (constructors); scan fails loudly if any of the four types is not found (no silent pass)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/DeterminismPrimitivesCheckedContextTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/tick-and-determinism/story-006-pcg32-reference-outputs.md`, `production/epics/tick-and-determinism/story-007-pcg32-next-below.md`, `production/epics/tick-and-determinism/story-009-pcg32-restore-rejects-inconsistent.md`, `production/epics/tick-and-determinism/story-011-hash64-two-round-mix.md`, `production/epics/tick-and-determinism/story-012-fnv1a64-reference-vectors.md`, `production/epics/tick-and-determinism/story-013-spotjitter32.md`
- Unlocks: None
