# Multitask remake documentation

## Start here

- `Baseline/M0_BASELINE.md`: frozen source hashes, Unity/Git starting state, and default decisions.
- `SourceAudit/REMAKE_PORT_SPEC.md`: confirmed original behavior and M2 architecture boundaries.
- `SourceAudit/Generated/README.md`: generated integrity and project-scale summary.
- `Planning/PHASE1_CHECKPOINT.md`: M0~M4 classification, current acceptance state, risks, and user test checklist.
- `Planning/PHASE2_DETAILED_PLAN.md`: M5~M9 scope, architecture, milestone gates, test strategy, and completion criteria.

## Generated reference

Files under `SourceAudit/Generated` are overwritten by `Tools/ScratchAudit/audit-scratch.mjs`. Do not place hand-written decisions in that directory.

- `targets.md`: sprite/target inventory and dependencies.
- `broadcasts.md`: source event map.
- `variables-and-lists.md`: initial global data.
- `porting-matrix.md`: minigame implementation grouping.
- `assets.csv`: costume/sound import manifest and Scratch pivots.
- `opcode-usage.csv`: source feature usage.
- `scripts.csv`: top-level entry points.
- `audit-summary.json`: complete machine-readable report.

## Current phase state

- Phase 1 (M0~M4): implementation and repository checkpoint complete; user play-feel/UI approval remains the Phase 2 entry gate.
- Phase 2 (M5~M9): detailed plan drafted; implementation begins after the Phase 1 checkpoint gate.

## Milestone state

- M0: complete.
- M1: complete, with full per-minigame runtime capture intentionally deferred to implementation waves.
- M2: complete; see `Milestones/M2_CORE.md`.
- M3: complete; see `Milestones/M3_VERTICAL_SLICE.md` for the playable `피하기 + 클릭` remake slice.
- M4: complete; see `Milestones/M4_MOVEMENT_WAVE.md` for the playable `칸피하기 + 칸피하기XY + 날기 + 점프` wave.
