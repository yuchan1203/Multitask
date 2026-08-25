# Phase 7.2 결과: 설정 화면 골격 재구성

- 완료일: 2026-08-25 KST
- 선행: 7.1 기획, Gate P7-A(사용자 "7.2 승인합니다")
- 다음: 7.3 웹 플랫폼 분기

## 범위

- 설정 화면을 카드 패널 한 장 위 4개 묶음(`소리` / `화면` / `조작` / `계정 코드`)으로 재배치한다.
- 설정 화면 버튼 색을 기본 `ButtonSecondary` + 강조 `Cyan` 2종으로 줄인다.
- 결과 화면 성공 문구를 검정으로 바꾼다(부수 항목).

웹 플랫폼 분기(7.3)와 토글 상태 라벨(7.4)은 이번 범위가 아니다.

## 구조

행을 위에서 아래로 쌓는 `RowStack`을 도입했다. 각 행은 세로 비율을 소비하고, 마지막 행의 아래쪽 좌표가 카드의 바닥이 된다. 7.3에서 화면 제어 행을 건너뛰면 카드가 그만큼 짧아지고 아래 섹션이 위로 붙는다. 빈칸이 남지 않는다.

카드는 모든 컨트롤을 만든 뒤에 생성하고 `SetSiblingIndex(1)`로 `MenuZigzag` 바로 뒤에 넣는다. 이렇게 하면 카드 크기를 나중에 고치지 않아도 되고, 둥근 모서리 컴포넌트가 최종 크기로 한 번만 계산된다.

측정된 배치 결과:

```text
카드        anchorMin (0.13, 0.12)  anchorMax (0.87, 0.88)
소리        라벨 0.855~0.823
            볼륨 행 0.815~0.763   [효과음 -] [효과음 nn%] [효과음 +]
            효과음 토글 0.753~0.701
화면        라벨 0.681~0.649
            고대비 토글 0.641~0.589
            화면 제어 행 0.579~0.527   [창 / 전체 화면] [해상도 변경]
조작        라벨 0.507~0.475
            동작 키 행 0.467~0.415
계정 코드   라벨 0.395~0.363
            코드 입력칸 0.355~0.250
            코드 버튼 행 0.240~0.188   [복사] [붙여넣기] [적용]
            피드백 0.180~0.144
```

모든 행이 좌 `0.19` / 우 `0.81` 그리드에 정렬된다. 첫 배치에서는 단일 토글 두 개만 `0.27`~`0.73`이라 행 끝이 들쭉날쭉해 폭을 맞췄다.

## 색

| 대상 | 이전 | 이후 |
|---|---|---|
| 효과음 토글 | `Magenta` | `ButtonSecondary` |
| 고대비 토글 | `Orange` | `ButtonSecondary` |
| 동작 A / 동작 B | `Cyan` | `ButtonSecondary` |
| 계정 코드 복사 | `Cyan` | `ButtonSecondary` |
| 계정 코드 적용 | `Lime` | `Cyan` |
| 피드백 문구 | `Orange` | `MenuInk` |
| 카드 채움 | 없음 | `CardFill` `#F2FAFF` (알파 0.95) |
| 카드 테두리 | 없음 | `ButtonBorder`, 버튼과 같은 5px |

## 산출물

- `Assets/Multitask/Runtime/UI/M3UiFactory.cs`
  - `BuildSettingsScreen` 신규. `Create`에서 분리
  - `CreateCard`, `CreateSectionLabel` 헬퍼 신규
  - `UiRow`, `RowStack` 중첩 타입 신규
  - `ResultSuccessInk` 상수 신규. `ResultTitle` 생성 색에 적용
  - 설정 화면 배치 상수 신규
- `Assets/Multitask/Runtime/Session/SessionFlowController.cs`
  - 결과 제목 성공 분기를 `M3UiFactory.ResultSuccessInk`로
- `Assets/Multitask/Runtime/UI/GameUiPresenter.cs`
  - `SettingsSummary`가 볼륨 행의 한 줄 슬롯이 되면서 3줄 요약을 `효과음 nn%` 한 줄로
- `Docs/Evidence/Phase7_2026-08-25/`

## 슬라이스 경계 조정

`SettingsSummary`의 3줄 요약 문자열을 한 줄로 줄이는 변경은 원래 7.4로 잡았지만 7.2에서 처리했다. 새 배치에서 이 텍스트가 볼륨 `-`와 `+` 사이의 한 줄 높이 슬롯으로 바뀌었기 때문에, 3줄을 그대로 두면 그 자리에서 눌린 채로 렌더링된다.

그 결과 7.2와 7.4 사이에는 효과음 켜짐/꺼짐, 고대비, 화면 상태가 화면 어디에도 보이지 않는다. 7.4에서 각 토글 버튼 라벨이 상태를 표시하면서 복구된다.

## 검증

- `recompile` 오류 0, `get_console_logs(types=["error"])` 0건
- Play Mode 캡처 2장: `Docs/Evidence/Phase7_2026-08-25/`
- 배치 좌표와 sibling index는 `eval`로 직접 읽어 확인
- 결과 문구 색은 런타임 값 `RGBA(0,0,0,1)` 확인
- EditMode 84건 중 79 통과, 5 실패. 5건 모두 7.2 이전부터 실패하던 항목이며 수정한 파일과 무관하다. 분류는 `Docs/Evidence/Phase7_2026-08-25/VERIFICATION.md` 참조

## 완료 조건 대조

- [x] 카드 안에 네 섹션 라벨과 컨트롤이 서고, 컨트롤이 카드를 벗어나지 않는다
- [x] 설정 화면 버튼 색이 2종이다
- [x] 결과 화면 성공 문구가 검정, 실패가 분홍이다
- [x] 컴파일 오류 0, 콘솔 오류 0
