# Story 011: `companyName` and `productName` equal committed constants, guarded by an EditMode test

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: S
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)

## Context

**GDD**: None of its own (infrastructure); write-path rules in `design/gdd/save-and-load.md` (R3)
**Requirement**: `TR-save-006` (nearest match: no TR names the name freeze; see Open Questions)
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0015: Windows Save Write Path and Save Serializer
**ADR Decision Summary**: The save path depends on `companyName` (`TameOtter`, designer, 2026-11-30) and `productName` (`StarHaul`). Both are frozen at the first save story and an EditMode test fails if either differs from a committed constant; changing either later is a migration story that moves the folder.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Reads `PlayerSettings.companyName` and `PlayerSettings.productName` in the editor. `StarHaul/ProjectSettings/ProjectSettings.asset` held `companyName: DefaultCompany` when ADR-0015 was written.

**Control Manifest Rules (this layer)**:
- Required: `companyName` (`TameOtter`) and `productName` (`StarHaul`) equal committed constants (EditMode test); changing either needs a folder-moving migration story.
- Required: W1–W9 pass before the first save story.

---

## Acceptance Criteria

*From ADR-0015 D1, Implementation Guidelines and Risks:*

- [ ] An EditMode test fails when `PlayerSettings.companyName` differs from the committed constant `TameOtter` or `PlayerSettings.productName` differs from the committed constant `StarHaul` (including when the project still says `DefaultCompany`), and passes when both match.

---

## Implementation Notes

*Derived from ADR-0015 D1:*

Commit the two constants in one place in the Persistence assembly (name the file in Files), set `ProjectSettings.asset` `companyName` to `TameOtter`, and have the test read both `PlayerSettings` values. This is the first save story, so it also carries the spike gate: do not start it until stories 001 to 009 are recorded as passed.

---

## Out of Scope

- Story 028: reading `persistentDataPath` on the main thread.
- Any folder-moving migration (a future story if a name ever changes).

---

## Files

- `StarHaul/Assets/Scripts/Persistence/SaveFolderNames.cs`
- `StarHaul/ProjectSettings/ProjectSettings.asset`
- `StarHaul/Assets/Tests/EditMode/Persistence/SaveFolderNamesTests.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE (qa-lead, 2026-12-12). Build against these specs.*

Test: An EditMode test fails when PlayerSettings.companyName is not "TameOtter" or productName is not "StarHaul" (including DefaultCompany), and passes when both match.
  Given: committed constants SaveFolderNames.Company = "TameOtter" and SaveFolderNames.Product = "StarHaul", and a pure check function Check(company, product)
  When: Check is called with ("TameOtter","StarHaul"), ("DefaultCompany","StarHaul"), ("TameOtter","My project"), ("tameotter","StarHaul"); and the guard test runs against the live PlayerSettings
  Then: only the exact pair passes; each mismatch fails with a message naming the field and both values; the live-settings test passes on the committed project
  Edge cases: case difference fails (ordinal compare); trailing whitespace fails; empty string fails

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveFolderNamesTests.cs` — must exist and pass.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-001-spike-w1-file-replace-ntfs.md`, `production/epics/persistence-store/story-002-spike-w2-flush-true-reaches-flushfilebuffers.md`, `production/epics/persistence-store/story-003-spike-w3-move-and-directory-move-single-rename.md`, `production/epics/persistence-store/story-004-spike-w4-fileshare-none-lock.md`, `production/epics/persistence-store/story-005-spike-w5-persistent-data-path.md`, `production/epics/persistence-store/story-006-spike-w6-writer-thread-lifetime.md`, `production/epics/persistence-store/story-007-spike-w7-wantstoquit-il2cpp.md`, `production/epics/persistence-store/story-008-spike-w8-kill-harness.md`, `production/epics/persistence-store/story-009-spike-w9-culture-invariant-bytes.md`
- Unlocks: every later story in this epic

## Open Questions

- No `TR-save-*` entry names the `companyName` / `productName` freeze; it is ADR-0015 D1 only. It is filed under TR-save-006 (the path rule) as the nearest match.
