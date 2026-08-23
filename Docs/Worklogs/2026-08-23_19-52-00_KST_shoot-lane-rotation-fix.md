# 작업 내역서: 쏘기·칸피하기 스프라이트 회전 보정

- 완료 시각: 2026-08-23 19:52:00 KST
- 작업자: agent (Auto)
- 요청: 인게임 스크린샷 기준 쏘기 비행선·칸피하기 화살표를 왼쪽(반시계) 90° 회전
- 상태: 완료

## 결정

- 쏘기 WS: `scale.x` 미러 대신 플레이어 **Z=90°** (위→좌). 운석(우→좌 진행)은 **Z=-90°**
- 칸피하기: 화살표 4방향 상수 전체 **+90°** (up=90, down=270, right=0, left=180)

## 변경 파일

- `ShootMinigameModule.cs`
- `LaneDodgeMinigameModule.cs`
- `CoreEditModeTests.cs`, `DodgeWsOrientVerifier.cs`

## 검증

- EditMode: Lane 2, Shoot 1 — PASS
- MCP: `ShootMinigameVerifier(true)` ok, `LaneDodgeMinigameVerifier(false)` ok
- 스크린샷: `Assets/Temp/pipeline-screenshots/shoot-ws-rotate-fix.png`, `lane-ad-rotate-fix.png`

## Git

- 커밋 없음 (미요청)
