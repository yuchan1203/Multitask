# 작업 내역서: Phase 7.2 설정 화면 골격 재구성

- 완료 시각: 2026-08-25 16:51:45 KST
- 작업자: Cursor agent (Claude Opus 4.5)
- 요청: "7.2 승인합니다." Gate P7-A 통과로 Phase 7.2 착수
- 상태: 완료

## 결정

- 카드는 컨트롤을 모두 만든 뒤 마지막에 생성하고 `SetSiblingIndex(1)`로 `MenuZigzag` 바로 뒤에 넣는다. 카드를 먼저 만들고 나중에 크기를 고치면 둥근 모서리 컴포넌트가 옛 크기로 계산된 상태로 남을 수 있어 피했다.
- 카드 바닥 좌표는 상수가 아니라 마지막 행에서 계산한다. 7.3에서 화면 제어 행을 건너뛰면 카드가 저절로 짧아지고 빈칸이 남지 않는다.
- 첫 배치에서 단일 토글 두 개만 폭이 좁아(`0.27`~`0.73`) 행 끝이 들쭉날쭉했다. 모든 행을 좌 `0.19` / 우 `0.81` 그리드에 맞췄다.
- 강조색은 `적용` 버튼의 `Cyan` 하나만 남겼다. 동작 키 버튼과 복사 버튼의 `Cyan`도 기본색으로 내렸다.
- 결과 화면 색은 `M3UiFactory.ResultSuccessInk` 상수 하나로 두고 생성 시점과 런타임 분기가 같은 값을 참조하게 했다.

## 변경 내용

- `Assets/Multitask/Runtime/UI/M3UiFactory.cs`
  - `BuildSettingsScreen` 신규. `Create`에서 설정 화면 생성 블록을 분리
  - `CreateCard`, `CreateSectionLabel` 헬퍼 신규
  - `UiRow` 구조체와 `RowStack` 클래스 신규. 행을 위에서 아래로 쌓고 마지막 행 바닥을 기록
  - `ResultSuccessInk`(검정) 상수 신규. `ResultTitle` 생성 색에 적용
  - `CardFill` 색과 설정 화면 배치 상수 10개 신규
  - 설정 화면 버튼 색을 `ButtonSecondary` + `Cyan` 2종으로 정리. 피드백 문구는 `Orange` → `MenuInk`
- `Assets/Multitask/Runtime/Session/SessionFlowController.cs`
  - 결과 제목 성공 분기 `M3UiFactory.Lime` → `M3UiFactory.ResultSuccessInk`
- `Assets/Multitask/Runtime/UI/GameUiPresenter.cs`
  - `RefreshSettingsUi`의 3줄 요약을 `효과음 nn%` 한 줄로
- `Docs/Phase7/PHASE7_7_2_RESULT.md` 신규
- `Docs/Phase7/README.md`, `Docs/Phase7/PHASE7_DETAILED_PLAN.md` 상태 갱신
- `Docs/Evidence/Phase7_2026-08-25/` 신규 (스크린샷 2장, `VERIFICATION.md`)
- `Assets/Temp/pipeline-screenshots/phase7-2-*.png` 임시 캡처

## 슬라이스 경계 조정

`SettingsSummary`의 3줄 요약을 한 줄로 줄이는 변경은 기획에서 7.4로 잡았지만 7.2에서 처리했다. 새 배치에서 이 텍스트가 볼륨 `-`와 `+` 사이 한 줄 높이 슬롯이 되어, 3줄을 그대로 두면 그 자리에서 눌린 채 렌더링된다.

그 대가로 7.2와 7.4 사이에는 효과음·고대비·화면 상태가 화면 어디에도 표시되지 않는다. 7.4에서 각 토글 버튼 라벨이 상태를 표시하면서 복구된다.

## 검증

- `recompile` 오류 0
- `get_console_logs(types=["error"])` 0건 (Play Mode 진입, 설정 화면, 세션 시작, 결과 화면 이후)
- Play Mode `capture_game_view source=screen` 2장
  - `phase7-2-settings-card.png`: 카드 + 4섹션, 그리드 정렬, 색 2종
  - `phase7-2-result-success-black.png`: 성공 문구 검정
- `eval`로 배치 직접 확인: 카드 `anchorMin (0.13, 0.12)` ~ `anchorMax (0.87, 0.88)`, sibling index 1, 자식 순서 `MenuZigzag, SettingsCard, SettingsTitle, ...`
- `eval`로 색 직접 확인: `titleColor=RGBA(0,0,0,1)`, `ResultSuccessInk=RGBA(0,0,0,1)`
- EditMode 전체 84건: 79 통과, 5 실패

### EditMode 실패 5건 분류

모두 7.2에서 수정한 파일과 무관하며 착수 이전부터 실패하던 항목이다.

| 실패 | 원인 |
|---|---|
| `GameplayKeys_WasdTwoAxisIncludesAllFourKeys` | 로컬 세이브의 동작 키가 `Numpad0` / `E`로 리맵돼 있어 `SpaceAction`이 `Key.Space`를 돌려주지 않는다 |
| `VariantCatalog_HasExactlyThirtyUniqueLegacyIds` | 같은 원인. `StartKey`가 허용 목록 밖의 리맵 키를 돌려준다 |
| `RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy` | SVG 자산이 58개에서 63개로 늘었는데 단언값이 58 고정 |
| `MinigameThemeColors_SpreadHuesAwayFromDamageRed` | `MinigameThemePalette.asset`의 Dodge 색 채도가 단언 하한 미만 |
| `Catch_InputGainMovesBasketFasterThanDefault` | 바구니 입력 게인 상수가 단언 하한 미만 |

동작 키 리맵 상태는 설정 화면 스크린샷에도 `동작 A | NUMPAD 0`, `동작 B | E`로 그대로 보인다.

### 수행하지 않은 검증

- 실제 성공 전이(`HandleStateChanged`)를 강제하지 않았다. 강제하면 `RecordClear`가 진행 스토어의 클리어 횟수를 올려 로컬 세이브를 바꾼다. 대신 색 상수와 생성 시점 색을 읽어 확인했다.
- 웹 빌드 검증은 7.3 범위다.

## 남은 위험과 다음 작업

위험

- **로컬 세이브 부작용**: 결과 화면 캡처를 준비하며 난이도 1로 세션을 한 번 시작했다. `RecordPlay`가 실행되어 난이도 1의 플레이 횟수가 1 증가했다. 클리어 횟수는 건드리지 않았다. 되돌리지 않았으므로 난이도 선택 화면의 숫자가 실제 플레이보다 1 많을 수 있다.
- **EditMode 테스트가 로컬 계정 상태에 의존**한다. 위 실패 2건이 그 증거다. 테스트 격리 문제이며 Phase 7 범위 밖이다. 별도 정리가 필요하다.
- **자산 개수·색 단언 3건**이 이전 세션에서 추가된 자산과 어긋나 있다. 역시 Phase 7 범위 밖이다.
- 7.2와 7.4 사이 토글 상태 미표시(위 슬라이스 경계 조정 참고).

다음 작업

- 7.3: `GameSettingsService.Apply()`의 해상도 블록 WebGL 가드, 화면 제어 2개 웹 숨김, `GAME_DESIGN_SPEC.md` 병합
- 7.4: `RefreshSettingsUi`가 토글 버튼 라벨에 현재 상태를 반영

## Git

커밋하지 않았다. 사용자 요청이 없었다.

이번 작업으로 추가·수정된 항목이다.

```text
 M Assets/Multitask/Runtime/Session/SessionFlowController.cs
 M Assets/Multitask/Runtime/UI/GameUiPresenter.cs
 M Assets/Multitask/Runtime/UI/M3UiFactory.cs
 M Docs/Phase7/README.md
 M Docs/Phase7/PHASE7_DETAILED_PLAN.md
?? Docs/Phase7/PHASE7_7_2_RESULT.md
?? Docs/Evidence/Phase7_2026-08-25/
?? Assets/Temp/pipeline-screenshots/phase7-2-settings-card.png
?? Assets/Temp/pipeline-screenshots/phase7-2-result-success-black.png
```

작업 트리에는 이번 작업 이전부터 미커밋 상태인 파일이 다수 있다.
