# Dodge WS 총알 방향 검증 (Z=+90)

- 시각: 2026-08-22 01:25 KST
- 도구: Unity Pipeline (`unity command` / `com.unity.pipeline`) — Cursor MCP 카탈로그의 `unity` 서버는 이번 세션 미노출, 동일 스택 CLI로 검증
- 수정: `SideTravelZDegrees` `-90` → `+90` (요청: WS에서 180° 회전)

## Eval 결과

```json
{
  "ok": true,
  "playerZ": 90,
  "hazardZ": 90,
  "expectedZ": 90,
  "playerPosX": 704.3,
  "playerPosY": 0,
  "activeHazards": 2,
  "visibleHazards": 2
}
```

## 스크린샷

- 원본: `Assets/Temp/pipeline-screenshots/dodge-ws-orient.png`
- 사본: `Docs/Evidence/DodgeWsOrient_2026-08-22/dodge-ws-orient.png`
- 화면 상단 라벨: `OK WS Z=+90 player=90 hazard=90`
- 레이아웃: 발사체 좌측, 플레이어 우측 (WS 좌→우 진행축)

## 판정

**통과** — WS 수직형 발사체·플레이어 localEuler Z = +90°.
