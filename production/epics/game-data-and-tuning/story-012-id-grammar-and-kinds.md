# Story 012: Id grammar, kinds and limits/layout ids (check 2)

> **Epic**: Game Data & Tuning
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: not started

## Context

**GDD**: `design/gdd/game-data-and-tuning.md`
**Requirement**: `TR-data-001`, `TR-data-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0004: Game Data Catalog — Format, Bootstrap, Assemblies, Layout Bake
**ADR Decision Summary**: Ids are stable strings validated in `StarHaul.Core`; a new kind is a GD&T change first. FNV-1a 64 is the string-id hash (ADR-0005 D6) and is out of scope here.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; no engine API.

**Control Manifest Rules (this layer)**:
- Required: every validator rule has an EditMode test using factory-built `DataFile`s
- Required: ids are stable strings; spot ids obey R2's six-segment limit

---

## Acceptance Criteria

*From GDD AC 2:*

- [ ] **GIVEN** definitions with the ids `Ore.Cobalt`, `ore..cobalt`, `ore`, `ore.`, `ore._x`, `9ore.x`, `foo.bar` (unknown kind), `ore.a.b.c.d.e.f` (7 segments), `ore.cöbalt`, ` ore.cobalt` and a 65-character id (`ore.` followed by 61 `a`), **WHEN** validated, **THEN** each gives one check-2 record; **AND** `ore.cobalt`, `ore.a.b.c.d.e` (6 segments) and a 64-character id (`ore.` followed by 60 `a`) pass; **AND** the record ids `limits.ore` and `limits.holdable` pass while `limits.` gives a check-2 record; **AND** the later-tier ids `good.alloy`, `boss.titan`, `dest.rock.near`, `upgrade.ship.tanks`, `item.seed.rootbulb` and `creature.guard.warden` pass, while `seed.rootbulb`, `guard.warden` and `valley.spot.rock.07` each give a check-2 record (unknown kind); **AND** `layout.valley`, `layout.valley.spot.rock.07` and `layout.rock.near.a` pass while `layout.` gives a check-2 record. *(Logic; R2)*

---

## Implementation Notes

*Derived from ADR-0004 D1/D6:*

The kind list and grammar come from GDD R2 (read it by heading); the example ids above are the boundary cases. Layout records use `layout.<place>...`; spot ids `layout.valley.spot.<material>.<nn>` fall under the six-segment limit. One check-2 record per bad id.

---

## Out of Scope

- Story 013: duplicate ids across assets. Story 023: retired ids.

---

## Files

- `StarHaul/Assets/Scripts/Core/Ids/IdGrammar.cs`, `Validation/IdCheck.cs`
- `StarHaul/Assets/Tests/EditMode/Core/IdGrammarTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Id grammar and kinds (check 2). (parameterised, one case per id)
  Given: factory-built definitions/records with each id listed in AC 2
  When: validated
  Then: each of Ore.Cobalt, ore..cobalt, ore, ore., ore._x, 9ore.x, foo.bar, ore.a.b.c.d.e.f, ore.cöbalt, " ore.cobalt", "ore."+61 a (65 chars), limits., seed.rootbulb, guard.warden, valley.spot.rock.07, layout. gives exactly one check-2 record; ore.cobalt, ore.a.b.c.d.e, "ore."+60 a (64 chars), limits.ore, limits.holdable, good.alloy, boss.titan, dest.rock.near, upgrade.ship.tanks, item.seed.rootbulb, creature.guard.warden, layout.valley, layout.valley.spot.rock.07, layout.rock.near.a give zero records
  Edge cases: 64 vs 65 length boundary; 6 vs 7 segment boundary; trailing whitespace "ore.cobalt "

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: `StarHaul/Assets/Tests/EditMode/Core/IdGrammarTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/game-data-and-tuning/story-004-tuning-value-range-boundaries.md`
- Unlocks: stories 013, 015, 016, 023
