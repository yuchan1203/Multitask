# 미니게임 튜닝 검증 (2026-08-23)

## 변경 요약

| 게임 | 변경 |
|------|------|
| 양궁 | 화살 속도 420→630, 과녁 위/아래 랜덤 등장 |
| 피하기 | 총알 90→180 (2×), 대포알 90→135 (1.5×) |
| 칸 피하기 | `lane-background.svg` 레인 중심 좌표 정렬, 화살표 방향(위쪽 기본) 수정, WS 모드 배경 90° 회전 |

## EditMode 테스트

| 테스트 | 결과 |
|--------|------|
| `Archery_ChargesReleasesAndResolvesArrowTargetCollision` | PASS |
| `Archery_MissedTargetAppliesFourteenToSixteenDamage` | PASS |
| `Dodge_PlayerSitsOnBottomForHorizontalAndRightForVertical` | PASS |
| `Dodge_VerticalHazardsFaceTravelDirectionWithPlus90` | PASS |
| `Lane_VerticalModeCentersPlayerAndSpawnsOppositeHorizontalArrows` | PASS |
| `Lane_HorizontalModeCentersPlayerAndSpawnsOppositeVerticalArrows` | PASS |

## MCP Play Mode

순서: `editor_play` → `eval` Verifier → `capture_game_view(source=screen)` → `editor_stop`

| Verifier | 결과 | 스크린샷 |
|----------|------|----------|
| `ArcheryMinigameVerifier.Run()` | ok=true, arrowDelta=73.5 | `archery-verify.png` |
| `DodgeWsOrientVerifier.Run()` | ok=true | `dodge-ws-verify.png` |
| `LaneDodgeMinigameVerifier.Run(true)` | ok=true (WS) | `lane-ws-verify.png` |
| `LaneDodgeMinigameVerifier.Run(false)` | ok=true (AD) | `lane-ad-verify.png` |

## 콘솔

Play Mode 종료 직후 Verifier 오브젝트의 `Update()` NRE(Context null)가 기록됨 — Verifier 수명 주기 이슈이며 게임플레이 로직과 무관.

## 판정

6개 EditMode + 4개 MCP Verifier 모두 PASS. 스크린샷 4장 보관 완료.
