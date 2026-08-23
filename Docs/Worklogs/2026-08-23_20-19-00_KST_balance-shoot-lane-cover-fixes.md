# 작업 내역서: 균형·쏘기·칸피하기·가림막 추가 수정

- 완료 시각: 2026-08-23 20:19:00 KST
- 작업자: agent (Auto)
- 요청: 균형 공 낙하 후 무입력 랜덤 기울기, WS 운석 180° 반전, 칸피하기 경고 회전·속도 2×, 슬롯 가림막 불투명화
- 상태: 완료

## 결정

- 균형: 공이 시소에서 떨어지는 순간(`onBar=false`) 입력이 없으면 `AssignRandomIdleDriftWhenNoInput()`로 방향 재배정. 화면 이탈 리셋 후에도 `AssignRandomIdleDriftIfFlat()` 유지.
- 쏘기 WS: 운석 스폰을 오른쪽(`xMax`)으로, 속도 `left`, 회전 `BeamLeftZDegrees(90°)` — 기존 대비 180° 반전.
- 칸피하기: 경고 스프라이트(`dodge-warning`)는 0° 고정, 장애물 화살표만 travel 축 회전 유지. `HazardSpeed` 60→120.
- 가림막: 슬롯 패널과 동일한 불투명 색(`slotColors[index]`) + `SetAsLastSibling()`.

## 변경 내용

| 파일 | 내용 |
|------|------|
| `Phase2GameplayModels.cs` | 공 낙하 시 무입력 랜덤 drift, `AssignRandomIdleDriftWhenNoInput()` |
| `BalanceMinigameModule.cs` | 화면 이탈 리셋 후 랜덤 drift |
| `ShootMinigameModule.cs` | WS 운석 좌측 이동·스폰·탈출 판정 반전 |
| `LaneDodgeMinigameModule.cs` | 경고 0° 회전, 속도 2× |
| `M3UiFactory.cs` | 슬롯 가림막 불투명 색 |
| `CoreEditModeTests.cs` | 공 낙하 drift 테스트 추가 |

## 검증

- EditMode: `Balance_*` 6/6, `Lane_*` 2/2, `Shoot_ProgressAxisFlips*` PASS
- Unity `recompile`: 오류 없음

## 남은 위험과 다음 작업

- Play Mode 스크린샷으로 WS 운석 방향·가림막 불투명도 시각 확인 권장.

## Git

- 커밋 없음
