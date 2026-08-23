# 작업 내역서: 세션 HUD 레이아웃·안내 정렬

- 완료 시각: 2026-08-23 21:23:00 KST
- 작업자: agent (Auto)
- 요청: 상태 영역 50% 축소, 배경 검정, 테마 슬롯 직각·여백, 가림막 직각·확대, 안내 오버레이 정렬 수정
- 상태: 완료

## 결정

- HUD·그리드·슬롯 좌표를 `SessionScreenLayout`으로 통합 — 안내 오버레이는 `GameGrid` 오프셋을 반영한 화면 좌표 사용.
- 헤더: y 0.88→**0.94** (세로 약 50%), 그리드 상단 0.865→**0.933**으로 게임 영역 확대.
- `Background` 및 세션 HUD/그리드 배경: **검정** (`0x000000FF`).
- 슬롯·가림막: `CardCornerRadius` 제거(0), 슬롯 간 `SlotGap=0.016`, 가림막 anchor ±1.4% 확장.

## 변경 파일

- `SessionScreenLayout.cs` (신규)
- `M3UiFactory.cs`
- `SessionHudPresenter.cs`

## 검증

- IDE linter: 오류 없음.
- Unity MCP: 미실행 (레이아웃 시각 확인은 Play Mode 권장).

## Git

- 커밋 없음.
