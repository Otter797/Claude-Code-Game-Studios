# Story 028: Path, build version and fingerprint are captured on the main thread at open; the writer calls no engine API

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-006`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The save root is `Application.persistentDataPath + "/Saves"`, read once on the main thread when the store opens and passed to the writer as a string; the build version and catalog fingerprint (`writtenBy`) are captured the same way. The writer never calls an engine API.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: `Application.persistentDataPath` and `Application.version` throw off the main thread in the player; the catalog fingerprint comes from Game Data & Tuning.

**Control Manifest Rules (this layer)**:
- Required: save root read once on the main thread at store open.
- Forbidden: never call an engine API from the writer.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md R3 and ADR-0015 D1, D6:*

- [ ] Opening the store reads the save root, build version and catalog fingerprint exactly once on the calling (main) thread and hands them to the writer as plain strings; an EditMode test that drives the writer with those strings on a non-main thread completes a load and a write without touching any `UnityEngine` API (the writer-side code has no reference to `UnityEngine`, checked from the assembly references of the writer types).

---

## Implementation Notes

*Derived from ADR-0015 D1, D6:*

Which assembly holds the writer-side types is not fixed by the ADRs beyond "`StarHaul.Persistence`". If the assembly itself needs `UnityEngine` for the main-thread open code, put the engine reads in a thin main-thread opener and keep the writer in types that do not reference the engine; record the split in Open Questions.

---

## Out of Scope

- Story 011: the name constants.
- Story 046: who may open the store.

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveStoreOpener.cs`
- `StarHaul/Assets/Scripts/Persistence/SaveStoreSettings.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/MainThreadCaptureTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: Opening the store reads save root, build version and fingerprint exactly once on the main thread and passes them as strings; the writer completes a load and write on a non-main thread with no UnityEngine API.
  Given: an injected capture provider that counts calls and records the calling thread id
  When: the store opens and performs LoadAndWait and one write; separately, the writer types are driven directly with plain strings on a new Thread
  Then: each provider value was read once, on the opening thread; the threaded load and write complete; the assembly holding the writer types has no UnityEngine reference (asmdef noEngineReferences or reference scan)
  Edge cases: reopening a second store captures again once; a provider call from the writer thread fails the test

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/MainThreadCaptureTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-005-spike-w5-persistent-data-path.md`, `production/epics/persistence-store/story-021-writer-thread-lifecycle.md`
- Unlocks: `production/epics/persistence-store/story-043-load-and-wait-read-order-no-timeout.md`

## Open Questions

- Whether the writer-side types sit in an assembly with `noEngineReferences` is not stated by ADR-0015; the test checks references, not the asmdef flag.
