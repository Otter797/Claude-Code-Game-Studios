# Story 054: A generated 2,000-piece save is under 1,024 KB and its measured size is recorded against F3 (AC 21)

> **Epic**: Persistence store
> **Status**: Ready
> **Layer**: Foundation
> **Type**: Logic
> **Estimate**: M
> **Manifest Version**: 2026-12-05
> **Last Updated**: (set by /dev-story when implementation begins)
> **QL-STORY-READY**: GAPS fixed 2026-12-12 (criterion revised; see notes)

## Context

**GDD**: `design/gdd/save-and-load.md` (F3, R9, AC 21)
**Requirement**: `TR-save-014`
*(Requirement text lives in `docs/architecture/tr-registry.yaml` — read fresh at review time)*

**ADR Governing Implementation**: ADR-0007: Reference Machine and Performance Budgets (with ADR-0015 D5)
**ADR Decision Summary**: The file stays under 1,024 KB for the 2,000-piece test home; the output is compact and deterministic. The size budget is a test constant, not tuning.
**ADR Version**: 2026-11-30

**Engine**: Unity 6.3 LTS (6000.3.29f1) | **Risk**: HIGH
**Engine Notes**: Plain C#. The real `SaveModel` parts are other epics'; this test uses a generator of the sizes F3 names, written through the real writer.

**Control Manifest Rules (this layer)**:
- Guardrail: file under 1,024 KB at 2,000 pieces (TR-save-014).
- Required: output is UTF-8 without BOM, LF, two-space indentation.

---

## Acceptance Criteria

*From design/gdd/save-and-load.md, AC 21:*

- [ ] GIVEN a generated home of 2,000 pieces, 40 stashes of 24 full slots (960 filled slots) and 48 non-full spots, written through the real writer, THEN the file is under 1,024 KB and the measured size, recorded per part against F3's estimate, is within the estimate's parts: fixed about 2,000 bytes, pieces 2,000 x about 110 = 220,000 bytes, slots 960 x about 45 = 43,200 bytes, spots 48 x about 70 = 3,360 bytes, total about 268,560 bytes (about 262 KB); at format 2 and 3 the generated save also fills every added part to its largest plausible size.

---

## Implementation Notes

*Derived from the GDD F3 formula `size = s0 + P x b_piece + K x b_slot + V x b_spot`:*

Record the measured size per part. The format 2 and 3 clause cannot run until those formats exist (Alpha and Full Vision); the test is written so adding a part adds one fill step, and the clause is verified when each format ships.


Per-part sizes (2026-12-12 revision) are F3's constants in `design/gdd/save-and-load.md` (s0 about 2,000, b_piece about 110, b_slot about 45, b_spot about 70); 2,000 + 220,000 + 43,200 + 3,360 = 268,560 bytes = about 262 KB, which is the GDD's "about 262 KB". The pass bar is the 1,024 KB budget (a test constant); the per-part figures are recorded, not asserted, since F3 calls them estimates.
---

## Out of Scope

- Story 055: load time.
- Format 2 and 3 parts (later milestones).

---

## Files

- `StarHaul/Assets/Tests/EditMode/Persistence/SaveSizeBudgetTests.cs`
- `StarHaul/Assets/Tests/EditMode/Persistence/GeneratedSaveFactory.cs`

---

## QA Test Cases

*QL-STORY-READY: ADEQUATE after revision (qa-lead, 2026-12-12). Build against these specs.*

Test: A generated home of 2,000 pieces, 40 stashes x 24 full slots (960) and 48 non-full spots written through the real writer is under 1,024 KB, with per-part measured sizes recorded against F3's estimate (about 2,000 / 220,000 / 43,200 / 3,360 = about 268,560 bytes).
  Given: factory-generated save model with the stated counts; real JSON writer writing into a byte-capturing fake
  When: the model is written once, and once per part with that part emptied to derive each part's byte share
  Then: total bytes < 1,048,576; per-part sizes logged next to F3's figures (recorded, not asserted)
  Edge cases: longest plausible ids and string fields in the generated data; format 2/3 clause deferred until those formats exist (one fill step added per part then; "largest plausible size" to be defined by that format's story)

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Logic: `StarHaul/Assets/Tests/EditMode/Persistence/SaveSizeBudgetTests.cs` — must exist and pass; measured sizes appended to the test's output or a note in the story.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/persistence-store/story-017-deterministic-member-and-key-order.md`, `production/epics/persistence-store/story-032-write-sequence-temp-flush-land.md`
- Unlocks: None

## Open Questions

- The 2,000-piece home with stashes needs the format-1 part writers, which `save-and-load` and the owners write. Until they exist the generator uses stand-in part writers of the same record shapes; the final check on the real parts repeats there.
