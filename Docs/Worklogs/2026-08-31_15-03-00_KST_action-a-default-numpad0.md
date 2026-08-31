# 작업 내역서: 동작 A 기본 물리 키를 넘버패드 0으로 변경

- 완료 시각: 2026-08-31 15:03:00 KST
- 작업자: Cursor Grok 4.6
- 요청: 오른손 기본 동작 키를 오른쪽 Shift에서 넘버패드 0으로 바꾼다. 설정에서 오른쪽 Shift로 다시 배정할 수 있어야 한다
- 상태: 완료

## 결정

- 논리 대역은 그대로 `RightShiftAction`(동작 A) / `SpaceAction`(동작 B)이다. 바뀌는 것은 동작 A의 **기본 물리 키**뿐이다.
- 새 계정·`CreateDefault()`는 `actionRightShift: "Numpad0"`이다. 이미 `"RightShift"`로 저장된 값은 그대로 둔다. 옛 기본값과 사용자 리맵을 구분하지 않는다.
- `InputSystem_Actions.inputactions`에는 넘버패드 0을 넣지 않는다. 게임플레이는 `ActionKeyMap` + `InputRouter`가 `Keyboard.current`를 읽는다.
- 점프 미니게임은 Space 전용이 아니다. 동작 A 대역과 Space 대역 변형이 둘 다 있다.

## 변경 내용

- `PlayerAccountState.DefaultRightShiftKey` → `"Numpad0"`
- `ActionKeyMap.DefaultRightHandActionKey` → `Key.Numpad0`. 표시명 `NUMPAD 0`. 설정에서 `RightShift`로 되돌리면 `RIGHT SHIFT`
- 점프·날기·클릭 모듈의 필드 초기값을 `Key.Numpad0`으로 맞춤 (팩토리가 `ActionKeyMap`으로 덮어씀)
- `M3UiFactory` 첫 페인트 문구: 인트로·동작 A 버튼·안내 키캡
- 안내 토큰 치환에 `NUMPAD 0` 추가
- 현재 제품 문서: `GAME_DESIGN_SPEC.md`, `AGENTS.md`, `Docs/README.md`, `PROJECT_STRUCTURE.md`, `USER_TEST_GUIDE.md`, bluepixel 계약(`api-contract.md`, `BLUEPIXEL_BACKEND.md`, `multitask-1.md`)
- Phase 6/4/Core 테스트가 새 기본값과 “오른쪽 Shift로 되돌리기”를 검사하도록 수정
- 역사 스냅샷(Phase 3/4/6/7/8, Evidence)은 고치지 않음

## 검증

- Unity `6000.3.15f1` EditMode 필터 13건 통과 (실패 0). 포함: `Phase6ActionKeyEditModeTests` 8건(기본 Numpad0 + RightShift 재배정), JSON 라운드트립 `"Numpad0"`, `VariantCatalog` StartKey, `GameplayKeys`, `AllVariants_StartKeyAndKeycapMatchControlScheme`, `IsCloudDefault`
- PlayMode(`Phase6PlayModeTests`, `CorePlayModeTests`)는 이번 세션에서 돌리지 않음. 설정 라벨 단언은 `"NUMPAD 0"`으로 바꿔 둠
- 이 채팅의 Unity 에디터는 Roll Over It 2라 Multitask 씬을 라이브로 조작하지 않음

## 남은 위험과 다음 작업

- 기존 로컬/클라우드 세이브에 `"actionRightShift":"RightShift"`가 있으면 계속 오른쪽 Shift다. 넘버패드 0을 쓰려면 설정에서 바꾸거나 새 계정이어야 한다
- `IsCloudDefault()`는 이제 Numpad0만 기본으로 본다. 옛 기본 RightShift 세이브는 “실데이터”로 취급되어 빈 클라우드를 덮을 수 있다(의도: 기존 키를 유지)
- PlayMode와 실제 키보드로 넘버패드 0 점프/양궁/날기/클릭, 그리고 설정에서 오른쪽 Shift 재배정을 한 번 확인하면 좋다

## Git

- 커밋하지 않음. 요청 없음
- 작업 트리는 위 런타임·테스트·현재 문서 dirty. `test-results.xml`은 만들지 않고 삭제함
