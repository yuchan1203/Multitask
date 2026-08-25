# Phase 8.2 결과: 파스텔 테마 색

- 완료일: 2026-08-25 KST
- 선행: 8.1 기획, Gate P8-A(사용자 "다음 단계 승인합니다")
- 다음: 8.3 Release WebGL과 캔버스 정책

## 범위

- Jump idle이 무채색이 아니게 한다.
- Balance idle hue가 피격 빨강 대역(350°~12°) 밖으로 나간다.
- 테마 테스트의 채도 하한을 파스텔에 맞게 0.22에서 0.10으로 낮춘다.
- `GAME_DESIGN_SPEC` §15에 슬롯 테마 규칙을 병합한다.

Release 빌드와 itch 패키지는 이번 범위가 아니다.

## 색

기획 초안의 Balance `#C4EBF5`는 HSV가 약 192°라 Click(196.6°)과 4°밖에 안 떨어진다. 12° 간격 규칙을 지키려면 hue 168° 틸이 맞다. 저장값은 `#C4F5EB`다.

| 가족 | 이전 | 이후 | HSV |
|---|---|---|---|
| Jump | 무채색 `#CECECE` 근사 | `#EBF2C7` | hue 69.8°, sat 0.178 |
| Balance | hue 359° 분홍-빨강 | `#C4F5EB` | hue 167.8°, sat 0.200 |

나머지 9색은 7.5 파스텔을 유지한다. 가장 가까운 쌍은 Shoot–Catch 14.9°다. GridDodge 채도 0.118이 하한 근처다.

## 테스트

`MinigameThemeColors_SpreadHuesAwayFromDamageRed`의 채도 단언을 `GreaterThan(0.22f)`에서 `GreaterThan(0.10f)`로 바꿨다. 빨강 대역 금지와 12° 간격은 그대로다.

## 검증

- EditMode **88/88** 통과. 남은 실패 0건
- `get_console_logs(severity=error)` 0건
- Play Mode 비교 캡처: Jump idle, Balance idle, Jump+피격 오버레이, 피격 빨강 원색
- 증거: `Docs/Evidence/Phase8_2026-08-25/phase8-2-theme-jump-balance.png`

세션 슬롯에 같은 HEX를 입힌 뒤 `SlotPanels` 색을 읽으면 Jump `#EBF2C7`, Balance `#C4F5EB`다. 안내 오버레이를 끄지 않은 채 찍은 세션 화면은 HUD만 보여 비교 캡처를 주 증거로 둔다.

## 완료 조건 대조

- [x] Jump sat가 하한을 넘고 hue가 정의된다 (69.8°, 0.178)
- [x] Balance hue가 350°~12° 밖이다 (167.8°)
- [x] 11가족 hue 간격 12° 초과 (최소 14.9°)
- [x] EditMode 88/88
- [ ] 사용자 색 인정 — 캡처로 제시. 수정 요청이 없으면 이 값을 유지한다
