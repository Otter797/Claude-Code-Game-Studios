# Epic: Save & Load

> **Layer**: Core
> **GDD**: design/gdd/save-and-load.md
> **Architecture Module**: Save & Load
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories save-and-load`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

Save & Load keeps the player's game between sessions: the home they built, what is in each stash, what they carry at home, the storm clock and schedule, the valley's gather spots, their statistics, and the run marker that makes quitting a run count as a death. It is one save document per installation. The GDD's job is to decide what the document holds and who owns each part, what the player is told in every load outcome, what happens to content the game no longer knows, how a player starts over, and the values the store runs on. Pillar 5 (the home is the scoreboard) and Pillar 3 (the stakes are real) are why it exists.

This epic is the Core-layer half of the save work. Per architecture.md's Module Ownership table it owns the `SaveModel` framing, `formatVersion`, the numbered migrations, retired-id handling and the load results. It exposes the per-system mappers' contract and the `LoadAndWait` results, and it consumes the Economy and Valley mappers and `ISaveQueue` (via Session & Authority). Each system maps its own part to and from `SaveDocument`; Save & Load frames, versions and checks ids. The file write path, the writer thread and queue, the backups, the lock and note files and the serializer are the separate epic `persistence-store` (ADR-0002 and ADR-0015 territory). Each `save` TR is in exactly one of the two epics. This epic holds TR-save-003, 004, 010, 011, 012, 013; `persistence-store` holds TR-save-001, 002, 005, 006, 007, 008, 009, 014, 015.

The ADR rationale that shapes it. ADR-0002 fixes the pure `N → N+1` migration steps on a parsed `SaveDocument`, with the original copied to `save.v<N>.premigration` (never overwritten, never deleted by the game), a refusal to load or overwrite a newer version, content referenced by stable string id with ids never reused, and a throwing migration that refuses the load. ADR-0003 fixes the document's contents (the home, containers keyed by piece id, `carried`, the storm clock) and that a container never outlives its piece. It also fixes `LoadAndWait` through the writer with no timeout, and the later-clock-wins rule between the note and the main save. ADR-0013 fixes format version 1 field by field: owners of each field, the part names, the note's fields (`onRun`, `launchClockMs`), the integer anchors, `valley` in format 1 and the named generator saved with its state. Stored sample saves of every released format version live under `StarHaul/Assets/Tests/`, and migration and store logic is unit-tested against `SaveDocument` values and the in-memory `ISaveFiles` fake. The GDD also defines format versions 2 (Alpha) and 3 (Full Vision) acceptance criteria. Those depend on systems outside the MVP and must not be pulled into the first stories.

Engine risk is HIGH only through the ADRs; the module's own code is plain C# in `StarHaul.Simulation` (`SaveModel`, `SaveDocument`, migrations, `noEngineReferences`) and uses no engine API. Open items a story must settle first: the first save story waits on the `persistence-store` spike W1 to W9 (ADR-0015) and on the 2,000-piece / 1 ms snapshot spike before format 1 freezes (ADR-0013, ADR-0007). `LoadAndWait` is also the point where the title-screen question OQ13c was answered by ADR-0015 D7 (the title screen reads nothing in `Saves/`).

Dependencies: `persistence-store` (write path, writer, serializer, `ISaveQueue`), `session-and-authority` (the only caller of the queue; decides when a snapshot is taken; resolves the run marker and the later clock on the main thread), `game-data-and-tuning` (the catalog for id checks and the save tuning values), `ore-and-item-economy` and `home-valley` (their mappers, `containers`, `carried`, `salvage` and `valley`). Epics that build on it: every Feature system that owns a part of the document (Building's home, Stash, Storms' clock, Crafting's `recipes`), and `pack` for the `carried.<playerId>.pack` part.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0002 | One versioned JSON save; stable string ids; numbered pure migrations with a pre-migration copy; newer version refuses; run marker means an abandoned run is a loss | HIGH |
| ADR-0003 | Save document holds the home, containers keyed by piece id, `carried` and the storm clock; play-time note; `LoadAndWait` through the writer with no timeout; later clock wins | HIGH |
| ADR-0013 | Format version 1 and note format version 1, every field and owner fixed before the freeze; integer anchors, gather spots and a named generator in v1 | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-save-003 | v1 top-level parts incl. profileSeed, previousStormAtMs, salvage, nextStructureId (R2) | ADR-0013 ✅ |
| TR-save-004 | Each system maps its part to `SaveDocument`; Save & Load frames and versions (R2) | ADR-0002 ✅ |
| TR-save-010 | `LoadAndWait` results and notice order (R4) | ADR-0002, ADR-0003 ✅ |
| TR-save-011 | Retired/unknown ids per field; recovered copy; nothing destroyed (R5) | ADR-0002 ✅ |
| TR-save-012 | Pure N→N+1 migrations with sample saves; a throwing migration refuses (R6) | ADR-0002 ✅ |
| TR-save-013 | Note fields incl. `onRun`, `launchClockMs`; later clock wins (R7) | ADR-0013 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/save-and-load.md verified (54 ACs; the write-path ones, 18, 19, 21–23, 25, 35, 36, 40, 44 and 49–52, are verified in `persistence-store`)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
