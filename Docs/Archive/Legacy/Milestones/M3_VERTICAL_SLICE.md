# M3 피하기 + 클릭 수직 슬라이스

Status: implementation complete on 2026-08-09 (Asia/Seoul)

M3 turns the deterministic M2 core into a playable remake slice. It preserves the four-region identity and confirmed Scratch rules while replacing frame-bound movement, monitor UI, pen rendering, and raw broadcasts with responsive Unity systems.

## Playable flow

```text
Intro → Main Menu → Difficulty Select → Session Setup
      → Training 1/4 → Training 2/4 → Training 3/4 → Training 4/4
      → Full Run → Success / Failure → Retry / Main Menu

Main Menu → Catalog → Main Menu
```

The six M2 difficulty assets remain authoritative. The hidden final difficulty still accepts the source-compatible code `1203`.

## Four-region slice

| Slot | Game | Input | Remake behavior |
|---:|---|---|---|
| 1 | 피하기 | Left / Right | Accelerated horizontal movement; top-down projectiles |
| 2 | 클릭 | Space | Repeated presses maintain the draining gauge |
| 3 | 피하기 | W / S | Accelerated vertical movement; side projectiles |
| 4 | 클릭 | Enter | Repeated presses maintain the draining gauge |

The first three practice steps preserve the source durations of 10, 15, and 20 seconds. The fourth prompt launches the full run, matching the confirmed source cadence. `연습 건너뛰기` and Enter provide the remake's faster repeat path.

## Source-compatible rules

- Dodge hazards spawn every 1–2 seconds.
- Dodge collisions apply a random 4–6 HP loss.
- Click input restores 10 gauge points.
- Gauge depletion applies a random 9–11 HP loss and resets the gauge.
- Difficulty HP and full-run time come only from `DifficultyDefinition` assets.
- Movement and gauge decay are delta-time based and are not tied to Scratch's frame loop.
- Hit regions use visible rectangular overlap reduced to 82% for slightly forgiving collisions.

## Remake UI and feedback

- Responsive 1920×1080 reference canvas with a dark four-color arcade palette.
- Dedicated intro, main menu, difficulty, session, result, unlock, and catalog screens.
- Clear practice progress, instructions, health fill, timer, result summary, retry, and main-menu actions.
- Original Scratch player, projectile, heavy projectile, and click-button SVGs imported as Unity vector sprites.
- Original projectile, heavy-projectile, and hit WAV files routed through one `GameAudioService`.
- Click feedback uses a short generated tone and pooled confetti; dodge hazards also use the shared M2 pool.

## Authoring and build

Run from the Unity menu:

```text
Multitask > M3 > Create or Refresh Vertical Slice
Multitask > M3 > Build Windows Vertical Slice
```

Batch setup:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\Users\USER\Desktop\Unity\01. Unity_Project_Files\2d_multitask_scratch\2d_multitask_scratch" `
  -executeMethod Multitask.Editor.M3ProjectSetup.RunFromCommandLine `
  -logFile "output\m3-setup.log"
```

Windows build output:

```text
Builds/MultitaskM3/Multitask.exe
```

The build method uses `M3VerticalSlice.unity` explicitly, so it remains deterministic even if a developer has unrelated local Build Settings entries.

## Automated acceptance

EditMode covers:

- 30, 60, and 120 FPS movement consistency;
- click gauge recovery, decay, depletion, and reset;
- four M3 variants, six difficulties, source sprites, source audio, scene wiring, and Build Settings.

PlayMode covers:

- runtime UI creation and Intro state;
- menu and difficulty navigation;
- four initialized modules and simultaneous full-run start;
- timer success and module shutdown;
- retry, damage failure, result UI, main-menu return, and catalog navigation.

## Deferred beyond M3

- The remaining nine minigame families.
- Final animation, music mix, accessibility settings, localization, and controller tuning.
- Full random combination rules and long-session balance passes.
- Platform builds beyond Windows and distribution packaging.
