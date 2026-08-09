# M2 minimum core

Status: complete on 2026-08-09 (Asia/Seoul)

M2 provides the minimum deterministic runtime needed for the `피하기 + 클릭` vertical slice. It intentionally contains no production UI and no completed minigame behavior.

## Runtime boundaries

- `AppFlowController`: validates Boot, Intro, Main Menu, Difficulty, Setup, Training, Full Run, Result, and Catalog transitions.
- `RunSession`: owns four unique minigame slots, health, timer, training state, full-run success, damage failure, reset, and stop.
- `GameEventBus`: replaces raw Scratch broadcast strings with typed event messages and disposable subscriptions.
- `InputRouter`: wraps the Unity Input System with held, pressed-this-frame, and Vector2 reads.
- `IMinigameModule` and `MinigameModuleBase`: define initialize, start, stop, and reset lifecycle boundaries.
- `MultitaskBootstrap`: wires services, modules, four training slots, the full run, retry, and main-menu return.
- `PoolService`: replaces Scratch clone creation with reusable GameObjects.
- `ScratchCoordinateAdapter`: maps the 480×360 Scratch stage, centered coordinates, and top-origin costume pivots.

## Generated authoring assets

The idempotent editor setup creates:

- Six `DifficultyDefinition` assets with the source HP/time values and hidden final unlock metadata.
- Eleven `MinigameDefinition` assets mapped to the original Scratch target names.
- `Assets/Multitask/Scenes/M2Core.unity`, containing one camera and a wired `MultitaskCore` bootstrap object.

Run from the Unity menu:

```text
Multitask > M2 > Create or Refresh Core Assets
```

Or in batch mode:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\Users\USER\Desktop\Unity\01. Unity_Project_Files\2d_multitask_scratch\2d_multitask_scratch" `
  -executeMethod Multitask.Editor.M2ProjectSetup.RunFromCommandLine `
  -logFile "output\m2-setup.log"
```

## Automated acceptance

EditMode covers:

- legal and illegal application transitions;
- session success, damage failure, and typed events;
- Scratch coordinate and costume-pivot conversion;
- pooled-object reuse;
- six difficulty assets, eleven minigame assets, input wiring, and M2 scene components.

PlayMode covers:

- application flow into session setup;
- each of four training slots starting alone and stopping cleanly;
- all four placeholder modules running together;
- timer-based success stopping every module;
- retry returning the session to Ready;
- return to Main Menu leaving the session Stopped.

## Deferred to M3

- Production menu, difficulty, instruction, HUD, result, and catalog UI.
- Scratch art and audio import pipeline into Unity assets.
- `피하기` and `클릭` implementations and their collision/input tuning.
- Build Settings and distributable builds.
