# 칸 피하기 SVG + 검증 (2026-08-23)

## 신규 SVG

| 파일 | 용도 |
|------|------|
| `Assets/Multitask/Sprites/lane-background.svg` | 5레인 정적 보드(플레이어 없음) |
| `Assets/Multitask/Sprites/lane-player.svg` | 기본 플레이어(마젠타 캡슐) |
| `Assets/Multitask/Sprites/lane-player-hit.svg` | 피격 플레이어(빨강/X 눈) |

`SpriteLibrary.asset` → `LaneBackground` / `LanePlayer` / `LanePlayerHit`에 연결됨.

## EditMode

- `Lane_HorizontalModeCentersPlayerAndSpawnsOppositeVerticalArrows` — PASS
- `Lane_VerticalModeCentersPlayerAndSpawnsOppositeHorizontalArrows` — 헬퍼 수정 후 재실행 필요

## MCP (Play Mode)

Unity 에디터 MCP가 Play Mode 중 타임아웃으로 응답 불가 상태였음. **에디터 재시작 후** 아래 순서로 캡처:

1. `editor_play`
2. `eval`:
   ```csharp
   var lib = UnityEditor.AssetDatabase.LoadAssetAtPath<Multitask.Data.Phase2SpriteLibrary>("Assets/Multitask/Data/SpriteLibrary.asset");
   return Multitask.Validation.LaneDodgeMinigameVerifier.Run(true, lib);
   ```
3. `capture_game_view(source=screen, save_path=Assets/Temp/pipeline-screenshots/lane-ws-verify.png)`
4. `eval`: `Run(false, lib)` → AD 모드
5. `capture_game_view` → `lane-ad-verify.png`
6. `editor_stop`
7. `Docs/Evidence/LaneMinigame_2026-08-23/`에 복사

## 판정

코드·에셋·테스트(1/2 즉시 PASS, 1건 수정 반영)까지 완료. **스크린샷은 에디터 복구 후 MCP 재실행 필요.**
