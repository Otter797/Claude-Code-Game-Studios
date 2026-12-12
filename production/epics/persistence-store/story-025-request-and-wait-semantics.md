# Story 025: `RequestAndWait` completes with success, failure or timed-out, and refuses other requests until it does

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-008`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0003: Home and Storm Persistence
**ADR Decision Summary**: `RequestAndWait(SaveModel)` completes with success, failure or timed-out; until it completes, `Request` and `NotePlayTime` are refused; after a time-out it counts as complete, and the next request is queued behind any write still in flight. The waited-write time limit is Session & Authority's; the main thread never blocks on a write.
**ADR Version**: 2026-11-27

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#; the caller polls a result on the main thread.

**Control Manifest Rules (this layer)**:
- Required: a waited write completes through a result the Authority layer checks on the main thread.
- Required: while a waited write is pending, the clock and every home save point are held (Authority's side; the queue refuses).

---

## Acceptance Criteria

*From ADR-0003 Key Interfaces and Decision 11:*

- [ ] While a `RequestAndWait` is pending, `Request` and `NotePlayTime` are refused (not queued); the wait completes as success, failure or timed-out exactly once, the time-out being driven by an injected clock advanced past `waited_write_timeout_s` (10 s default, `session-and-authority.md` Tuning Knobs) with no real sleeping; after a time-out the queue accepts requests again and a new request is written behind any write still in flight, in order.

---

## Implementation Notes

*Derived from ADR-0003 Decision 11 and Key Interfaces:*

The time-out value and the fail-closed behaviour are Session & Authority's (`waited_write_timeout_s`); this story exposes a way to mark a wait timed-out and a poll for the result. "Queue writes in order, so a late marker write lands before the marker-free snapshot" is the property the ordering test checks.


Clock and value (2026-12-12 revision): `waited_write_timeout_s` is Session & Authority's (default 10 s, range 5 to 30 s; ADR-0015 D8). The test injects a fake clock, sets the timeout to 10 s, advances it to 10 s with the write still in flight, and expects exactly one `TimedOut` result. The queue needs only a clock interface and the timeout passed in; the value itself stays Session & Authority's.
---

## Out of Scope

- The run-start fail-closed logic (marker removal, marker-free write): Session & Authority.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveQueue.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/RequestAndWaitTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: While `RequestAndWait` is pending, `Request` and `NotePlayTime` are refused; the wait completes exactly once as success, failure or timed-out (injected clock past `waited_write_timeout_s`, 10 s, no real sleep); after time-out requests are accepted and written behind the in-flight write, in order.
  Given: queue with a fake clock, timeout 10 s, manual scheduler, recording fake whose write can be held, succeed or fail
  When: RequestAndWait; Request and NotePlayTime made while pending; then (a) write succeeds, (b) write fails, (c) clock advanced to 10 s with write held, then a new Request, then the held write released
  Then: pending calls refused, nothing queued; (a) Success once; (b) Failure once; (c) TimedOut exactly once, queue accepts again, fake records the late write landing before the new request's write; a write completing after time-out does not raise a second result
  Edge cases: clock at 9.999 s still pending; result poll after completion stable; timeout value passed in, not owned by the queue

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/RequestAndWaitTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-023-queue-pending-slots-newest-wins.md`, `production/epics/persistence-store/story-024-request-returns-at-once-inline-scheduler.md`
- Unlocks: None in this epic (called by the `session-and-authority` epic)
