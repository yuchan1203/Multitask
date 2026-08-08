# Multitask Classic remake port specification

Status: M1 source audit complete; Unity gameplay implementation not started.

This document separates confirmed source behavior from proposed remake behavior. Generated counts and dependency tables are in `Docs/SourceAudit/Generated`.

## Evidence and confidence

Confirmed by static source analysis:

- Scratch 3 project with 1 stage, 47 sprites, 4,833 blocks, and 197 top-level scripts.
- 11 minigame families, 322 costumes, 64 sounds, 79 variables, 7 lists, and 16 broadcasts.
- No cloud variables and no hardware extensions.
- Pen and music are the only Scratch extensions.
- All referenced media files are present.

Confirmed by executing the packaged HTML at a 1440×1080 4:3 viewport:

1. TurboWarp displays a `Click to start` audio/user-gesture launcher.
2. The animated four-color `MULTI TASK` intro appears.
3. Holding an `any key` input advances to the main menu.
4. The main menu exposes a central game entry and a lower-right catalog entry.
5. Selecting the game entry opens the diagonal difficulty selector.
6. Selecting Normal opens the first instruction overlay.
7. Holding Left Arrow starts the first `피하기` training segment in the upper-left quadrant.

The HTML remained playable. Its console emitted stale Scratch monitor warnings for deleted or renamed sprites; these monitors are not authoritative UI and should not be ported.

Not yet runtime-verified:

- Complete success and failure sequences for every difficulty.
- Every minigame and every random four-game combination.
- Catalog paging and back-navigation edge cases.
- Exact audio timing and every graphical effect.

## Original application flow

The source defines these stage backdrops:

```text
인트로화면
기초설정화면
메인화면
난이도선택화면
게임화면
도감화면
download
```

The port should initially model the flow as explicit states:

```text
Boot → Intro → Main Menu → Difficulty Select → Session Setup
     → Training Slot 1 → Training Slot 2 → Training Slot 3
     → Full Multitask Run → Success/Failure → Retry or Main Menu

Main Menu → Catalog → Main Menu
```

`기초설정화면` and `download` must be treated as source states until their reachability is proven; they must not silently become production scenes.

## Difficulty model

The visible difficulty costumes and source assignments give the following table:

| Source difficulty ID | Label | Starting HP | Full-run time |
|---:|---|---:|---:|
| 1 | 매우 쉬움 | 100 | 10 seconds |
| 2 | 쉬움 | 80 | 30 seconds |
| 3 | 보통 / Normal | 60 | 60 seconds |
| 4 | 어려움 | 40 | 90 seconds |
| 5 | 매우 어려움 | 20 | 120 seconds |
| 6 | hidden final mode | 1 | 150 seconds |

Difficulty 6 is unlocked in the Scratch source by answering `1203` to:

> VERY HARD 난이도를 깨고 얻은 숫자 4자리를 입력해 주세요

For the remake, the values must move into `DifficultyDefinition` data assets. The hidden mode and code should remain source-compatible during the first vertical slice; a later UX decision may replace the raw text prompt with a clearer unlock flow.

## Session setup and training cadence

The source uses four game slots and a four-item start-key list. It selects game IDs from a 64-slot space while excluding 42 entries. The 22 currently allowed IDs are:

```text
1, 2, 3, 8, 9, 10, 11, 16, 17, 18, 19,
25, 26, 27, 33, 34, 35, 41, 42, 43, 49, 57
```

Source custom blocks named `중복 게임 등장 방지` and `밴하기` participate in selection cleanup. Unity should replace the numeric/banned-list algorithm with typed `MinigameDefinition` data while preserving equivalent combination rules.

The confirmed Scratch training sequence is:

1. Reset the running-slot state and show slot 1 instructions.
2. Wait until the slot 1 start key is held.
3. Start slot 1 for 10 seconds, then broadcast Stop.
4. Show slot 2 instructions and wait for its start key.
5. Start slot 2 for 15 seconds, then broadcast Stop.
6. Show slot 3 instructions and wait for its start key.
7. Start slot 3 for 20 seconds, then broadcast Stop.
8. Show slot 4 instructions and wait for its start key.
9. Enter running state 4, broadcast Start, and begin the difficulty timer.
10. When the timer reaches zero and the session has not failed, broadcast Success.

This gradual introduction is part of the game's identity and should be preserved, but the remake may shorten repeated transitions and show clearer progress such as `연습 2/4`.

## Minigame inventory

| Family | Source targets | Core interaction | Main porting risks |
|---|---:|---|---|
| 피하기 | 2 | Left/Right movement and hazards | pooling, object collision, effects |
| 쏘기 | 3 | Left/Right aiming or movement and projectiles | pooling, collisions, large logic set |
| 받기 | 2 | Left/Right collection | pooling, collision, effects |
| 칸피하기 | 2 | A/D lane avoidance | pixel/color collision |
| 균형 | 2 | Left/Right balancing | object and color collision |
| 점프 | 2 | Space jump timing | pooling and collision |
| 양궁 | 3 | Up Arrow timing/action | pooling and collision |
| 날기 | 2 | Space vertical control | pooling, collision, effects |
| 들어가기 | 2 | WASD/arrow directional movement | broad input set and collision |
| 칸피하기XY | 3 | WASD/arrow two-axis movement | object plus color collision |
| 클릭 | 2 | Space/gauge behavior in source logic | 100-frame gauge art, effects, music extension |

The catalog has one costume/page for each of these 11 families.

## Shared source state to replace

The following Scratch globals represent session responsibilities rather than arbitrary variables:

| Scratch state | Unity responsibility |
|---|---|
| `게임-난이도` | `DifficultyDefinition` selected by the session |
| `게임-체력` | `RunSession.Health` |
| `게임-남은시간` | `RunSession.RemainingTime` |
| `게임-현재실행?` | explicit training/running session state |
| `게임선택-어떤게임할지 알려줌` | four typed slot definitions |
| `게임안내-어떤 키로 시작` | four Input Action references |
| `안하는 게임 리스트` | authoring-time compatibility/selection rules |
| `기본-배경전환` | application state transition request |

Scratch broadcasts should become typed events or direct state transitions. The generated `broadcasts.md` file records all source senders and receivers.

## Required Unity boundaries for M2

M2 should introduce only the minimum architecture needed by the first vertical slice:

- `AppFlowController`: Intro, Main Menu, Difficulty Select, Session, Result, Catalog.
- `RunSession`: difficulty, health, time, phase, and four slot definitions.
- `InputRouter`: keyboard/mouse Input Actions with held-state support.
- `GameEventBus`: typed Start, Stop, Damage, Success, Failure, and Reset events.
- `IMinigameModule`: initialize, start, stop, reset, and result reporting.
- `PoolService`: deterministic replacement for Scratch clones.
- `DifficultyDefinition` and `MinigameDefinition`: data instead of numeric block constants.
- `ScratchCoordinateAdapter`: temporary helper for importing source pivots and positions.

Do not implement a generic Scratch interpreter. Do not expose raw Scratch variable or broadcast strings throughout gameplay code.

## Intentional remake defaults

| Area | M1 default |
|---|---|
| Input latency | Use Unity held-state input and time-based movement; do not require a long polling hold. |
| Collision | Start from source pivots, then use visible and slightly forgiving hit regions. Preserve color-mask behavior only where it changes gameplay. |
| Frame rate | Tune against 60 FPS while keeping gameplay delta-time based. Validate at 30, 60, and 120 FPS. |
| Layout | Preserve the four-region multitask identity while redesigning instructions and status UI for readability. |
| Difficulty | Preserve source HP/time values for the vertical slice, then tune only through data assets. |
| Training | Preserve the four-step introduction; improve progress feedback and skip/retry clarity. |
| Audio | Preserve source audio as reference; route all playback through one Unity service. |
| Legacy sprites | Treat `안필요//...` targets and stale monitors as audit candidates, not automatic port requirements. |

## M1 risks carried into M2

1. Scratch uses concurrent scripts, 66 broadcast receivers, and 41 clone-creation blocks. Unity event ordering must be deterministic.
2. There are 49 object-touch reporters and 24 color/pixel-touch reporters. Collider-only replacement may alter difficulty.
3. A short synthetic key tap did not reliably pass the original `key pressed?` polling loop; held input did. Unity must respond immediately while preserving hold mechanics where intended.
4. Sixty-four graphic-effect changes and the pen-rendered health bar require visual substitutes.
5. The HTML logs 19 stale monitor warnings. The remake should rebuild diagnostics and HUD rather than importing Scratch monitor definitions.
6. The `안필요//...` naming is evidence, not proof of dead code. Reachability must be checked before excluding its assets or behavior.

## M1 acceptance record

- [x] Canonical source identified and hashed.
- [x] SB3 and unpacked JSON equivalence verified.
- [x] Asset completeness verified.
- [x] Target, opcode, asset, script, variable, list, and broadcast inventories generated.
- [x] Minigame families and first implementation waves identified.
- [x] Packaged HTML boot and first gameplay path executed.
- [x] Difficulty and training cadence extracted from source.
- [x] M2 architecture boundaries and default remake decisions recorded.
- [ ] All minigames runtime-captured; intentionally deferred to their implementation waves.
