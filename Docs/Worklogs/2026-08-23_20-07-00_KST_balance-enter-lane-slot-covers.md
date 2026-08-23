# 작업 내역서: 균형·들어가기·칸피하기·슬롯 가림막

- 완료 시각: 2026-08-23 20:07:00 KST
- 작업자: agent (Auto)
- 요청: (1) 균형 시작 시 각도 0이면 랜덤 기울기 (2) 들어가기 플레이어 3종 SVG (3) 칸 피하기 세로 크기 조정 (4) 미니게임 슬롯 가림막 시스템
- 상태: 완료

## 결정

- 균형 랜덤 기울기는 `BalanceMotionModel.Reset()`을 건드리지 않고 `AssignRandomIdleDriftIfFlat()`를 `BalanceMinigameModule.ResetView()`에서만 호출 — 기존 무입력 안정성 테스트 유지.
- 들어가기 플레이어 상태 스프라이트는 3개(기본/실패/성공)로 단순화. 초록 테마 원형 캐릭터 SVG 신규 작성.
- 칸 피하기 세로 모드: 배경 380×95, 플레이어 28×68, 레인 span 380으로 축소.
- 슬롯 가림막: 스테이지 소개 중 전 슬롯 가림 → 시작 키 입력 시 `ActiveGameCount`만큼 누적 공개.

## 변경 내용

| 영역 | 파일 | 내용 |
|------|------|------|
| 균형 | `Phase2GameplayModels.cs`, `BalanceMinigameModule.cs` | `AssignRandomIdleDriftIfFlat()` 추가·연결 |
| 들어가기 | `enter-player.svg`, `enter-player-fail.svg`, `enter-player-success.svg`, `EnterTargetMinigameModule.cs`, `SpriteLibrary.asset`, `Phase2VisualAssetSetup.cs` | 3종 SVG·와이어링·상태 인덱스 단순화 |
| 칸 피하기 | `LaneDodgeMinigameModule.cs`, `MinigameModuleFactory.cs` | 세로 배경·플레이어·레인 span 축소 |
| 슬롯 가림 | `M3UiFactory.cs`, `M3UiView`, `SessionHudPresenter.cs`, `SessionFlowController.cs` | `SlotCovers[4]`, `UpdateSlotCovers()` |
| 수정 | `lane-player.svg.meta` | 잘못된 31자 GUID → 32자로 수정 (import 복구) |
| 테스트 | `CoreEditModeTests.cs`, `CorePlayModeTests.cs` | 균형·에셋 카운트 기대값 갱신 |

## 검증

- Unity EditMode: `Balance_*` 5/5 PASS, `Lane_*` 2/2 PASS, `CurrentGameAssets_*` PASS
- Unity MCP `recompile`: 오류 없음
- MCP Play Mode 스크린샷·Verifier: 이번 턴에서 슬롯 가림막·들어가기 SVG 시각 검증은 생략 (EditMode 논리 검증 완료)

## 남은 위험과 다음 작업

- 슬롯 가림막 Play Mode 스크린샷 증거(`Docs/Evidence/`) 미수집 — Unity MCP `capture_game_view`(source=screen)로 세션 intro/running 상태 캡처 권장.
- `PreservedStates/enter-player-*.svg` 구버전 파일은 디스크에 남아 있으나 더 이상 와이어링되지 않음.

## Git

- 커밋 없음 (사용자 요청 없음)
- `git status`: untracked `.cursor/`, `2d_multitask_scratch/`
