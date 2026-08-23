# 작업 내역서: 균형·받기·양궁·쏘기 튜닝

- 완료 시각: 2026-08-23 19:47:00 KST
- 작업자: agent (Auto)
- 요청: 균형 idle drift, 받기 1.5× 속도, 양궁 명중 타이밍, 쏘기 WS 레이아웃·테두리·광선 딜레이·방향
- 상태: 완료

## 결정

- 균형: 키 해제 후 `IdleDriftDegreesPerSecond=36°`로 마지막 방향 지속 기울기
- 받기: `ItemSpeed` 105→157.5
- 양궁: pivot 중심 AABB 대신 **화살 팁** 좌표 + 4 substep으로 고속 화살 tunneling 방지
- 쏘기 WS: 피하기·점프와 동일하게 **운석 좌→우**, **플레이어 우측**, **광선 좌발**(Z=90°)
- 쏘기: `BeamFireInterval=0.4s` (기존 0.1s), `EnsureRectMask` 적용

## 변경 파일

- `Phase2GameplayModels.cs` — BalanceMotionModel idle drift
- `CatchMinigameModule.cs` — ItemSpeed 157.5
- `ArcheryMinigameModule.cs` — ArrowTipHitsTarget, substeps
- `ShootMinigameModule.cs` — WS 레이아웃·회전·딜레이 전면 정리
- `MinigameModuleFactory.cs` — Shoot RectMask
- `DodgeWsOrientVerifier.cs` — ShootMinigameVerifier 추가
- `CoreEditModeTests.cs`, `Phase4ControlEditModeTests.cs` — 테스트 갱신

## 검증

- EditMode: Balance 4, Archery 2, Shoot 1 — PASS
- MCP: Shoot WS/AD, Archery — ok=true
- 증거: `Docs/Evidence/MinigameBalanceShoot_2026-08-23/`

## 남은 위험

- 쏘기 광선 0.4s 간격은 사용자 체감에 따라 추가 조정 가능
- 받기 1.5×는 EditMode만 검증(MCP 스크린샷 생략)

## Git

- 커밋 없음 (미요청)
