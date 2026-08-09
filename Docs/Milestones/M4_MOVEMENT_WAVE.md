# M4 이동·충돌 미니게임 파동

Status: implementation complete on 2026-08-09 (Asia/Seoul)

M4 implements the second wave recommended by the M1 source audit: `칸피하기`, `칸피하기XY`, `날기`, and `점프`. It is delivered as a separate playable scene so the stable M3 `피하기 + 클릭` slice remains available for comparison.

## Four-region composition

| Slot | Family | Input | Remake behavior |
|---:|---|---|---|
| 1 | 칸피하기 | A / D | Move among five lanes while hazards descend |
| 2 | 칸피하기XY | Arrow keys | Move on a 5×5 grid while hazards cross from four edges |
| 3 | 날기 | Space | Flap through moving gaps while avoiding the ceiling and floor |
| 4 | 점프 | Enter | Jump over side-scrolling rocks |

`점프` uses Enter in this four-region composition to prevent its source Space input from conflicting with `날기`. The family behavior remains timing-based while the composition key is a remake-specific binding.

## Technical behavior

- All continuous movement uses `deltaTime` and is tested at 30 and 120 FPS.
- Lane and XY movement preserve the source's discrete-step identity and clamp to authored grids.
- Visible overlap boxes use 78–82% forgiveness instead of Scratch color-mask collision.
- Hazards and flight obstacle pairs use the shared M2 pool.
- Damage, stopping, retry, success, and failure continue through `RunSession` and the typed event flow.
- Eight original SVG references and three original WAV effects are imported into the Unity project.
- The catalog reports six implemented families across M3 and M4.

## Authoring and build

Unity menu:

```text
Multitask > M4 > Create or Refresh Movement Wave
Multitask > M4 > Build Windows Movement Wave
```

Batch setup:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\Users\USER\Desktop\Unity\01. Unity_Project_Files\2d_multitask_scratch\2d_multitask_scratch" `
  -executeMethod Multitask.Editor.M4ProjectSetup.RunFromCommandLine `
  -logFile "output\m4-setup.log"
```

Windows build output:

```text
Builds/MultitaskM4/Multitask.exe
```

## Automated acceptance

EditMode validates the discrete grid models, flight frame-rate consistency, jump landing, four M4 definitions, eight SVG sprites, three WAV clips, scene wiring, and Build Settings.

PlayMode loads `M4MovementWave.unity`, creates the four concrete module types, enters a simultaneous full run, and verifies clean success/module shutdown.

## Deferred beyond M4

- Projectile/target wave: 쏘기, 받기, 양궁.
- Precision/control wave: 균형, 들어가기.
- Random combinations spanning all implemented families and long-session balancing.
- Final animation, music mix, accessibility, localization, controller tuning, and distribution packaging.
