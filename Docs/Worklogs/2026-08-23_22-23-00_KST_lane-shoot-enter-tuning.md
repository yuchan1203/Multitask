# 작업 내역서: 칸피하기·쏘기·들어가기 조정

- 완료 시각: 2026-08-23 22:23:00 KST
- 작업자: agent (Auto)
- 요청: (1) 칸피하기 화살표 생성 2× (2) 쏘기 캐릭터 이동 2× (3) 들어가기 목표에 남은 시간 텍스트(소수 1자리)
- 상태: 완료

## 변경

| 게임 | 파일 | 내용 |
|------|------|------|
| 칸피하기 | `LaneDodgeMinigameModule.cs` | 스폰 간격 2~4s → **1~2s** |
| 쏘기 | `ShootMinigameModule.cs` | `PlayerInputGain = 2f` |
| 들어가기 | `EnterTargetMinigameModule.cs`, `MinigameModuleFactory.cs` | 목표 위 `TargetTimer` TMP, `{cycleTimer:0.0}` |

## Git

- 커밋 없음.
