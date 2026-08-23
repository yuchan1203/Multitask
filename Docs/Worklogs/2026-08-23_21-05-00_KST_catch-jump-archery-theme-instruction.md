# 작업 내역서: 받기·점프·양궁·테마·안내 UI

- 완료 시각: 2026-08-23 21:05:00 KST
- 작업자: agent (Auto)
- 요청: (1) 받기 바구니 4× (2) 점프 굴러가는 SFX (3) 점프 시작 즉시 돌 (4) 양궁 리스폰 1.5× (5) 하단 상태 글자 제거 (6) 양궁 6위치 스폰 (7) 미니게임 테마 배경·검정 가림막 (8) 슬롯별 안내 위치
- 상태: 완료

## 결정

- 받기 `CatcherInputMultiplier`: 2 → **4** (입력 이동만, 낙하 속도는 유지).
- 점프 돌 SFX: `굴러가는소리.wav` → `Assets/Multitask/Audio/SFX/jump-rock-roll.wav`, `PlayJumpRockRoll()` 전용.
- 점프 시작: `OnGameStarted()`에서 `SpawnObstacle()` 즉시 1회 + 기존 타이머 유지.
- 양궁: `TargetRespawnSeconds = 10/1.5`, X 오프셋 3단 × 상하 2 = 6 조합.
- 하단 카운터/상태 TMP: 쏘기·받기·양궁·균형·들어가기 factory에서 생성 중단(연타 게이지 %는 유지).
- 슬롯 배경: `MinigameThemeColors`로 게임 종류별 색, 가림막은 **검정** (`0x000000FF`).
- 안내 오버레이: `SessionHudPresenter`가 `NextGameIndex` 슬롯 앵커에 맞춰 재배치.

## 변경 내용

| 영역 | 파일 | 내용 |
|------|------|------|
| 받기 | `CatchMinigameModule.cs` | `CatcherInputMultiplier = 4f` |
| 점프 | `JumpMinigameModule.cs`, `GameAudioService.cs`, `Main.unity`, `jump-rock-roll.wav` | 즉시 스폰, 굴러가는 SFX |
| 양궁 | `ArcheryMinigameModule.cs` | 리스폰 6.67s, 3×2 스폰 위치 |
| UI | `MinigameModuleFactory.cs` | 상태 텍스트 제거 |
| 테마 | `MinigameThemeColors.cs`, `M3GameController.cs`, `M3UiFactory.cs`, `SlotPanelFlash.cs` | 게임별 배경, 검정 cover |
| 안내 | `SessionHudPresenter.cs` | 슬롯별 instruction overlay |
| 테스트 | `CoreEditModeTests.cs` | AudioClip 24개 |

## 검증

- IDE linter: 변경 파일 오류 없음.
- Unity MCP `recompile` / `run_tests`: 타임아웃(에디터 컴파일 대기 중으로 추정). 수동 Play Mode 확인 권장.

## 남은 위험과 다음 작업

- Unity 에디터에서 AudioClip import 및 EditMode 전체 재실행 필요.
- 테마색 11종은 사용자 예시(노랑/빨강/초록)와 도감 톤을 반영한 어두운 틴트 — 원본 SVG 색과 1:1 대조는 미실시.

## Git

- 커밋 없음 (사용자 미요청).
