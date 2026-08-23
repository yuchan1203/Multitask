# 작업 내역서: 피격 오버레이가 테마 배경을 오염시키던 문제

- 완료 시각: 2026-08-24 02:10:47 KST
- 작업자: Cursor Grok 4.6
- 요청: 로컬 커밋 푸시, 피격 이펙트 이후 배경색 이상 및 유사 버그 반복 원인 설명
- 상태: 완료

## 결정

- 선행 커밋 `0af348b`, `a3220e2`는 이미 `origin/main`에 푸시했다.
- 반복 원인의 핵심은 피격 연출과 슬롯 테마가 같은 시각 레이어를 두고 요구가 충돌한 것이다. “강한 전체 슬롯 빨강”을 위해 nested Canvas + 높은 알파 워시를 스프라이트 위에 올리면 테마 배경이 다른 색으로 보이고, “스프라이트/배경은 유지”를 위해 그 구조를 되돌리면 플래시가 약해진다.
- nested Canvas `overrideSorting`은 RectMask2D를 깨고, 공유 흰 스프라이트에 틴트가 남는 발판이 된다. 테스트는 플래시 **중** 패널색만 보고 종료 후 플레이 영역 복원을 보지 않았다.
- 고정 규칙: 패널·플레이 영역 `Image.color`는 테마 전용. 피격은 전용 오버레이(스프라이트 뒤) + 패널 Outline. nested Canvas 금지. 고대비 캡처는 슬롯 필을 덮어쓰지 않는다.

## 변경 내용

- `Assets/Multitask/Runtime/UI/SlotPanelFlash.cs`: nested Canvas 제거, HitFlash를 PlayArea 첫 형제로 고정, 전용 1×1 스프라이트, 플레이 영역 테마색 복원, 오버레이 피크 α 0.36
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs`: `Configure`에 play-area Image 전달
- `Assets/Multitask/Runtime/UI/GameUiPresenter.cs`: `SlotPanelFlash` 루트 전체 스킵 제거. HitFlash·슬롯 패널·플레이 영역 트리만 건너뛰어 첫 캡처 색이 테마를 되돌리지 않게 함
- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs`: 오버레이 위치·Canvas 없음·플래시 종료 후 테마 복원 검사

## 검증

- Unity recompile: `failed=false`, errors `[]`
- EditMode `SlotPanelFlash_OverlayStaysBehindSpritesAndRestoresThemeAfterFlash`: Passed
- Play Mode eval: 4슬롯 `canvas=False`, Trigger 후 sibling 0, 플래시 중/후 panel·play-area 테마 유지, Reset 후 overlay off
- 콘솔 error 0
- Digit0: 게임플레이 코드가 아니라 테스트의 금지 키 단언만 존재
- 배치 Test Runner는 에디터 점유로 미실행

## 남은 위험과 다음 작업

- 피격 워시는 스프라이트 뒤에서만 보이므로, 보드가 슬롯을 가득 채우면 플래시가 Outline 위주로 보인다. 다시 전체 슬롯 빨강 워시를 올리면 같은 색 오염이 재발한다.
- GitHub Actions는 프라이빗 저장소에서 Actions가 꺼져 있으면 워크플로가 안 돈다.

## Git

- 푸시됨: `0af348b`, `a3220e2` → `origin/main`
- 이 수정은 후속 커밋으로 푸시
