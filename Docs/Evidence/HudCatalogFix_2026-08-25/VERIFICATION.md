# HUD·도감 수정 검증 (2026-08-25)

## 변경 요약

| 항목 | 결과 |
|------|------|
| 동작 키 리맵 표시 | 슬롯 제목·안내·키캡이 `RIGHT SHIFT` 대신 매핑된 `ENTER` |
| 미니게임 좌상단 제목 색 | 검정 (`000000FF`) |
| 운석 쏘기 속도 | 운석 60→90, 레이저 360→540 (1.5배). 스크린샷으로 속도는 측정하지 않음 |
| 도감 에셋 | `Catalog.asset` 1페이지 표시, 클릭 페이지 `{ACTION_KEYS}` → `ENTER 또는 SPACE` |

## EditMode

| 테스트 | 결과 |
|--------|------|
| `Phase6ActionKeyEditModeTests` (7) | PASS |
| `AllVariants_StartKeyAndKeycapMatchControlScheme` | PASS |
| `CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants` | PASS |
| `Shoot_VerticalMeteorsFaceTravelWithPlus90WhileMovingRight` | PASS |

## PlayMode

| 테스트 | 결과 |
|--------|------|
| `Settings_AccountCodeRoundTripAndRemapUpdateLabels` | PASS |

## MCP Play Mode

동작 A를 Enter로 리맵한 뒤 seed 9 조합(`jump-right-shift` 선행).

| 캡처 | 파일 |
|------|------|
| 안내 오버레이 키캡 ENTER | `slot-title-remap-instruction.png` |
| 실행 중 슬롯 제목 검정 + `점프 \| ENTER` | `slot-titles-black-running.png` |
| 도감 1페이지 | `catalog-page-from-asset.png` |

## 콘솔

게임플레이 오류 없음. MCP `eval` 누락 파라미터·타임아웃 로그만 있음 (검증 도구, 게임과 무관).
