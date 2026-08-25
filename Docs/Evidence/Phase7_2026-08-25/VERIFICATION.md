# Phase 7 검증 증거

- 프로젝트: `2d_multitask_scratch`
- Unity: `6000.3.15f1`
- 씬: `Assets/Multitask/Scenes/Main.unity`
- 방식: Unity MCP Play Mode, `capture_game_view` `source=screen` (1280 x 720)

## 7.2 설정 화면 골격 재구성

### `phase7-2-settings-card.png`

- 촬영: 2026-08-25 KST, Play Mode에서 `M3GameController.OpenSettings()` 호출 후
- 확인 항목
  - 카드 패널이 지그재그 배경 위, 컨트롤 아래에 그려진다 (sibling index 1, `MenuZigzag` 바로 다음)
  - 카드 범위 `anchorMin (0.13, 0.12)` ~ `anchorMax (0.87, 0.88)`. 마지막 행 아래로 자동 계산된 값이다
  - 섹션 라벨 4개(`소리`, `화면`, `조작`, `계정 코드`)가 왼쪽 정렬로 보인다
  - 모든 행이 좌 `0.19` / 우 `0.81` 그리드에 정렬된다
  - 버튼 색이 `ButtonSecondary` 기본 + `적용` 버튼 `Cyan` 2종이다. `Magenta`, `Orange`, `Lime`은 설정 화면에 없다

촬영 시점의 동작 키는 로컬 세이브 값이라 `동작 A | NUMPAD 0`, `동작 B | E`로 표시된다. 기본값이 아니며 7.2 변경과 무관하다.

토글 버튼이 아직 동작 이름(`효과음 켜기/끄기`, `고대비 모드`, `창 / 전체 화면`)을 표시한다. 상태 표시는 7.4 범위다.

### `phase7-2-result-success-black.png`

- 촬영: 2026-08-25 KST, `ResultScreen`을 활성화한 상태
- 확인 항목
  - 성공 문구 `성공!`이 검정으로 렌더링된다
  - 밝은 지그재그 배경 위에서 대비가 확보된다

런타임 값 확인 (`eval`):

```text
titleColor=RGBA(0.000, 0.000, 0.000, 1.000)
ResultSuccessInk=RGBA(0.000, 0.000, 0.000, 1.000)
isBlack=True
```

`SessionFlowController.HandleStateChanged`의 성공 분기도 같은 상수 `M3UiFactory.ResultSuccessInk`를 참조한다. 실제 성공 전이를 강제하면 진행 스토어의 클리어 횟수가 증가하므로, 색 상수와 생성 시점 색을 읽는 방식으로 확인했다.

## 7.3 웹 플랫폼 분기

에디터는 `WindowsEditor`라 웹 분기가 자동으로 실행되지 않는다. 접힘 레이아웃을 확인하기 위해 `M3UiFactory`의 플래그를 `false`로 일시 고정해 촬영한 뒤 원래 식(`GameSettingsService.ScreenControlsSupported`)으로 되돌렸다. 되돌린 뒤 데스크톱 배치가 7.2와 동일한 좌표로 복귀하는 것을 확인했다.

### `phase7-3-settings-web-simulated.png`

화면 제어를 감춘 상태다. `화면` 묶음에 `고대비 모드`만 남고 `조작` 묶음이 위로 붙는다. 빈칸이 없다.

```text
card=(0.13, 0.18)..(0.87, 0.88)
fullscreenActive=False  resolutionActive=False
contrastY=0.589   actionAY=0.529   feedbackY=0.206
```

### `phase7-3-settings-desktop.png`

되돌린 뒤의 데스크톱 배치다. 화면 제어 2개가 보인다.

```text
platform=WindowsEditor  supported=True
card=(0.13, 0.12)..(0.87, 0.88)
fullscreenActive=True   resolutionActive=True
actionAY=0.467
```

### 접힘 산술

감춘 행이 반납하는 세로 비율은 `0.062`다.

```text
화면 제어 행 0.052 + 뒤 간격 0.020        = 0.072 반납
고대비 행 뒤 간격이 0.010에서 0.020으로    = 0.010 추가 소비
순 감소                                    = 0.062
```

측정값이 정확히 일치한다. 카드 바닥 `0.12 → 0.18`, 동작 키 행 상단 `0.467 → 0.529`, 피드백 바닥 `0.144 → 0.206`.

### 데스크톱 회귀

해상도 순환이 이전과 같이 동작한다. 3회 순환해 시작 값으로 복귀시켰으므로 로컬 세이브의 순 변화는 없다.

```text
start index=1 label=1920 x 1080 fullscreen=False
cycle1=2:2560 x 1440 | cycle2=0:1280 x 720 | cycle3=1:1920 x 1080
end index=1 fullscreen=False
```

계정 코드 스키마와 저장 키는 변경하지 않았다. `Phase6AccountCodeEditModeTests` 10건 전부 통과한다.

### 웹 빌드에서 확인이 남은 것

`GameSettingsService.ScreenControlsSupported`는 런타임 `Application.platform` 검사다. 에디터에서는 항상 `true`이므로, 실제 WebGL 플레이어에서 아래 두 가지는 빌드 후 확인해야 한다. Phase 8 착수 조건이다.

1. 화면 제어 2개가 실제로 보이지 않는가
2. 시작·설정 변경·계정 코드 로드 어느 경로에서도 캔버스 크기가 바뀌지 않는가

## 7.4 상태 표시와 라벨 단일화

Play Mode에서 `M3GameController.OpenSettings()`로 설정 화면을 연 뒤 촬영했다.

### `phase7-4-settings-labels.png`

로컬 세이브의 현재 값을 그대로 보여 준다.

```text
summary=효과음 40%
effects=효과음 켜짐
contrast=고대비 꺼짐
fullscreen=창 모드
resolution=해상도 1920 x 1080
```

### `phase7-4-settings-toggled.png`

`ToggleEffects` / `ToggleHighContrast` / `CycleResolution` / `DecreaseVolume`을 각 1회 호출한 뒤다. 다섯 라벨이 모두 새 값으로 바뀌었다.

```text
summary=효과음 30%
effects=효과음 꺼짐
contrast=고대비 켜짐
fullscreen=창 모드
resolution=해상도 2560 x 1440
```

고대비가 켜져 카드와 버튼 채움이 밝아진 상태다. 이 색 변화는 `CaptureAndApplyVisualSettings`의 기존 동작이며 7.4 변경과 무관하다.

### 전체 화면 라벨

전체 화면은 에디터 게임 뷰를 건드리므로 촬영 대신 토글 왕복으로 라벨만 확인했다.

```text
afterFirstToggle=전체 화면
afterSecondToggle=창 모드
```

### 값 복귀

촬영에 쓴 값을 모두 되돌려 시작 상태와 일치시켰다. 로컬 세이브의 순 변화는 없다.

```text
volume=0.40 effects=True contrast=False fullscreen=False resolutionIndex=1
summary=효과음 40%   effects=효과음 켜짐   contrast=고대비 꺼짐
fullscreen=창 모드   resolution=해상도 1920 x 1080
```

## 콘솔

- `recompile`: 오류 0 (7.2, 7.3, 7.4 모두)
- `get_console_logs(types=["error"])`: 0건 (Play Mode 진입·설정 화면·결과 화면·세션 시작·토글 조작 이후)

## EditMode 테스트

7.2 시점 전체 실행: 84건 중 79 통과, 5 실패. 5건 모두 7.2에서 수정한 파일과 무관하며 착수 이전부터 실패하던 항목이다.

| 실패 | 원인 | 7.2 관련 |
|---|---|---|
| `GameplayKeys_WasdTwoAxisIncludesAllFourKeys` | 로컬 세이브의 동작 키가 `Numpad0` / `E`로 리맵돼 있어 `SpaceAction`이 `Key.Space`를 돌려주지 않는다 | 없음 |
| `VariantCatalog_HasExactlyThirtyUniqueLegacyIds` | 같은 원인. `StartKey`가 허용 목록(`A, W, LeftArrow, UpArrow, RightShift, Space`) 밖의 리맵 키를 돌려준다 | 없음 |
| `RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy` | SVG 자산이 58개에서 63개로 늘었는데 단언값이 58 고정 | 없음 |
| `MinigameThemeColors_SpreadHuesAwayFromDamageRed` | `MinigameThemePalette.asset`의 Dodge 색 채도가 단언 하한 미만 | 없음 |
| `Catch_InputGainMovesBasketFasterThanDefault` | 바구니 입력 게인 상수가 단언 하한 미만 | 없음 |

앞의 두 건은 EditMode 테스트가 로컬 `PlayerPrefs` 계정 상태에 의존한다는 뜻이다. 테스트 격리 문제이며 Phase 7 범위 밖이다.

7.3 시점 전체 실행: 84건 중 78 통과, 6 실패. 위 5건에 `Archery_ChargesReleasesAndResolvesArrowTargetCollision`이 더해졌다. 이 테스트는 **플래키**다.

`ArcheryMinigameModule.SpawnTarget()`이 `Random.Range(0, 3)`으로 세 열 중 하나를 고르는데, 테스트가 `UnityEngine.Random` 시드를 고정하지 않고 `TargetPosition.x < 0`을 단언한다. 코드를 바꾸지 않은 채 같은 테스트를 연속 실행해 실패 → 실패 → 통과를 관측했다. 7.3 변경과 무관하며 시드 미고정이 원인이다. Phase 7 범위 밖이다.

7.4 시점 전체 실행: 88건 중 83 통과, 5 실패. 7.4에서 추가한 `Phase7SettingsLabelEditModeTests` 4건이 전부 통과해 총계가 84에서 88로 늘었다. 실패 5건은 7.2에서 기록한 것과 같은 항목이다. `Archery_...`는 이번 실행에서 통과해 플래키 판정이 다시 확인됐다.
