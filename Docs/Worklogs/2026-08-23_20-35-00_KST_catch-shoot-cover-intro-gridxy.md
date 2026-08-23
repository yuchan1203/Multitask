# 작업 내역서: 받기·쏘기·가림막·인트로·칸피하기XY

- 완료 시각: 2026-08-23 20:35:00 KST
- 작업자: agent (Auto)
- 요청: 받기 바구니 2×, WS 운석 방향 수정, 조합 숨김, 인트로 생략, 칸피하기 XY 비주얼·좌표
- 상태: 완료

## 결정

- 받기: `CatcherInputMultiplier = 2f`로 바구니 이동만 2배.
- 쏘기 WS: 운석을 **왼쪽 스폰 → 오른쪽 이동**으로 복원(이전 180° 반전 롤백).
- 조합 숨김: 슬롯 제목은 공개 전 `게임 N`, 난이도 화면 조합 미리보기 문구 변경, 가림막을 제목 영역까지 확장.
- 인트로: Boot → MainMenu 직행, 시작 화면은 메인 메뉴.
- GridDodge: 280 그리드 SVG·초록 캐릭터·화살 hazard, 셀 fraction 정렬, RectMask·테두리, hazard 회전·속도 60.

## 변경 파일

- `CatchMinigameModule.cs`, `ShootMinigameModule.cs`
- `SessionHudPresenter.cs`, `SessionFlowController.cs`, `M3GameController.cs`, `GameUiPresenter.cs`, `M3UiFactory.cs`
- `GridDodgeMinigameModule.cs`, `MinigameModuleFactory.cs`
- `grid-background.svg`, `grid-player.svg`, `grid-hazard.svg`
- `Phase3ValidationRunner.cs` (인트로 스크린샷 제거)

## 검증

- Unity `recompile`: 오류 없음
- EditMode: Balance/Lane/Shoot 관련 테스트 PASS (MCP)

## 남은 위험

- Play Mode에서 슬롯 가림·조합 숨김·Grid XY 시각 확인 스크린샷 미수집.

## Git

- 커밋 없음
