# Story 047: Play Mode exit releases the lock and statics reset, so re-entering Play Mode is not Refused: locked (AC 51)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3, AC 51)
**Requirement**: `TR-save-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: In the editor the store stops the queue and closes the lock on `EditorApplication.playModeStateChanged` to `ExitingPlayMode` and on `Application.quitting`; statics are reset at `SubsystemRegistration` (field initialisers do not rerun with domain reload off, spike V1).
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Enter Play Mode Options with the domain reload skipped. Behaviour per stories 004 and 006.

**Control Manifest Rules (this layer)**:
- Required: every static is reset at `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`.
- Required: editor Play Mode exit joins the writer within `quit_drain_timeout_s` and closes the lock.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 51:*

- [ ] **GIVEN** an EditMode `[UnityTest]` with Enter Play Mode Options skipping the domain reload, **WHEN** it calls `EditorApplication.EnterPlaymode()`, `EditorApplication.ExitPlaymode()` and `EditorApplication.EnterPlaymode()` again (waiting for `playModeStateChanged` each time), **THEN** the second entry loads normally and is not Refused: locked, and the store's statics hold nothing from the first entry.

---

## Implementation Notes

*Derived from ADR-0015 D8:*

A PlayMode test cannot itself exit Play Mode; drive this with an EditMode `[UnityTest]` that enters, exits and re-enters Play Mode with `EditorApplication.EnterPlaymode`/`ExitPlaymode`. Any static in the store (a lock registry, a current-store reference) is reset at `SubsystemRegistration`; the writer holds none (story 021).


Where it runs (2026-12-12 revision): an EditMode `[UnityTest]` that drives `EditorApplication.EnterPlaymode`/`ExitPlaymode` (a PlayMode test cannot enter Play Mode from inside Play Mode, so this one is EditMode). It restores the Enter Play Mode Options in TearDown, as story 046 of game-data-and-tuning does. The criterion is observed through the load result of the second entry (a test hook that records the store's open result), not by log scraping.
---

## Out of Scope

- Story 048: the join bound.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStoreEditorHooks.cs`
- `StarHaul/Assets/Tests/PlayMode/Persistence/PlayModeReentryTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: With domain reload skipped, Enter -> Exit -> Enter Play Mode: the second entry loads normally (not Refused: locked) and the store's statics hold nothing from the first.
  Given: EditMode `[UnityTest]`; Enter Play Mode Options with domain reload off (restored in TearDown); a test hook recording the store's open result each entry; a save present
  When: `EditorApplication.EnterPlaymode()`, wait for `playModeStateChanged`; `ExitPlaymode()`, wait; `EnterPlaymode()`, wait
  Then: entry 1 open result = loaded; entry 2 open result = loaded, not Refused: locked; store statics (current-store reference, lock registry) are null/empty at entry 2 before the open, and the store instance differs from entry 1's
  Edge cases: exit while a write is in flight still releases the lock; options restored on failure; no log scraping

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/PlayModeReentryTests.cs` OR a documented editor run in `production/qa/evidence/`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-044-lock-second-instance-refused.md`, `production/epics/persistence-store/story-048-editor-writer-join-bound.md`
- Unlocks: None

## Open Questions

- Whether an automated editor test can exit and re-enter Play Mode is not established by the ADRs; if not, a documented run is the evidence (Integration permits a playtest document).
