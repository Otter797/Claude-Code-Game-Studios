# Story 033: TickContext and TickOutcome carry the tick index, rate and world-step seam, and RunTick takes no frame dt

> **Epic**: Tick & Determinism
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/session-and-authority.md` (R6)
**Requirement**: `TR-session-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0005: Simulation Tick — Entry Point, Fixed Tick Order and Determinism Primitives (D3, D5, Key Interfaces)
**ADR Decision Summary**: One tick is one call to `TickSequencer.RunTick(in TickContext)`. `TickContext` carries the tick index (int64, counted from session start), `tick_dt_s` and `tick_rate_hz` (fixed for the session: `restart` apply), and the world-step seam `IWorldStep` (`SyncForQueries()`, `Step(double dt)`); the tick's only time is `TickContext`.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C# in `StarHaul.Simulation` (`noEngineReferences: true`); no engine API. Names are provisional until the tick-driver story (ADR-0005 Key Interfaces: "the shapes are the contract").

**Control Manifest Rules (this layer)**:
- Required: `TickSequencer.RunTick(in TickContext)` takes no frame `dt` — ADR-0005 D3, D5
- Required: `StarHaul.Simulation` keeps `noEngineReferences: true` — ADR-0004 D4
- Required: clocks, counters and ids are `long`/`int` — ADR-0005 D7

---

## Acceptance Criteria

*From ADR-0005 D3 and Key Interfaces (no GDD AC):*

- [ ] `TickContext` exposes `TickIndex` (`long`), `TickRateHz` (`int`), `TickDtS` (`double`, equal to `1.0 / TickRateHz`) and `World` (`IWorldStep`), is constructed once per tick with the tick index counting up by 1 from the session's start value, and `RunTick` has no parameter for a frame duration; `TickOutcome` carries a `StateChanged` flag.

---

## Implementation Notes

*Derived from ADR-0005 D3 and Key Interfaces:*

```csharp
public readonly struct TickContext { long TickIndex; int TickRateHz; double TickDtS; IWorldStep World; }
public interface IWorldStep { void SyncForQueries(); void Step(double tickDtS); }
public sealed class TickSequencer { public TickOutcome RunTick(in TickContext ctx); }
```

`IWorldStep` is implemented in Authority by ADR-0008 (`network-session-and-physics`); a fake stands in here. Test with reflection that no `RunTick` parameter is a `float`/`double` frame time other than the context.

---

## Out of Scope

- Stories 034 and 035: the call order inside `RunTick`.
- `PhysicsWorldStep`: `network-session-and-physics`.

---

## Files

- `StarHaul/Assets/Scripts/Simulation/Tick/TickContext.cs`
- `StarHaul/Assets/Scripts/Simulation/Tick/TickOutcome.cs`
- `StarHaul/Assets/Scripts/Simulation/Tick/IWorldStep.cs`
- `StarHaul/Assets/Scripts/Simulation/Tick/TickSequencer.cs`
- `StarHaul/Assets/Tests/EditMode/Simulation/TickContextTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: TickContext exposes TickIndex (long), TickRateHz (int), TickDtS (double, equal to 1.0 / TickRateHz) and World (IWorldStep), is constructed once per tick with the tick index counting up by 1 from the session's start value, and RunTick has no parameter for a frame duration; TickOutcome carries a StateChanged flag.
  Given: reflection over TickContext, TickOutcome and TickSequencer; a tick loop driven with a fake IWorldStep and a fake session start index (e.g. 1000 from a fixture)
  When: member types are inspected; then the loop runs three frames yielding 1, 2 and 0 ticks
  Then: TickIndex is long, TickRateHz is int, TickDtS is double, World is IWorldStep; TickOutcome has a bool StateChanged; RunTick's only parameter is `in TickContext` (no float/double parameter); recorded TickIndex values are 1000, 1001, 1002 (one context per tick, +1 each); TickDtS == 1.0 / TickRateHz exactly at 20, 30, 45 and 60 Hz
  Edge cases: a frame with 0 ticks constructs no context and does not advance the index; start index near long.MaxValue is not required (not in criterion); start value other than 0 is honoured

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Simulation/TickContextTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-087-assembly-skeleton-adr-0004-d4.md` (the assemblies)
- Unlocks: `production/epics/tick-and-determinism/story-021-state-change-stops-remaining-ticks.md`, `production/epics/tick-and-determinism/story-034-run-tick-order-in-run.md`, `production/epics/tick-and-determinism/story-035-run-tick-order-home.md`
