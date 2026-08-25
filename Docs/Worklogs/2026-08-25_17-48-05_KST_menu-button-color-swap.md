# 메뉴 버튼 색 재구성

- 일시: 2026-08-25 17:48:05 KST
- 범위: Phase 7.5 사용자 검토 반영

## 요청

"남색 계열의 버튼은 테두리 색과 내부 색이 동일해 아쉽습니다. 해당 버튼들의 색을 밝은 하늘색으로 모두 교체하는 것이 어떨까요?"

## 조사

지적이 맞았다. 테두리 `#1A4E78`과 채움 `#3A4D78`은 둘 다 어두운 남색이라 명도 차가 작아 테두리가 보이지 않는다.

다만 그대로 전부 하늘색으로 바꾸면 두 가지가 걸렸다.

1. 지그재그 줄무늬가 `#A8E5F7`이다. 메인 메뉴·도감·난이도·결과 화면의 버튼은 카드 없이 이 줄무늬 위에 놓여서 옅은 하늘색은 배경에 묻힌다. 설정 화면만 카드(`#F2FAFF`) 위라 안전하다.
2. `적용`·`다시 도전`·`게임 시작`의 주 동작 강조가 사라진다.

또 `ButtonSecondary`가 설정 화면 전용이 아니라 메뉴 화면 전체가 쓰고 있었고, 인게임 `InstructionKeycap` 패널도 같은 상수를 쓰고 있었다.

## 사용자 결정

- 기본 = 밝은 하늘색 `#58E1FF`, 강조 = 남색 `#3A4D78` 반전
- 적용 범위 = 메뉴 화면 전체
- 난이도 선택 버튼의 색 다양화는 유지

## 한 일

`MenuButtonFill`(`#58E1FF`)과 `MenuButtonAccent`(`#3A4D78`) 상수를 새로 두고 메뉴 버튼을 교체했다. `ButtonSecondary`를 직접 바꾸지 않은 이유는 인게임 `InstructionKeycap` 때문이다. 그 패널은 어두운 오버레이(`#080C17F0`) 위에 청록 글자를 얹고 있어 채움이 밝아지면 읽히지 않는다.

강조는 화면마다 주 동작 하나씩 3개다: 메인 메뉴 `게임 시작`, 결과 화면 `다시 도전`, 설정 화면 `적용`.

글자색은 손대지 않았다. `CreateButton`이 채움 밝기(`grayscale > 0.55`)로 검정·흰색을 자동으로 고르므로 채움만 바꾸면 대비가 따라온다.

## 변경 파일

- `Assets/Multitask/Runtime/UI/M3UiFactory.cs` — 상수 2개 신규, 메뉴 버튼 16곳 색 교체
- `Docs/GAME_DESIGN_SPEC.md` — §14에 `메뉴 버튼 색` 절 추가
- `Docs/Phase7/PHASE7_DETAILED_PLAN.md` — 용어표, §4.2 색 규칙 갱신
- `Docs/Phase7/PHASE7_7_5_RESULT.md` — `사용자 검토 반영: 버튼 색 재구성` 절 추가
- `Docs/Evidence/Phase7_2026-08-25/VERIFICATION.md` — `버튼 색 재구성` 절 추가
- `Docs/Evidence/Phase7_2026-08-25/phase7-5-buttons-{mainmenu,settings,result,difficulty}.png` — 신규

## 검증 결과

- 메뉴 5개 화면의 모든 버튼 채움·글자 색을 읽어 대조. 강조 정확히 3개, 나머지 기본색, 난이도 6색 유지
- `recompile` 오류 0, `get_console_logs(types=["error"])` 0건
- `Phase7SettingsLabelEditModeTests` 4/4 통과
- 스크린샷 4장 확보

## 남은 위험

- 난이도 `쉬움` 버튼이 `#58E1FF`로 기본 버튼 색과 같다. 난이도 화면에서 `뒤로` 버튼과 같은 색이지만 위치와 크기가 달라 혼동 여지는 작다
- 고대비 모드에서 밝은 채움이 더 밝아지면 검정 글자와의 대비가 어떻게 되는지는 별도 확인이 필요하다. Phase 6부터 있던 `CaptureAndApplyVisualSettings` 동작이며 이번 변경이 만든 문제는 아니다

## Git

미커밋. Phase 7.5 승인 대기 중인 변경에 포함된다.
