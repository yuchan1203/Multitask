# Clip / Jump center / Right Shift combo — 2026-08-24

## Jump player center

- `JumpMinigameVerifier.Run()`: `ok=true`, `playerCentered=true`, `playerStartX=0`, faces left, rocks roll right.
- Overlay capture: `jump-player-center-overlay.png` (white player at horizontal center, rock to the left, fully inside the mask).

## Dual Right Shift

- Vertical slice in `Main.unity` is now `받기 ←→ | 점프 RIGHT SHIFT | 피하기 WS | 양궁 SPACE` (`sliceValid=true`, `sliceRightShift=1`).
- 1500 generator seeds: `dualRightShift=0`, `dualSpace=0`, `invalid=0`.
- EditMode `CombinationGenerator_NeverPairsTwoRightShiftOrTwoSpaceActions` passed.

## Edge padding

- PlayArea yMax lowered below slot titles (0.84 vs title 0.87–0.98).
- Home/move insets restored to ~half sprite + 4px.
- Dodge WS overlay: `dodge-ws-edge-padded.png`; player X moved from 706.6 to 702.6 after the extra 4px pad.
