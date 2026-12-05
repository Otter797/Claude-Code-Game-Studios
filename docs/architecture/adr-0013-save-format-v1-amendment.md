# ADR-0013: Save Format Version 1 — Amendment to ADR-0003 (Every Field Approved Before the Freeze)

## Status
Accepted

> **Accepted 2026-11-30 by the designer** (`/architecture-decision accept ADR-0013`), after the technical director's review (APPROVE WITH CHANGES; required changes applied in `d1c4978`).

> **Snapshot spike run 2026-11-30** (ADR-0007's freeze precondition (b)): a 2,000-piece `home` copied into pooled flat buffers takes p95 0.088 ms (IL2CPP development), 0.072 ms (IL2CPP release), 0.17 ms (Mono), with 0 bytes allocated; allocating new objects per snapshot is p95 0.55–1.19 ms and exceeds 1 ms at p99. The in-memory snapshot **must** use pooled flat buffers; the saved `home` layout needs no change. Evidence: `docs/architecture/spikes/2026-11-30-engine-spikes.md`. Freeze precondition (a), the generator name, is still open.

> **Note 2026-12-05 (designer approved, control-manifest follow-up).** Freeze precondition (a) is met: ADR-0005 (Accepted) names the generator **`pcg32/1`**, with a two-word state layout, so `clock.generator.algorithm` is `"pcg32/1"`. Both freeze preconditions are met. Decision item 3's "not decided here" and the matching Risk are kept as history.

## Date
2026-11-30

## Last Verified
2026-11-30

## Decision Makers
Designer (project owner), seven architecture decisions of 2026-11-30 ("Your recommendations"), decision 1; drafted with Claude. Engine-specialist validation (step 5.5) and the technical-director gate TD-ADR (step 5.6): **NOT ASSESSED** — this draft was written from the designer's approved decision list and has not been reviewed by either. Both should run before acceptance.

## Summary
ADR-0003 fixed format version 1 of the save before the Building, Stash, Storms, Home Valley, Run Flow and Save & Load design docs were written, and those docs have since approved fields it does not hold (`profileSeed`, `previousStormAtMs`, int64 millisecond clocks, the note's `onRun`/`launchClockMs`, `salvage`, `nextStructureId`, a canonical wall-edge key). This ADR amends ADR-0003 so format 1 holds every one of them, plus three items approved on 2026-11-30 (integer lattice anchors, the gather spots, a named random-number generator), and fixes that every 64-bit value is written as a plain JSON integer.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (editor 6000.3.29f1) |
| **Domain** | Core |
| **Layer** | Foundation |
| **Knowledge Risk** | HIGH — Unity 6.3 LTS is after the LLM knowledge cutoff (VERSION.md); this ADR itself uses no engine API |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`; ADR-0002 and ADR-0003 (Engine Compatibility rows); `docs/architecture/architecture.md` (ADR Audit, Required ADRs row 4, QQ-01) |
| **Post-Cutoff APIs Used** | None. The format is plain data. The serializer that writes it is ADR-0002's amendment (Required ADRs row 5), not this ADR. |
| **Verification Required** | (1) A stored sample save holding a 64-bit value above 2^53 in every int64 field round-trips exactly, written and read under an English and a German Windows culture (Save & Load AC 44), and an unsigned 64-bit generator word above 2^63 round-trips through its `long` bit pattern. (2) The stored format-1 sample save and sample note contain every field in the tables below and nothing else. (3) A loaded edge entry written as S or W is normalised to the neighbour's N or E, and two entries normalising to one edge are reported Malformed (Building R2). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0003 (Accepted) — the ADR this amends; ADR-0002 (Accepted, amended by ADR-0003) — document, store, backups, migrations |
| **Enables** | The ADR-0002 amendment (serializer and Windows write path): it can now choose a writer against a fixed field list. ADR-0005 (tick order and determinism primitives): it names the generator algorithm this format stores by name. |
| **Blocks** | The first save story and the first play-time-note story (format 1 freezes at the first save story); every Building, Stash, Storms, Home Valley and Run Flow story that writes a saved field |
| **Ordering Note** | Must be Accepted before the first save story. It amends ADR-0003 without replacing it: ADR-0003 stays Accepted and in force except for the clauses listed under "What this changes in ADR-0003". Format 1 must not freeze until (a) the generator's algorithm name is fixed (ADR-0005 or the first Storms story) and (b) ADR-0007's 2,000-piece / 1 ms home-snapshot spike has run, since its result may change how `home` is stored. |

## Context

### Problem Statement
`/create-architecture` (2026-11-30) found ADR-0003 behind the approved GDDs (ADR Audit, QQ-01; Save & Load OQ 9, 11, 17; Building OQ 16, 21; Storms OQ 2; Home Valley R8). Format version 1 freezes at the first save story; anything left out after that costs a migration. The designer decided on 2026-11-30 to record every field already approved, plus three new ones, in one amendment.

### Constraints
- ADR-0002: one human-readable JSON document, integer `formatVersion` first, stable string ids for content, numbered migrations, stored sample saves per version.
- ADR-0003: one document, one background writer, a separate play-time note, `containers` keyed by piece id, every item saved in exactly one place.
- No save has shipped and no save code exists, so nothing is migrated.
- Save & Load OQ17 (decided 2026-11-29): 64-bit integers are plain JSON integer literals, never strings, identical under every Windows culture.

### Requirements
- Every field the approved GDDs save is named here, with its type and the GDD that owns its meaning.
- No double ever holds a clock, a counter or a seed.
- A hand-edited or corrupt file is detected (duplicate keys, out-of-range values), never silently accepted.

## Decision

**Format version 1 is exactly the document and note below.** Owner is the system whose design doc decides the field's meaning and maps it to and from the save model (Save & Load R2); Save & Load owns the framing, part names, `formatVersion`, migrations and id checks.

### Number rules (all parts, both files)
- Every 64-bit value (clocks, the seed, counters, ids) **must** be written as a plain JSON integer literal, never a string and never a double, with no exponent, no fraction and no grouping, identical under every Windows culture; it **must** be read back as a 64-bit integer, never through a double (Save & Load R1, OQ17).
- Every clock is an integer count of milliseconds of play time (`int64 ms`).
- An unsigned 64-bit word (for example a generator's state, such as PCG's) **must** be stored as its two's-complement `long` bit pattern (`unchecked((long)u)`) and read back with `unchecked((ulong)l)`, so a value above 2^63 still fits a JSON integer and a C# `long` (TD-ADR review, 2026-11-30).
- Keys of keyed parts (piece ids) are invariant decimal strings of the integer id; a duplicate key makes the file inconsistent.

### The main document (`save.json`), format version 1

| Field | Type | Owner GDD |
|---|---|---|
| `formatVersion` | int, value 1 | Save & Load (R2, R6) |
| `writtenBy` | string: build version and catalog fingerprint; diagnostics only, never read by rules | Save & Load (R2); fingerprint: Game Data & Tuning (R13) |
| `profileId` | string, the profile's player identity (form not fixed by any GDD; see Risks) | Session & Authority (R2) |
| `profileSeed` | int64, drawn once at profile creation, never changed | Save & Load (R2); read by Run Flow (F1) and Storms (R2) |
| `clock.playTimeMs` | int64 ms | Storms (R1); advanced by Session & Authority (R7, F2) |
| `clock.previousStormAtMs` | int64 ms, 0 in a new game | Storms (R2, F1) |
| `clock.nextStormAtMs` | int64 ms | Storms (R2) |
| `clock.nextStormStrength` | string, a `storm.*` id | Storms (R2, R3) |
| `clock.generator.algorithm` | string, the generator's name and version (for example `"pcg32/1"`) | Storms (R2) — **new item 3** |
| `clock.generator.state` | array of int64, layout defined by the named algorithm | Storms (R2) — **new item 3** |
| `home.structures[]` | list: `id` (int64, never reused), `anchor` | Building (R2) |
| `home.structures[].anchor` | `x`, `y` (int, the building-lattice square), `facing` (int 0–3: N, E, S, W) | Building (R2) — **new item 1** |
| `home.pieces` | keyed by piece id (decimal string of an int64, never reused) | Building (R2) |
| `home.pieces[id].type` | string, a stable piece type id (`"piece.wall.stick"`) | Building (R2) |
| `home.pieces[id].structure` | int64, a structure id | Building (R2) |
| `home.pieces[id].cell` | `x`, `y`, `level` (int; may be negative), in the structure's frame | Building (R1, R2) |
| `home.pieces[id].edge` | edge pieces only: string `"N"` or `"E"` (canonical form, within the same `level`: each shared edge once, on the cell with lower x, then lower y; S and W never written) | Building (R2) |
| `home.pieces[id].rotation` | int 0–3 (edge pieces: 0 or 2) | Building (R1) |
| `home.pieces[id].condition` | int 0 to `storm_hp` − 1 | Building (R7) |
| `home.nextPieceId` | int64 | Building (R2) |
| `home.nextStructureId` | int64 | Building (R2) |
| `containers` | keyed by piece id; each a list of slots in slot order, a slot being empty or `{id: string, count: int}` | Stash (R9, R11); slot format: Ore & Item Economy |
| `carried` | the pack's slots and the carried tools, at home only | Pack, Tools & Gear |
| `valley.spots[]` | non-Full gather spots only: `spot` (string, `layout.valley.spot.<material>.<nn>`), `remaining` (int), `regrowAtMs` (int64 ms) | Home Valley (R8) — **new item 2** |
| `recipes` | list of string recipe ids | Crafting |
| `stats.runsStarted`, `.extractions`, `.deaths`, `.abandonedRuns`, `.bestHaul`, `.totalHaul`, `.stormsWeathered` | int64 each | Run Flow (`stormsWeathered`: Storms) |
| `runMarker` | absent at home (absence is its meaning); during a run, everything carried at launch, same shape as `carried` | Run Flow |
| `salvage` | list of slots (`{id, count}`, unlimited length), take-only, empty in normal play | Save & Load (R2, R5); crate presentation: Stash |

Every part except `runMarker` is always present, written empty when its owner has no data. Formats 2 and 3 (`ship`, `farm`, `market`, `bestHaulByDestination`, `bossesBeaten`, `runMarker.destination`) are out of scope here; they are Save & Load R6's migrations.

### The play-time note (`playtime.json`), note format version 1

| Field | Type | Owner GDD |
|---|---|---|
| `noteFormatVersion` | int, value 1 | Save & Load (R7) |
| `profileId` | string, as in the main document | Session & Authority (R2) |
| `clock` | int64 ms | Save & Load (R7, F1) |
| `onRun` | bool: true from the run-start write until the run's end is written | Save & Load (R7) |
| `launchClockMs` | int64 ms, the clock at the last run's start; kept until the next launch | Save & Load (R7) |

A note with a negative clock, or `launchClockMs` later than its own `clock`, is inconsistent and ignored (Save & Load R7). Besides every `note_interval_s` and the orderly quit, a note is requested after the run-start, run-end and abandoned-run writes (Save & Load R7), and on the tick a storm passes during a run (designer, 2026-11-30, cross-GDD S5; placed in the tick by ADR-0005).

### The three items approved on 2026-11-30
1. **Integer anchors.** A structure's anchor is a building-lattice square (two ints) and a facing (0–3), never a float position. No piece has a free position (Building R2), so ADR-0003 Decision 2's free-position alternative is closed.
2. **The gather spots.** `valley` is in format 1 (Home Valley R8), so the migration ADR-0003 Decision 14 accepted is not needed.
3. **A named generator.** The storm generator is saved as its algorithm's name and version plus its whole state; `System.Random` and `UnityEngine.Random` are never used (Storms R2). Changing the algorithm is a format change. Which algorithm is chosen is not decided here (Storms OQ2: the first Storms story; architecture.md puts determinism primitives in ADR-0005).

### What this changes in ADR-0003

ADR-0003 remains Accepted. The clauses below are amended; everything else stands.

| ADR-0003 | Amended by this ADR |
|---|---|
| Decision 2: anchor is "a position and a facing, set freely when its first foundation is placed"; pieces outside a structure "carry a free position instead of a cell" | Anchor is a lattice square (two ints) and a facing 0–3; every piece has a structure and a cell; edge pieces add a canonical `edge` (N or E) |
| Decision 5: the save holds "the clock, the time and strength of the next storm, and the state of the random generator" | Also `previousStormAtMs`; all clocks int64 ms; the generator is saved by name and version with its state; the generator is seeded from `profileSeed` |
| Decision 8: the note holds "a note format version, the profile id and the clock" and "nothing else"; written on the interval and on quit | Also `onRun` and `launchClockMs`; also written after the run-start, run-end and abandoned-run writes and when a storm passes during a run. It still lets no run be resumed |
| Decision 14: whether pieces can stand outside a structure must be settled; "saving gather points later would cost a migration, which is accepted" | Settled (none can); gather spots are in format 1 |
| Key Interfaces, `SaveModel`: `storms` (`playTimeMs`, `nextStormAtMs`, `nextStormStrength`, `generatorState`); `home` with `anchor`, `pieces`, `nextPieceId` | The part is named `clock` (Save & Load R2) with the fields above; `home` adds `nextStructureId`, integer anchors and the edge field; `SaveModel` adds `writtenBy`, `profileSeed`, `valley`, `salvage` |
| "What this changes in ADR-0002", Decision 5 row: the note "holds only a note format version, the profile id and the clock" | The note holds the five fields in the table above |
| Out of scope: "whether the valley's gather points are saved" | In scope and in format 1 |

It supersedes no ADR. It also takes up the number-form rule decided in Save & Load OQ17, which ADR-0002 Decision 3 ("human-readable JSON") left open.

### Architecture Diagram
```
 save.json (formatVersion 1)                        playtime.json (note v1)
   writtenBy, profileId, profileSeed                  noteFormatVersion, profileId,
   clock { playTimeMs, previousStormAtMs,             clock, onRun, launchClockMs
           nextStormAtMs, nextStormStrength,
           generator { algorithm, state[] } }
   home { structures[ {id, anchor{x,y,facing}} ],
          pieces{ "id": {type, structure, cell{x,y,level}, edge?, rotation, condition} },
          nextPieceId, nextStructureId }
   containers{ "pieceId": [slots] }   carried   salvage[slots]
   valley { spots[ {spot, remaining, regrowAtMs} ] }   recipes[]   stats{...}   runMarker?
```

### Key Interfaces
Names are provisional until the first save story; the shapes are the contract.
- `SaveModel` — as ADR-0003's, with the fields above. A snapshot is immutable once taken.
- `PlayTimeNote` — `NoteFormatVersion`, `ProfileId`, `ClockMs` (long), `OnRun` (bool), `LaunchClockMs` (long).
- `StormGeneratorState` — `Algorithm` (string), `State` (long[]); Storms alone creates and advances it.

### Implementation Guidelines
- Every clock, seed, counter and id **must** be a C# `long` in the save model and a JSON integer literal on disk; it **must never** pass through `double` or be written as a string.
- Number formatting and parsing **must** use the invariant culture.
- The writer **must** write only `N` or `E` for an edge; the reader **must** normalise `S`/`W` and refuse duplicates as Malformed.
- `valley` **must** hold only non-Full spots; a missing spot is Full.
- Every part except `runMarker` **must** be written, empty when there is no data.
- The format-1 sample save and sample note **must** be stored with the first save story and kept for every later build (ADR-0002).
- The generator **must never** be `System.Random` or `UnityEngine.Random`.

## Alternatives Considered

### Alternative 1: Amend ADR-0003 in place
- **Description**: Edit ADR-0003's Decisions 2, 5, 8 and 14 directly, as was done on 2026-11-27.
- **Pros**: One document to read.
- **Cons**: ADR-0003 is Accepted; editing it would put unaccepted text into an Accepted ADR. The architecture-decision skill writes every new decision as Proposed.
- **Rejection Reason**: The repo's pattern for amending an Accepted ADR with a new decision is a new ADR that lists the amended clauses (ADR-0003 amending ADR-0002).

### Alternative 2: Write 64-bit values as JSON strings
- **Description**: Strings when the serializer cannot hold 64-bit numbers.
- **Pros**: Works with any JSON library.
- **Cons**: Two forms for one field; samples and readers cannot know which to expect.
- **Rejection Reason**: Decided against by the designer on 2026-11-29 (Save & Load OQ17).

### Alternative 3: Leave the gather spots, anchors and generator name for a format-2 migration
- **Description**: Freeze ADR-0003's shape and migrate later.
- **Pros**: No change now.
- **Cons**: Three migrations for data already designed; float anchors contradict Building R2.
- **Rejection Reason**: The designer approved all three for format 1 on 2026-11-30.

## Consequences

### Positive
- One table of every format-1 field; the serializer ADR and the first save story start from a closed list.
- No migration is needed for anchors, gather spots or the generator.
- Saves are exact across cultures and above 2^53.

### Negative
- A hand-written JSON writer or a serializer that keeps 64-bit integers apart from doubles is required (ADR-0002 amendment).
- The generator algorithm must be named before format 1 freezes, earlier than Storms OQ2 planned.

## Risks
- **The generator is not chosen before the freeze.** Mitigation: ADR-0005 or the first Storms story names it; this ADR's acceptance can proceed, but the first save story's `/story-readiness` check must find a non-empty `clock.generator.algorithm` value in the stored sample save.
- **The snapshot spike changes the `home` layout.** Mitigation: format 1 does not freeze until ADR-0007's 2,000-piece / 1 ms snapshot spike has run (Ordering Note).
- **`profileId`'s form is not fixed by any GDD.** Mitigation: settle it at the first save story (proposed: a string); it never changes after creation.
- ~~Home Valley's F5 variable table types `regrow_at` as `double`~~ Fixed 2026-11-30: `regrow_at` is int64 ms (floor of `regrow_ms`).
- **Id widths** (piece and structure ids as int64) are this ADR's choice; no GDD fixes them. Mitigation: confirm at acceptance; narrowing later is a migration.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| save-and-load.md | R1, OQ17: 64-bit integers as plain JSON integers, culture-invariant (TR-save-002) | Number rules |
| save-and-load.md | R2, OQ11: `profileSeed`, `previousStormAtMs`, int64 ms clocks, `salvage`, `nextStructureId` (TR-save-003) | Main document table |
| save-and-load.md | R7, OQ9: note holds `onRun`, `launchClockMs` (TR-save-013) | Note table; Decision 8 row |
| storms.md | R2: named, versioned generator with saved state, seeded from `profileSeed`; `previousStormAtMs` saved (TR-storms-002, TR-storms-010) | `clock` part; item 3 |
| building.md | R2, OQ16, OQ21: integer lattice anchors, canonical edge, `nextStructureId` (TR-building-002, TR-building-003) | `home` part; item 1; Decision 2 row |
| home-valley.md | R8: non-Full gather spots saved in format 1 (TR-valley-009) | `valley` part; item 2 |
| stash.md | R11: `salvage` crate saved, take-only (TR-stash-010) | `salvage` row |
| run-flow.md | F1: `profileSeed` saved for the run seed (TR-runflow-004) | `profileSeed` row |

GDD sync: checked 7 referenced GDDs; one naming difference noted — ADR-0003's `storms` part and `generatorState` are named `clock` and `generator` here, as Save & Load R2 and Storms R2 already use. No GDD needs renaming. Home Valley's `regrow_at` (double) is a type difference, listed under Risks.

## Performance Implications
- **CPU**: None measurable; integers instead of doubles.
- **Memory**: A few bytes per piece and per non-Full spot (at most 48 spots).
- **Load Time**: Negligible change; Save & Load F3's size estimate assumed no strings and is unchanged.
- **Network**: None.

## Migration Plan
No save code and no shipped save exist, so nothing is migrated. On acceptance: add a note under ADR-0003's Status pointing to this ADR and its amended clauses (as ADR-0002 carries for ADR-0003); close Save & Load OQ9's ADR part and Building OQ21; update `docs/registry/architecture.yaml` (`persistent_profile`, `storm_clock`, `home_model`) with the user's approval; regenerate the control manifest.

## Validation Criteria
- The format-1 sample save and note match these tables exactly (a schema test in EditMode).
- Round-trip of a value above 2^53 in every int64 field under two cultures is exact.
- Loading the same save twice and advancing to the same play time gives identical storm reports with the named generator.
- An edge written from either neighbouring cell is stored identically.

## Related
- ADR-0003: Home and Storm Persistence (Accepted) — amended by this ADR, clauses listed above
- ADR-0002: Persistence (Accepted) — its amendment (serializer, Windows write path) depends on this field list
- ADR-0005 (planned): tick order and determinism primitives — names the generator algorithm; places the storm-passed note request
- `docs/architecture/architecture.md` — Required ADRs row 4, QQ-01, designer decisions 2026-11-30
- `design/gdd/save-and-load.md` R1, R2, R7; `storms.md` R2; `building.md` R2; `home-valley.md` R8; `stash.md` R11; `run-flow.md` F1
