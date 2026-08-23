# 작업 내역서: 미니게임 속도·레인·화살표 튜닝

- 완료 시각: 2026-08-23 19:38:00 KST
- 작업자: agent (Auto)
- 요청: 양궁 화살 속도 증가·과녁 위/아래 랜덤, 피하기 총알 2×·대포알 1.5×, 칸 피하기 레인 좌표·화살표 방향 수정, MCP 검증 및 스크린샷
- 상태: 완료

## 결정

- 양궁 화살 속도: 420 → **630** (1.5×, Scratch 14/frame 대비 체감 향상)
- 과녁: 50% 확률로 위·아래 등장, 아래 등장 시 Y 스케일 반전으로 시각 방향 유지
- 피하기: 총알 **180**, 대포알 **135** (별도 상수 분리)
- 칸 피하기: `lane-background.svg` 5레인 중심 fraction 하드코딩, 배경 width(500) 기준 좌표
- 화살표 회전: `lane-hazard` 스프라이트 기본 방향 **위(0°)** 기준으로 재정의 (down=180°, right=-90°, left=90°)
- WS 모드: 배경 Image 90° 회전 (factory + verifier)

## 변경 내용

| 파일 | 내용 |
|------|------|
| `ArcheryMinigameModule.cs` | ArrowSpeed 630, bidirectional target spawn/move, `SetTargetDescendingForTest` |
| `DodgeMinigameModule.cs` | ProjectileSpeed 180, HeavyProjectileSpeed 135 |
| `LaneDodgeMinigameModule.cs` | SVG lane fractions, arrow rotation fix, spawn edge param honor |
| `MinigameModuleFactory.cs` | WS 모드 LaneBackground 90° 회전 |
| `DodgeWsOrientVerifier.cs` | Lane facing 기대값 갱신, `ArcheryMinigameVerifier` 추가 |
| `CoreEditModeTests.cs` | Archery/Lane 테스트 갱신 |

## 검증

- EditMode: Archery 2, Dodge 2, Lane 2 — 전부 PASS
- MCP: Archery/Dodge WS/Lane WS/Lane AD Verifier ok=true
- 스크린샷: `Docs/Evidence/MinigameTuning_2026-08-23/*.png` (4장)
- Play Mode 종료 시 Verifier NRE(Context null) — 기존 Verifier 패턴, 기능 검증에는 영향 없음

## 남은 위험과 다음 작업

- Verifier 오브젝트 Play Mode 종료 후 `Update()` NRE — `StopGame()` 또는 컴포넌트 비활성화로 정리 권장
- 실제 세션 HUD 슬롯에서 육안 확인(다중 슬롯 조합)은 미수행
- 양궁 화살 1.5× 배율은 사용자 체감에 따라 추가 조정 가능

## Git

- 커밋 없음 (미요청)
