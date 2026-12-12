# Story 045: A killed process leaves no stale lock: the next instance loads normally (AC 35, second part)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3 lock, AC 35)
**Requirement**: `TR-save-007`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The operating system releases the lock when the process ends, so a crash never leaves a stale lock.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Behaviour per story 004. Needs a real child process.

**Control Manifest Rules (this layer)**:
- Required: a second hosting process is refused; a crash never leaves a stale lock.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 35 (second part, Integration):*

- [ ] GIVEN A's process is killed, WHEN B opens the folder, THEN it loads normally (no stale lock).

---

## Implementation Notes

*Derived from ADR-0015 D7 and W4:*

Start a child process (an editor-launched player or a test helper executable) that opens the store, kill it, then open the store in the test process. The same child harness serves story 008 if it is reusable.

---

## Out of Scope

- Story 044: the refusal while A lives.

---

## Files

- `StarHaul/Assets/Tests/PlayMode/Persistence/SaveLockKillTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: After A's process is killed, B opens the folder and loads normally (no stale lock).
  Given: a real temp save folder; a child process (built player or helper exe) that opens the store and holds save.lock, signalling readiness
  When: the child is killed (Process.Kill) and the test then opens the store on the same folder
  Then: LoadAndWait returns a non-Refused result with the child's last landed save; save.lock may still exist on disk but opens
  Edge cases: kill during a write (reconcile then loads newest or previous snapshot); child exits normally

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Integration: `StarHaul/Assets/Tests/PlayMode/Persistence/SaveLockKillTests.cs` OR a documented playtest run.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-044-lock-second-instance-refused.md`
- Unlocks: None
