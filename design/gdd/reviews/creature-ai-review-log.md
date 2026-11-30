# Creature AI — Review Log

## Review — 2026-11-29 — Verdict: NEEDS REVISION
Review mode: full · Workflow: full
Scope signal: L
Specialists: game-designer, systems-designer, ai-programmer, qa-lead, creative-director
Blocking items: 14 | Recommended: 25
Summary: Neither attack worked as written: a moving player was never bitten, a reacting player could not stun in time, and the spitter never fired (see_m 0 vs CanSee). Hunters at levels 2-3 failed F1; hunter rules were stale against Hunter Escalation; movement, RNG and stun-state rules were underspecified. Fixes are rule and number changes, not a redesign.
Prior verdict resolved: First review
Findings:
- [BLOCKING] R6/R1: spitter never lobs (see_m 0, CanSee false)
- [BLOCKING] R4/F1: moving player never bitten; add lunge, F5
- [BLOCKING] Player Fantasy/R7/F3: stun after the tell impossible; windup 0.8, stun_drill 0.4
- [BLOCKING] F1: hunters fail at levels 2-3 (Hunter Escalation bite_step)
- [BLOCKING] F2/R7/R9/AC13/OQ1: stale vs Hunter Escalation
- [BLOCKING] Core Rules tension (a): sight-shortening rule missing
- [BLOCKING] F3: mismatched distance bases, missing vars, /0 for spitter
- [BLOCKING] Tuning Knobs: load checks hard-coded or reference absent fields
- [BLOCKING] R8/Edge Cases: walls vs local avoidance; movement model
- [BLOCKING] R11/R2: shared RNG order-dependent
- [BLOCKING] States: stun undefined outside Winding up/Lobbing
- [BLOCKING] R1/R6: spitter awake forever behind rock
- [BLOCKING] Acceptance Criteria: AC8/9 contradict; no AC for hunter Gone, stun no-restart, safe edge
- [RECOMMENDED] see creature-ai-review-specialists.md
(receipt: run review-receipts.sh hash on the revised doc when applied)
