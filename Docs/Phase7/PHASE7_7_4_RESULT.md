# Phase 7.4 결과: 상태 표시와 라벨 단일화

- 완료일: 2026-08-25 KST
- 선행: 7.2 설정 화면 골격 재구성, 7.3 웹 플랫폼 분기
- 다음: 7.5 통합 검증과 Phase 7 승인

## 범위

- 토글 버튼이 동작 이름 대신 **현재 값**을 글자로 보여 준다.
- `SettingsSummary`를 볼륨 퍼센트 한 줄로 쓴다.
- 데스크톱에서 화면 제어 라벨이 현재 값을 반영한다.
- 상태 문자열 포맷에 EditMode 테스트를 건다.

## 문제

7.2까지 버튼은 `효과음 켜기/끄기`, `고대비 모드`, `창 / 전체 화면`, `해상도 변경`처럼 **무엇을 하는 버튼인지**만 말했다. 지금 효과음이 켜져 있는지 꺼져 있는지는 화면 어디에서도 알 수 없었다. 7.2에서 3줄 요약 텍스트를 볼륨 한 줄로 줄이면서 그 정보가 사라진 상태였다.

## 포맷을 한곳에 모은 이유

라벨 문자열이 필요한 곳이 둘이다. 화면을 처음 만드는 `M3UiFactory`와 값이 바뀔 때마다 갱신하는 `GameUiPresenter`다. 두 곳에 문자열을 따로 쓰면 어긋난다. 순수 정적 클래스 하나로 모았다.

```csharp
public static string Effects(bool enabled) => enabled ? "효과음 켜짐" : "효과음 꺼짐";
public static string Resolution(string resolutionLabel) => $"해상도 {...}";
```

`M3UiFactory`가 `internal`이라 EditMode에서 UI 생성을 직접 단언할 수 없다(기획서 §9 위험). 포맷을 `public` 순수 함수로 빼면 그 부분만은 자동 검증이 된다. 남는 부분(버튼에 실제로 붙는지)은 Play Mode 캡처로 확인한다.

## 라벨 표

| 버튼 | 라벨 |
|---|---|
| `EffectsToggleButton` | `효과음 켜짐` / `효과음 꺼짐` |
| `ContrastToggleButton` | `고대비 켜짐` / `고대비 꺼짐` |
| `FullscreenToggleButton` | `창 모드` / `전체 화면` |
| `ResolutionButton` | `해상도 {가로} x {세로}` |
| `SettingsSummary` | `효과음 {퍼센트}%` |

해상도 문자열은 `GameSettingsService.ResolutionLabel`을 그대로 받는다. 지원 해상도 목록이 바뀌어도 라벨 코드는 손대지 않는다.

## 갱신 경로

`RefreshSettingsUi()` 한 곳에서 다섯 라벨을 모두 쓴다. 이 메서드는 이미 설정을 바꾸는 모든 경로가 부르고 있어서 새 호출을 추가할 필요가 없었다.

| 부르는 곳 | 계기 |
|---|---|
| `OpenSettings` | 설정 화면 진입 |
| `DecreaseVolume` / `IncreaseVolume` | 볼륨 −/+ |
| `ToggleEffects` / `ToggleHighContrast` | 효과음·고대비 토글 |
| `ToggleFullscreen` / `CycleResolution` | 화면 제어 |
| `ApplyAccountCode` | 계정 코드 로드 |
| 동작 키 바인딩 성공 | 키 리맵 |

`SettingsSummary`가 없으면 즉시 반환하던 가드를 필드별 가드로 바꿨다. 요약 텍스트 하나가 없다고 버튼 라벨 갱신까지 멈추면 안 된다.

계정 코드 로드가 라벨을 갱신한다는 점이 특히 중요하다. 코드에는 볼륨·효과음·고대비·전체화면·해상도가 모두 들어 있어서, 갱신하지 않으면 설정 값과 버튼 글자가 어긋난 채 남는다.

## 산출물

- `Assets/Multitask/Runtime/UI/SettingsLabelPresentation.cs` 신규 — 순수 포맷 함수 5개
- `Assets/Multitask/Runtime/UI/GameUiPresenter.cs`
  - `RefreshSettingsUi`가 버튼 4개 라벨과 볼륨 텍스트를 갱신
  - 볼륨 텍스트도 `RuntimeFontProvider.FormatForDisplay`를 거치게 통일
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs` — 생성 시점 초기 라벨도 같은 함수를 쓴다
- `Assets/Multitask/Tests/EditMode/Phase7SettingsLabelEditModeTests.cs` 신규 — 4건
- `Docs/GAME_DESIGN_SPEC.md` §14 `상태 라벨` 절 추가
- `Docs/Evidence/Phase7_2026-08-25/phase7-4-*.png`

## 검증

- `recompile` 오류 0, `get_console_logs(types=["error"])` 0건
- Play Mode에서 토글을 눌러 라벨이 즉시 바뀌는 것을 확인하고 촬영했다
- 촬영에 쓴 값은 모두 원래대로 되돌렸다. 로컬 세이브 순 변화 없음
- EditMode 88건 중 83 통과, 5 실패. 실패 5건은 모두 착수 이전부터 있던 항목이다. 상세는 `Docs/Evidence/Phase7_2026-08-25/VERIFICATION.md`

## 완료 조건 대조

- [x] 효과음·고대비 토글을 누르면 버튼 글자가 즉시 바뀐다
- [x] 볼륨 −/+ 를 누르면 퍼센트가 바뀐다
- [x] 데스크톱에서 화면 제어 라벨이 현재 값을 보여 준다

## 관찰

고대비를 켜면 버튼 채움이 밝아지면서 버튼 글자와의 대비가 낮아진다. `CaptureAndApplyVisualSettings`가 `TMP_Text`를 흰색 쪽으로 25% 옮기는데 버튼 배경도 함께 밝아지기 때문이다. Phase 6부터 있던 동작이며 7.4가 새로 만든 문제는 아니다. 고대비 색 규칙 자체는 Phase 7 범위 밖이다.
