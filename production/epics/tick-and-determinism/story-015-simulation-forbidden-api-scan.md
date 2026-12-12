# Story 015: An EditMode scan finds no forbidden time, random or hash API in StarHaul.Simulation

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md`
**Requirement**: none — ADR-only infrastructure, no GDD requirement (no registry entry covers the determinism rules of ADR-0005 D7; closest is TR-session-007/008, whose consumers rely on them)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D7, Implementation Guidelines)
**ADR Decision Summary**: Rules never read `UnityEngine.Random`, `System.Random`, `DateTime`, `Stopwatch`, `Environment.TickCount`, `GetHashCode` of a string or object, `Time.*`, or Netcode time; the tick's only time is `TickContext`. An EditMode architecture test scans for them, as ADR-0004's IL scan does.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Follow ADR-0004 D4's IL scan technique (the same scan that enforces the assembly rules); no new engine API is needed.

**Control Manifest Rules (this layer)**:
- Forbidden: `System.Random`, `UnityEngine.Random`, `GetHashCode` (string or object), `DateTime`, `Stopwatch`, `Environment.TickCount`, `Time.*` or Netcode time in rules; an EditMode architecture test scans `StarHaul.Simulation` — ADR-0005 D7, ADR-0013
- Forbidden: never iterate a `Dictionary` or `HashSet` where order can change a result — ADR-0005 D7
- Required: `StarHaul.Simulation` keeps `noEngineReferences: true` — ADR-0004 D4

---

## Acceptance Criteria

*From ADR-0005 Implementation Guidelines (no GDD AC):*

- [ ] An EditMode architecture test fails when `StarHaul.Simulation` contains a call to `System.Random`, `UnityEngine.Random`, `string.GetHashCode`, `object.GetHashCode`, `DateTime`, `Stopwatch`, `Environment.TickCount`, any `UnityEngine.Time` member, or Netcode time, shown by running the scan against a deliberately offending fixture assembly, and passes on the real assembly.

---

## Implementation Notes

*Derived from ADR-0005 Implementation Guidelines and ADR-0004 D4:*

Scan compiled IL (as ADR-0004's test does), not source text, so aliases and `using static` cannot hide a call. Keep the forbidden list in one constant file so a later amendment changes one place. The scan covers the compiled Simulation assembly only; Authority and Presentation may read real time (P1 reads `Time.realtimeSinceStartupAsDouble`).

---

## Out of Scope

- The no-`FixedUpdate`/second-PlayerLoop-entry scan: story 032.
- The ADR-0004 assembly-reference IL scan itself: `game-data-and-tuning`.
- Dictionary/HashSet iteration order (a review rule, not scanned here).

---

## Files

- `StarHaul/Assets/Tests/EditMode/Architecture/SimulationForbiddenApiTests.cs`
- `StarHaul/Assets/Tests/EditMode/Architecture/Fixtures/` (the offending fixture assembly or source)

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: An EditMode architecture test fails when StarHaul.Simulation contains a call to System.Random, UnityEngine.Random, string.GetHashCode, object.GetHashCode, DateTime, Stopwatch, Environment.TickCount, any UnityEngine.Time member, or Netcode time, shown by running the scan against a deliberately offending fixture assembly, and passes on the real assembly.
  Given: the IL scanner with the forbidden list in one constant file; a test-only fixture assembly containing one method per forbidden item (one call each); the compiled StarHaul.Simulation assembly
  When: the scanner runs on the fixture assembly, then on StarHaul.Simulation
  Then: on the fixture it reports a violation for every forbidden item (one assertion per item, naming the item and the offending method); on StarHaul.Simulation it reports zero violations
  Edge cases: a call reached through `using static` or an alias is still caught (IL, not source); a constrained/virtual call to GetHashCode on a struct is caught; DateTime.UtcNow and Stopwatch.GetTimestamp both caught; Environment.TickCount64 caught; Netcode time read as any reference to Unity.Netcode.NetworkTime or NetworkTimeSystem (confirm the member list with the author); Authority and Presentation assemblies are not scanned

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Architecture/SimulationForbiddenApiTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: None
