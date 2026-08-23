# 작업 내역서: 새 조합 버튼 제거와 칸피하기 치명타 재진입

- 완료 시각: 2026-08-24 03:09:33 KST
- 작업자: Cursor Grok 4.6
- 요청: 결과 화면에서 새 조합 버튼을 제거하고 다시 도전만 남김. 칸피하기 `ReturnHazard` ArgumentOutOfRangeException 원인 확인·수정
- 상태: 완료

## 결정

- 제품에서 `다시 도전`과 `새 조합`은 둘 다 새 랜덤 시드라 같은 기능이다. 결과 CTA는 `다시 도전` + `메인 메뉴`만 둔다.
- `NewCombination()` API는 고정 시드 테스트(시드+1)용으로 유지하고 버튼은 만들지 않는다.
- 칸피하기 예외는 목록 인덱스가 잘못된 스폰이 아니다. 치명타 `ApplyDamage` → `SessionFailed` → `StopAllModules` → `ReturnAllHazards`가 목록을 비운 뒤, 같은 `TickGame`이 `ReturnHazard(index)`를 다시 호출해 발생한다.

## 변경 내용

- `M3UiFactory.cs`: 새 조합 버튼 미생성, 다시 도전/메인 메뉴 2버튼 레이아웃
- `GameUiPresenter.cs`: 새 조합 버튼 활성화 제거
- `GAME_DESIGN_SPEC.md`, `USER_TEST_GUIDE.md`: 결과 CTA·재시도 규칙 갱신
- `LaneDodge`/`Dodge`/`GridDodge`/`Jump`/`Flight`/`Shoot`: 풀 반환 후 피해 적용, 모듈이 멈추면 Tick 즉시 종료, `Return*` 인덱스 가드
- `CatchMinigameModule`: 치명타 후 풀린 아이템을 건드리지 않음
- EditMode `Lane_FatalHitDuringTickDoesNotThrowWhenStopClearsHazards`, PlayMode 결과 버튼 단언

## 검증

- Unity 콘솔 error 0
- EditMode `Lane_` 3/3 Passed (치명타 재진입 포함)
- PlayMode 전체 런은 이번 턴에서 미실행(결과 화면 버튼은 팩토리가 버튼을 만들지 않음)

## 남은 위험과 다음 작업

- 양궁·들어가기·균형·연타는 리스트 `Return(index)` 패턴이 아니라 같은 예외는 안 나지만, 치명타 직후 한 프레임의 추가 로직은 남을 수 있다.
- `NewCombination()`을 테스트 밖에서 호출하면 버튼 없이도 시드+1 경로가 살아 있다.

## Git

- 커밋 없음 (요청 없음)
