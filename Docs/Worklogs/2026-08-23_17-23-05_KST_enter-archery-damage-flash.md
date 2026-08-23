# 작업 내역서: 들어가기 주기·양궁 표적·피해 슬롯 플래시

- 완료 시각: 2026-08-23 17:23:05 KST
- 요청: 들어가기 5초 주기(성공 시 잔여 대기)·미스 14~16 / 양궁 표적 초록 세로 직사각형 / 피해 시 해당 슬롯 연한 빨강 플래시
- 상태: 완료

## 기준 대비

| 기준 | 이전 | 조치 |
|---|---|---|
| 들어가기 5초마다 영역 등장 | 성공 즉시 다음 스폰 등 | 성공 시 숨기고 `5−경과` 잔여 후 재스폰 |
| 미스 피해 14~16 | 9~11 | `Random.Range(14, 17)` |
| 양궁 표적 X → 초록 세로 직사각 | X 스프라이트 | `36×148`, sprite null, 초록 단색 |
| 피해 슬롯 연한 빨강 | 없음 | `DamageApplied`에 slotIndex + 패널 Lerp 플래시 ~0.35s |

## 주요 변경

- `EnterTargetMinigameModule.cs` — 5초 사이클·미스 피해
- `MinigameModuleFactory.cs` / `ArcheryMinigameModule.cs` — 초록 세로 표적 유지
- `RunSession` / Bootstrap / `SessionHudPresenter` / `M3UiFactory` — 슬롯별 피해 플래시
- EditMode: Enter 주기·미스 피해, DamageApplied slotIndex

## Git

- 커밋 요청 없음
