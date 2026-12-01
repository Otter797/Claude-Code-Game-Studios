# Test Infrastructure

**Engine**: Unity 6.3 LTS (6000.3.29f1)
**Test Framework**: Unity Test Framework 1.6.0 (NUnit)
**CI**: `.github/workflows/tests.yml`
**Setup date**: 2026-12-01

## Directory Layout

Unit and integration tests live under the engine's test root, because Unity
compiles only `Assets/` and `Packages/` — a test under `tests/` is never
compiled and the run reports "0 tests, Passed":

```
StarHaul/Assets/Tests/
  EditMode/       # Unit tests (formulas, state machines, logic) — EditModeTests.asmdef
    [System]/
  PlayMode/       # Integration tests in a running scene — PlayModeTests.asmdef
    [System]/
tests/
  smoke/          # Critical path test list for /smoke-check gate
```

Every `tests/unit/[system]/` path elsewhere in the studio docs means
`StarHaul/Assets/Tests/EditMode/[System]/`; `tests/integration/[system]/` means
`StarHaul/Assets/Tests/PlayMode/[System]/`.

```
production/qa/
  evidence/       # Screenshot logs and manual test sign-off records
```

> **Manual evidence lives under `production/qa/evidence/`, not `tests/`** — that
> is where every consumer reads it.

### Referencing game code

A test assembly cannot see the default `Assembly-CSharp`; it references other
`.asmdef`s by name. When the ADR-0004 (D4) assemblies exist, add them to the
`references` of `EditModeTests.asmdef` / `PlayModeTests.asmdef` — e.g.
`"StarHaul.Core"`, `"StarHaul.Simulation"`. Tests touching `StarHaul.DevTools`
must carry its define constraint (`UNITY_EDITOR || DEVELOPMENT_BUILD`).

## Running Tests

Use the editor executable (`Unity` on `PATH` may be Unity's separate CLI, not
the editor). From the repository root:

```
"C:/Unity/Editor/6000.3.29f1/Editor/Unity.exe" -batchmode -runTests -projectPath StarHaul -testPlatform EditMode -testResults test-results/editmode.xml
"C:/Unity/Editor/6000.3.29f1/Editor/Unity.exe" -batchmode -runTests -projectPath StarHaul -testPlatform PlayMode -testResults test-results/playmode.xml
```

Exit **0** when every test passes, **2** when any fails. Exit 1 or 3 is a FAIL
too: 1 is a compile error, which writes no results file, and 3 a failed run.
So is 4 (an unknown `-testPlatform`), and any other non-zero exit.
Delete the results file before each run so an old file is never read as a new
result. Read the `<test-run>` element of the results file: `testcasecount="0"`
means nothing was compiled or found — report it as not assessed, never as a
pass. Do not add `-quit`; `-runTests` exits by itself. Play Mode is a separate
run with its own results file; an Edit Mode run never runs the tests in
`Assets/Tests/PlayMode/`, so `/smoke-check` runs both. Only one Unity process
may have the project open at a time — close the editor first.

## Test Naming

Names follow the engine's language (`.claude/rules/test-standards.md`):
- **Unity**: class `[System]Tests` in `[System]Tests.cs`, method `[Scenario]_[Expected]`
  — `CombatTests.cs` → `BaseAttack_ReturnsExpectedDamage()`

## Story Type → Test Evidence

| Story Type | Required Evidence | Location |
|---|---|---|
| Logic | Automated unit test — must pass | `StarHaul/Assets/Tests/EditMode/[System]/` |
| Integration | Integration test OR playtest doc | `StarHaul/Assets/Tests/PlayMode/[System]/` |
| Visual/Feel | Screenshot + lead sign-off | `production/qa/evidence/` |
| UI | Retained screenshot of each screen touched | `production/qa/evidence/` |
| Config/Data | Smoke check pass | `production/qa/smoke-*.md` |

## CI

Tests run automatically on every push to `main` and on every pull request.
A failed test suite blocks merging. The workflow needs the repository secrets
`UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` (see GameCI's activation
docs); add them in GitHub before the first run.
