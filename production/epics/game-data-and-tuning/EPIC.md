# Epic: Game Data & Tuning

> **Layer**: Foundation
> **GDD**: design/gdd/game-data-and-tuning.md
> **Architecture Module**: Game Data & Tuning
> **Status**: Ready
> **Stories**: Not yet created — run `/create-stories game-data-and-tuning`
> **Manifest Version**: 2026-12-05
> **Milestone**: A (systems index: 1–15 are Milestone A, the valley home; 16–24 Milestone B, the asteroid run)

## Overview

Game Data & Tuning (GD&T) is the one place where Star Haul's content and numbers live. It holds two kinds of data: definitions (every material, item, tool, building piece, recipe, creature and storm strength under a stable string id such as `ore.cobalt`) and tuning values (every number a balance pass would change). This epic implements how both are written, named, checked and handed to the rest of the game; it does not decide what any value is, because each value's meaning and starting number belong to the system that uses it and is listed in that system's Tuning Knobs. The player never touches it. The developer gets a game where no gameplay number is written into code, balance changes are data changes checked before the game runs, and in a development build a value can be tried live without a restart.

The architecture module owns the immutable catalog (definitions, `tuning.*`, `limits.*`, `layout.*`), the catalog revision, the fingerprint and the validation results. It exposes a rules view and a display view by id, constructor-injected config, the catalog guard and apply-revision (development only). It consumes authoring assets only. Engine APIs it touches: ScriptableObject authoring (LOW), `RuntimeInitializeOnLoadMethod` (HIGH) and managed SHA-256 (LOW).

ADR-0004 shapes almost all of it. Rules data is strict JSON text in `StarHaul/Assets/Data/Rules/`, reached by direct reference from a bootstrap scene (no Addressables, no `Resources`) and read by a hand-written strict JSON reader that keeps every number as its text token. Display data is ScriptableObjects. The catalog, validator and SHA-256 fingerprint live in the engine-free `StarHaul.Core` and `StarHaul.Simulation` assemblies (`noEngineReferences: true`, own `Vec3d`); `StarHaul.Data` holds `CatalogBootstrap`, `StartupRoot`, loader/guard/registry, the data error screen, `DataAssetList`, `DisplayTable`, layout markers and `VecBridge`; `StarHaul.Data.Editor` holds the asset-list generator, import-time validation, layout bake, CI entry points and the release step. Layouts are baked by an editor command into ordinary JSON records that CI re-bakes and compares. Validation is one code path run in four places (editor import, CI, startup, release). Live tuning is a development-only assembly (`UNITY_EDITOR || DEVELOPMENT_BUILD`) using a change queue, solo only. The fingerprint is SHA-256 over canonical bytes behind an `IHash256` seam, and it is what the co-op join check compares (ADR-0001). ADR-0002 supplies the rule that a save carries no tuning and uses retired/released id lists. ADR-0007 names the reference machine and the 0.5 s catalog load budget.

Engine risk is HIGH: Knowledge Risk for ADR-0004 is HIGH, no API it names is confirmed by the engine reference, and every engine API used is unverified on 6000.3.29f1 until its spike item passes. The engine spikes of 2026-11-30 (`docs/architecture/spikes/2026-11-30-engine-spikes.md`) passed V1-V5, V7-V10 with throwaway code; V6 is PARTIAL (the Build Profile asset path was not exercised) and V10 still needs the real parser and `canonical_bytes` (GDD AC24). Open items a story must run first or alongside: re-run V10 (golden fingerprint plus SHA-256 vectors through `IHash256`/`SHA256Managed`) in EditMode and in an IL2CPP release player at `Minimal` stripping against the real parser; exercise V6 with a real Build Profile asset; measure catalog load (<= 0.5 s median, TR-data-015) in the first catalog story on the reference machine. Fallbacks are recorded in ADR-0004 Risks (two assemblies with one define each for V4, `link.xml` or the hand-written hash behind `IHash256` for V10, compact numeric route-graph encoding for load time).

Dependencies: none upstream (it consumes authoring assets only). Every other epic builds on it. Its direct dependants in this layer are `session-and-authority` (the guard blocks `StartSolo` and `LoadAndWait` until the catalog is Ready; S&A builds the Simulation from the catalog) and `input` (needs `tuning.input` at initialisation step 4). Several of its acceptance criteria (26, 26b, 34, 36, 38, 38b to 38d, 39, 53, 68, 69 and 70, as the GDD lists them) call S&A's `StartSolo`, `LoadAndWait` or request queue and cannot close until `session-and-authority` provides them; stories should sequence around that. Initialisation order (architecture.md section 5): step 1 `SubsystemRegistration` resets statics (domain reload off); step 2 `BeforeSceneLoad` additively loads the bootstrap scene with roots to DontDestroyOnLoad; step 3 the catalog goes Loading, Validating, Ready (or the data error screen, which is terminal). The epic ends at step 3 and the hand-over to the registration hub at step 4.

## Governing ADRs

| ADR | Decision Summary | Engine Risk |
|-----|------------------|-------------|
| ADR-0004 | Rules data as strict JSON in `Assets/Data/Rules/` read by a hand-written strict reader (numbers kept as tokens); display data as ScriptableObjects; engine-free Core/Simulation assemblies with own `Vec3d`; bootstrap scene with no Addressables; one validation path in four places; layouts baked to JSON and CI re-baked; SHA-256 fingerprint behind `IHash256`; live tuning in a dev-only assembly | HIGH |
| ADR-0001 | Every build is a host-authoritative NGO session; rules in plain C# apart from networking and presentation; the catalog reaches Simulation by constructor injection and its fingerprint gates co-op join | HIGH |
| ADR-0002 | One versioned save; the save carries no tuning; retired/released id lists back the CI checks on ids a save may name | HIGH |
| ADR-0007 | One named reference machine (the designer's PC) for every performance AC; catalog load budget 0.5 s median | HIGH |

## GDD Requirements

| TR-ID | Requirement | ADR Coverage |
|-------|-------------|--------------|
| TR-data-001 | Four record classes: definitions, `tuning.<system>`, `limits.*`, `layout.*` (R1–R4) | ADR-0004 ✅ |
| TR-data-002 | Tuning record schema; set constraints; floats are 64-bit everywhere (R3, R5) | ADR-0004 ✅ |
| TR-data-003 | Immutable catalog; rules view (no engine types) vs display view (R7, R8) | ADR-0001, ADR-0004 ✅ |
| TR-data-004 | Instance catalog; `BeforeSceneLoad` bootstrap scene; statics reset at `SubsystemRegistration` (R8, R11) | ADR-0004 ✅ |
| TR-data-005 | Registration hub; nothing reads tuning in Awake/OnEnable/Start (R8) | ADR-0004 ✅ |
| TR-data-006 | Catalog lifecycle; guard blocks `StartSolo` and `LoadAndWait` until Ready | ADR-0004 ✅ |
| TR-data-007 | 10 ordered validation checks, structured failures, CI EditMode test, editor OnValidate (R9) | ADR-0004 ✅ |
| TR-data-008 | Catalog and error screen load with no Addressables; CI data-asset list (R11) | ADR-0004 ✅ |
| TR-data-009 | Release reads shipped content only; no rules in remote content (R11) | ADR-0004 ✅ |
| TR-data-010 | Constructor injection; test factories; no asset loading in tests (R10) | ADR-0001, ADR-0004 ✅ |
| TR-data-011 | Out-of-Simulation readers pick up a new revision next frame (R10) | ADR-0004 ✅ |
| TR-data-012 | Live tuning: dev-gated assembly, change queue, revision n+1, solo only (R12) | ADR-0004 ✅ |
| TR-data-013 | Fingerprint: SHA-256 of canonical bytes, IL2CPP-safe, golden test (R13) | ADR-0004 ✅ |
| TR-data-014 | Save carries no tuning; retired/released id lists with CI checks (R12.6, R14) | ADR-0002, ADR-0004 ✅ |
| TR-data-015 | Seconds→ms as double; catalog load ≤0.5 s median on reference machine (AC33) | ADR-0004, ADR-0007 ✅ |

## Definition of Done

- Every story implemented, reviewed and closed with `/story-done`
- Every acceptance criterion of design/gdd/game-data-and-tuning.md verified (84 ACs)
- Logic and Integration stories have passing tests in `StarHaul/Assets/Tests/EditMode/` or `/PlayMode/`
- Visual/Feel and UI stories have retained screenshots in `production/qa/evidence/`
  (a lead sign-off too for Visual/Feel)
