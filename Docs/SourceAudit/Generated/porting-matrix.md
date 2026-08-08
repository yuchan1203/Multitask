# Minigame porting matrix

This is a static-analysis starting point. Runtime behavior still has to be checked against the packaged HTML.

| Family | Scratch targets | Blocks | Scripts | Art | Audio | Inputs | Main risks |
|---|---|---:|---:|---:|---:|---|---|
| 균형 | 게임//균형 1, 게임//균형 2 | 177 | 8 | 2 | 1 | left arrow, right arrow | keyboard input, object collision, pixel/color collision |
| 날기 | 게임//날기 1, 게임//날기 2 | 197 | 11 | 4 | 1 | space | clone/pooling, graphic effects, keyboard input, object collision |
| 들어가기 | 게임//들어가기 1, 게임//들어가기 2 | 272 | 13 | 10 | 2 | a, d, down arrow, left arrow, right arrow, s, up arrow, w | clone/pooling, keyboard input, large script set, object collision |
| 받기 | 게임//받기 1, 게임//받기 2 | 330 | 10 | 11 | 3 | left arrow, right arrow | clone/pooling, graphic effects, keyboard input, large script set, object collision |
| 쏘기 | 게임//쏘기 1, 게임//쏘기 2, 게임//쏘기 3 | 484 | 16 | 5 | 4 | left arrow, right arrow | clone/pooling, graphic effects, keyboard input, large script set, object collision |
| 양궁 | 게임//양궁 1, 게임//양궁 2, 게임//양궁 3 | 250 | 14 | 7 | 4 | up arrow | clone/pooling, keyboard input, object collision |
| 점프 | 게임//점프 1, 게임//점프 2 | 173 | 10 | 3 | 3 | space | clone/pooling, keyboard input, object collision |
| 칸피하기 | 게임//칸피하기 1, 게임//칸피하기 2 | 319 | 10 | 11 | 4 | a, d | clone/pooling, keyboard input, large script set, pixel/color collision |
| 칸피하기XY | 게임//칸피하기XY 1, 게임//칸피하기XY 2, 게임//칸피하기XY 3 | 378 | 16 | 3 | 4 | a, d, down arrow, left arrow, right arrow, s, up arrow, w | clone/pooling, graphic effects, keyboard input, large script set, object collision, pixel/color collision |
| 클릭 | 게임//클릭 1, 게임//클릭 2 | 216 | 9 | 101 | 0 | space | clone/pooling, graphic effects, keyboard input, music extension, object collision, pixel/color collision |
| 피하기 | 게임//피하기 1, 게임//피하기 2 | 365 | 14 | 19 | 3 | left arrow, right arrow | clone/pooling, graphic effects, keyboard input, large script set, object collision |

## Recommended implementation waves

1. Vertical slice: 피하기 + 클릭
2. Movement/collision: 칸피하기, 칸피하기XY, 날기, 점프
3. Projectile/target: 쏘기, 받기, 양궁
4. Precision/control: 균형, 들어가기
5. Shared failure display, guide overlays, catalog, and number HUD
