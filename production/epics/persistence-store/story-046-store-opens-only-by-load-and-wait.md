# Story 046: Only `LoadAndWait` opens the store; the title screen and a non-hosting process read nothing in `Saves/`

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 lock, Edge Cases: Files and disk)
**Requirement**: `TR-save-007` (also `TR-save-001`: written and read only on the host)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: Opening the store is the commitment to host: Session & Authority calls `LoadAndWait` only after it has decided this process hosts (right after `StartSolo()`). The title screen reads nothing in `Saves/`; a process that will not host never opens the lock. New game from the title screen opens the store, archives, then loads New.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; checks on the fake that the folder is untouched until `LoadAndWait`.

**Control Manifest Rules (this layer)**:
- Required: only a process that has decided to host opens the store; the title screen reads nothing.
- Forbidden: never let the title screen read the save folder; never let a client-only process open the store.

---

## Acceptance Criteria

*From ADR-0015 D7 and Implementation Guidelines:*

- [ ] Constructing the store and reading its state in Closed performs no `ISaveFiles` call at all (no `Exists`, no read, no lock), and a reflection test that calls every public member of the store type while it is Closed (with default or stub arguments) makes 0 `ISaveFiles` calls and every request made in Closed is refused; the first call that touches the fake after `LoadAndWait` is called is the lock open.

---

## Implementation Notes

*Derived from ADR-0015 D7:*

The title screen's New game uses the store's archive entry point (story 050), which opens the store itself. A test that lists the public members of the store type and asserts the folder-reading ones are reachable only through `LoadAndWait` or the archive entry point supports the "no other path" half.


Reflection check (2026-12-12 revision): the test enumerates the store type's public instance members with `System.Reflection`, calls each in Closed with stub arguments, and asserts the recording `ISaveFiles` fake saw 0 calls; `LoadAndWait` and the archive entry point (story 050), the only two members allowed to reach the files, are excluded from that sweep and checked on their own (the first fake call after `LoadAndWait` is the lock open). This replaces "there is no other public path": it is a test of the public surface, not a promise.
---

## Out of Scope

- The decision to host (`session-and-authority` epic).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStore.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/StoreOpenGateTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: Constructing the store and reading its Closed state makes no `ISaveFiles` call; a reflection sweep of every public member in Closed makes 0 calls and every request is refused; after `LoadAndWait` the first fake call is the lock open.
  Given: recording `ISaveFiles` fake; store constructed
  When: read state; reflection enumerates public instance members (methods, property getters/setters) except `LoadAndWait` and the archive entry point, invoking each with default/stub arguments; then LoadAndWait
  Then: fake records 0 calls through the sweep; every request call returns refused; state stays Closed; after LoadAndWait the first recorded call is the lock open
  Edge cases: a member throwing on stub arguments still must make 0 calls (catch and continue, record the member); a newly added public member is swept automatically; archive entry point checked on its own (story 050)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/StoreOpenGateTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-026-store-state-machine.md`, `production/epics/persistence-store/story-043-load-and-wait-read-order-no-timeout.md`
- Unlocks: `production/epics/persistence-store/story-050-new-game-archive-one-directory-move.md`
