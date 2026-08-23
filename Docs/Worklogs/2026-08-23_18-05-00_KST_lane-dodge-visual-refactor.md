# 칸 피하기 비주얼·로직 리팩터 (2026-08-23)

## 변경 요약

| 항목 | 이전 | 이후 |
|------|------|------|
| 에셋 | 보드 10장(5칸×2상태) + 화살표 1 | **배경 1 + 플레이어 2(기본/피격) + 화살표 1** |
| 플레이어 | 보드 의상에 위치 baked / 마커 숨김 | 가운데 축 고정 + 이동 축으로 5칸 이동 |
| WS(↑↓/WS) | 보드 90° 회전, 좌측 고정, 좌→우 화살표만 | **가로 중앙**, 세로로 긴 플레이어, **좌·우 양방향** 화살표 |
| AD(←→/AD) | 하단 고정, 위→아래 화살표만 | **세로 중앙**, 가로로 긴 플레이어, **위·아래 양방향** 화살표 |
| 화살표 | 회전 없음 | 진행 방향 회전 + `dodge-warning` 테두리 예고 |

## 에셋 매핑 (`SpriteLibrary.asset`)

- `LaneBackground` ← `lane-board-3` (정적 레인 보드)
- `LanePlayer` ← `enter-player`
- `LanePlayerHit` ← `enter-player-fail`
- `LaneBoards` / `LaneHitBoards` → 빈 배열 (레거시 composite 제거)

## 코드

- `LaneDodgeMinigameModule.cs` — 전면 재작성
- `MinigameModuleFactory.cs` — 배경/플레이어/경고 스프라이트 연결
- `Phase2SpriteLibrary.cs`, `Phase2VisualAssetSetup.cs`
- `LaneDodgeMinigameVerifier` — Play Mode MCP 검증용
- EditMode: `Lane_VerticalMode…`, `Lane_HorizontalMode…`

## 검증 (MCP)

Unity 응답 지연으로 스크린샷 캡처는 에디터 재시작 후 수행:

1. `editor_play`
2. `eval`: `Multitask.Validation.LaneDodgeMinigameVerifier.Run(true)` (WS), `Run(false)` (AD)
3. `capture_game_view(source=screen)`
4. `editor_stop`
