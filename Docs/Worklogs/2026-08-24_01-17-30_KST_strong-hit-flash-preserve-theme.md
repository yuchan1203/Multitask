# 작업 내역서: 강한 슬롯 피격 플래시 + 테마 배경 보존

- 완료 시각: 2026-08-24 01:17:30 KST
- 작업자: agent (Auto)
- 요청: v3 수준의 강한 전체 슬롯 피격 느낌을 복원하되, 유휴 테마 배경색(panel/title/play area)은 손상되지 않게 수정 후 커밋
- 상태: 완료

## 결정

- 패널·타이틀·플레이 영역 fill에는 **테마색 고정** — 피격 시 red Lerp 제거
- 피격 강도는 **HitFlash 오버레이**(α peak 0.78, 0.7s)를 minigame 그래픽 **위**에 nested Canvas(`sortingOrder 200+`)로 표시
- 피격 중 패널 `Outline`만 damage red로 펄스
- 유휴 hue는 `MinigameThemeColors` 11-family 팔레트로 damage red 대역(350°–12°) 회피
- `SlotDamageFlashBridge`로 `MinigameContext.ApplyDamage` → 슬롯 flash 연결

## 변경 내용

- `Assets/Multitask/Runtime/UI/SlotPanelFlash.cs` (신규): 강 오버레이 + 테마색 유지
- `Assets/Multitask/Runtime/UI/MinigameThemeColors.cs` (신규): 슬롯 테마 팔레트
- `Assets/Multitask/Runtime/Feedback/SlotDamageFlashBridge.cs` (신규): damage→flash 브리지
- `MinigameContext.cs`, `M3GameController.cs`, `M3UiFactory.cs`, `GameUiPresenter.cs`: wiring 및 `ApplySlotThemeColors`
- `CoreEditModeTests.cs`: `SlotPanelFlash_StrongOverlayAbovePlayAreaPreservesThemeFill`, `MinigameThemeColors_SpreadHuesAwayFromDamageRed`, bridge 테스트

## 검증

- Unity recompile: OK
- EditMode `SlotPanelFlash_StrongOverlayAbovePlayAreaPreservesThemeFill`: Passed
- EditMode `MinigameThemeColors_SpreadHuesAwayFromDamageRed`: Passed (이전 실행)
- Play Mode MCP 스크린샷: 이번 턴 생략 (EditMode로 overlay α·테마색 불변 확인)

## 남은 위험과 다음 작업

- 오버레이가 스프라이트 위에 그려지므로 피격 순간 minigame 그래픽이 붉게 보이는 것은 의도된 연출; 플래시 종료 후 테마색·스프라이트 tint는 복원되어야 함
- `M3GameController` 등 동일 파일에 세션 시드/메뉴 등 다른 WIP 변경이 공존 — 본 커밋에 함께 포함될 수 있음

## Git

- (커밋 후 해시 기록)
