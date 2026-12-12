# Story 044: A second process opening the store is refused as locked, writes nothing, and the first keeps saving (AC 35, first part)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 lock, AC 35)
**Requirement**: `TR-save-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The lock is `Saves/save.lock`, outside `current/`, opened `FileShare.None` and held from `LoadAndWait` until the store closes, opened within R9's retry budget. A lock file that exists but is not held is not a lock.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Behaviour per story 004. The "locked" result and its screen (only Quit) are `save-and-load` and Menus & Settings; this story supplies the store-level refusal.

**Control Manifest Rules (this layer)**:
- Required: the lock is `Saves/save.lock` outside `current/`; a second hosting process is refused.
- Required: opening the lock shares the write's retry model so a scanner holding it for a moment is not read as a second copy.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 35 (first part, Integration):*

- [ ] GIVEN a store opened by instance A, WHEN instance B opens the same folder, THEN B gets Refused: locked and writes nothing, and A's next save succeeds; and a `save.lock` file that exists but is not held opens normally, and a hold released within the retry budget is not reported as locked.

---

## Implementation Notes

*Derived from ADR-0015 D7 and GDD R3:*

Instance B can be a second store object in the same process (the file share is per handle) or a second process; use a real folder and the real `ISaveFiles` (story 013). B must not open the store at all unless it is the host (story 046).

---

## Out of Scope

- Story 045: A killed.
- The locked screen (UI, `save-and-load` / Menus & Settings).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveLock.cs`
- `StarHaul/Assets/Tests/PlayMode/Persistence/SaveLockTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: A second store opening the same folder gets Refused: locked and writes nothing, the first keeps saving; an unheld save.lock opens normally; a hold released within the retry budget is not reported as locked.
  Given: a real temp save folder and store A opened with LoadAndWait (holding save.lock)
  When: store B (second instance) runs LoadAndWait on the same folder; A then saves; separately, a folder with a save.lock file not held is opened; and a raw FileStream holding save.lock is released after one retry delay while B opens
  Then: B's result is Refused: locked, B made no file write (folder contents and timestamps unchanged apart from A's activity); A's save succeeds; the unheld lock case loads normally; the briefly held case loads normally and is not Refused
  Edge cases: hold released just after the budget gives Refused: locked; B disposing does not release A's lock

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/SaveLockTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-013-isavefiles-ntfs-implementation.md`, `production/epics/persistence-store/story-029-per-write-retry-budget.md`, `production/epics/persistence-store/story-043-load-and-wait-read-order-no-timeout.md`
- Unlocks: `production/epics/persistence-store/story-045-lock-released-when-process-killed.md`, `production/epics/persistence-store/story-047-play-mode-exit-releases-lock-and-resets-statics.md`
