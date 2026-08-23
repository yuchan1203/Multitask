# 작업 내역서: 슬롯 테마 색과 피격 빨강 분리

- 완료 시각: 2026-08-24 00:45:47 KST
- 작업자: Cursor Grok 4.6
- 요청: 배경이 전부 붉은 계열로 보이는 원인 확인(데미지 효과와 겹침 여부) 및 개선
- 상태: 완료

## 결정

- 상시 배경이 빨갛게 보인 이유는 피격 스프라이트가 배경을 덮어서가 아니다. 받기/쏘기/균형/양궁 idle 팔레트가 갈색~주홍(피격 빨강과 같은 따뜻한 대역)에 모여 있었고, 피격 연출이 슬롯 패널·제목까지 빨강으로 보간해 테마가 사라졌다.
- idle 테마는 피격 빨강(hue 약 0°, 350°–12°) 밖 색상환에 분산한다. 연타 하늘색, 피하기 파랑, XY/레인 분홍, 양궁 주황 의도는 유지하되 양궁은 진홍이 아닌 주황으로 둔다. 칸피하기는 레인과 같이 나올 수 있어 분홍이 아니라 보라로 분리한다.
- 피격은 반투명 빨강 오버레이(최대 알파 0.42)와 외곽선만 사용한다. 패널 채움과 제목 색은 테마를 유지한다.

## 변경 내용

- `Assets/Multitask/Runtime/UI/MinigameThemeColors.cs`: 11가족 hue 분산 팔레트, `ToHsv` 헬퍼
- `Assets/Multitask/Runtime/UI/SlotPanelFlash.cs`: 패널/제목 빨강 lerp 제거, 오버레이 알파 하향
- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs`: 빨강 대역 회피·가족 간 최소 hue 간격 테스트

팔레트: 피하기 `#1C4D9C`, 연타 `#156B8C`, 레인 `#8C2766`, 칸피하기 `#6B2B87`, 날기 `#352987`, 점프 `#636642`, 쏘기 `#8F7A1C`, 받기 `#197A38`, 양궁 `#B8631C`, 균형 `#216B59`, 들어가기 `#457A22`.

## 검증

- Unity 재컴파일: 오류 없음
- EditMode `MinigameThemeColors_SpreadHuesAwayFromDamageRed`: 통과
- Play Mode 세로 슬라이스(점프·쏘기·받기·날기): 올리브 / 금색 / 초록 / 남색으로 서로 구분됨. 스크린샷 `Docs/Evidence/ThemeColors_2026-08-24/theme-idle-four.png`
- 피격 오버레이는 eval로 HitFlash `RGBA(1,0.12,0.12,0.42)`·크기 확인. `capture_game_view source=screen`은 중첩/추가 Overlay 캔버스를 합성하지 않아 피격 틴트 스크린샷은 생략
- 콘솔 오류: MCP eval 파라미터 실수 1건뿐(게임플레이 오류 없음)
- Digit0: 게임플레이 바인딩이 아니라 “금지” 단언 테스트에만 등장

## 남은 위험과 다음 작업

- 쏘기 금색 배경과 노란 기체 스프라이트 대비가 낮을 수 있다.
- 점프는 예전 회색 대신 올리브 슬레이트로, 피하기 파랑과 hue가 겹치지 않게 했다. 더 차가운 회색을 원하면 재조정할 수 있다.
- 고대비 모드는 `SlotPanelFlash` 하위 Graphic을 건너뛰므로 슬롯 테마는 고대비 재채색 대상이 아니다.

## Git

- 커밋 없음 (요청 없음)
- 변경: `MinigameThemeColors.cs`, `SlotPanelFlash.cs`, `CoreEditModeTests.cs`, `Docs/Evidence/ThemeColors_2026-08-24/`
