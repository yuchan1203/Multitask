# 점프 미니게임 검증 (2026-08-23)

- 도구: Unity MCP (`project-0-2d_multitask_scratch-unity`) — `editor_play` → `eval` → `capture_game_view(source=screen)` → `editor_stop`
- 보조: Pipeline CLI (`unity command eval` / `run_tests`)

## Eval (`JumpMinigameVerifier.Run`)

```json
{
  "ok": true,
  "hasMask": true,
  "playerRight": true,
  "playerFacesLeft": true,
  "playerScaleX": -1,
  "rockStartX": -138.8,
  "rockEndX": -81.2,
  "rockMovedRight": true,
  "rockRotated": true,
  "obstacleSpeed": 144,
  "airtimeSeconds": 1.2,
  "peakHeight": 156,
  "activeObstacles": 1
}
```

## EditMode

- `Jump_ObstaclesSpawnLeftRollRightWithRotation` — PASS
- `Jump_ObstaclesUse144SpeedAndPlayerFacesLeftOnRight` — PASS

## 스크린샷 (Play Mode, `source=screen`)

- 원본: `Assets/Temp/pipeline-screenshots/jump-minigame-verify.png` (50,238 bytes)
- 증거: `Docs/Evidence/JumpMinigame_2026-08-23/jump-minigame-verify.png`
- 오버레이 문구: `OK jump mask player<- rock roll air=1.2s peak=156` — 마스크·플레이어 좌향·바위 굴림·체공/최고 높이 확인

## 판정

**통과** — 좌→우 굴림·회전·RectMask2D·우측 플레이어·좌향(scale -1)·속도 144·체공 1.2s·최고 156
