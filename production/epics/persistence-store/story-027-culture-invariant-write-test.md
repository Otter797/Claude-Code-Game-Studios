# Story 027: A save written through the real writer thread under `de-DE` holds `playTimeMs` as the exact plain integer (AC 44)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R1, AC 44)
**Requirement**: `TR-save-002`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: 64-bit values are plain JSON integers, identical under every Windows culture, written by the writer's own digit loop and read from token digits.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Culture set on the main thread and on the writer thread; restored in TearDown.

**Control Manifest Rules (this layer)**:
- Required: every 64-bit value is a plain JSON integer literal, invariant culture.
- Forbidden: never pass a 64-bit save value through `double` or write it as a string.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 44:*

- [ ] GIVEN a test whose SetUp sets `CultureInfo.CurrentCulture`, `CurrentUICulture` and `DefaultThreadCurrentCulture` to `de-DE` (restored in TearDown), and a save with `playTimeMs` 9,007,199,254,740,993 (above 2^53), WHEN written through the real writer thread and read back, THEN the file's `playTimeMs` token is exactly `9007199254740993` as a plain JSON integer (no quotes, no separator), identical to the token written under `en-US`, and the value reads back equal.

---

## Implementation Notes

*Derived from ADR-0015 D5 and the AC text:*

The spike W9 covers `tr-TR` and the extremes in a player; this EditMode test is the permanent regression guard. It uses the real thread (story 021) with the in-memory fake or a temp folder.

---

## Out of Scope

- Story 009: the player-side spike.

---

## Files

- `StarHaul/Assets/Tests/EditMode/Persistence/CultureInvariantWriteTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Under de-DE a save written through the real writer thread holds playTimeMs as exactly 9007199254740993, identical to the en-US token, and reads back equal.
  Given: SetUp sets CurrentCulture, CurrentUICulture and DefaultThreadCurrentCulture to de-DE (restored in TearDown); a store on a real temp folder; a save with playTimeMs 9007199254740993
  When: the save is written via the real writer thread (RequestAndWait) and read back; the same is repeated under en-US
  Then: the playTimeMs token is exactly 9007199254740993 with no quotes or separators; it equals the en-US token byte for byte; the read value equals 9007199254740993
  Edge cases: tr-TR as a second culture; culture restored even when the test fails

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/CultureInvariantWriteTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-015-json-save-writer-int64-digit-loop.md`, `production/epics/persistence-store/story-018-savedocument-int64-int32-token-accessors.md`, `production/epics/persistence-store/story-021-writer-thread-lifecycle.md`, `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`
- Unlocks: None
