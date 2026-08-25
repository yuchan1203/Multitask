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

## 7.5 통합 검증

7.2~7.4를 한 번에 다시 확인했다. Play Mode에서 `M3GameController.OpenSettings()`로 진입했다.

### `phase7-5-settings-final.png`

Phase 7 종료 시점의 설정 화면이다.

```text
card=(0.13, 0.12)..(0.87, 0.88) siblingIndex=1
SectionSound: 소리   SectionScreen: 화면   SectionControl: 조작   SectionAccount: 계정 코드
summary=효과음 40%
effects=효과음 켜짐 | contrast=고대비 꺼짐
fullscreen=창 모드 | resolution=해상도 1920 x 1080
actionA=동작 A | NUMPAD 0 | actionB=동작 B | E
screenControlsSupported=True fullscreenActive=True resolutionActive=True
```

동작 키 표시는 로컬 세이브의 리맵 값이다. 기본값이 아니며 Phase 7 변경과 무관하다.

### 버튼 색 2종

버튼 12개의 안쪽 채움 색을 전부 읽었다. 테두리는 모두 `ButtonBorder`(`#1A4E78`)로 같으므로 채움을 봐야 한다.

```text
#3A4D78 x11   (ButtonSecondary)
#58E1FF x1    (Cyan, AccountCodeApply)
```

`Magenta`, `Orange`, `Lime`은 설정 화면에 없다.

**이 배색은 사용자 검토에서 뒤집혔다.** 남색 채움(`#3A4D78`)과 남색 테두리(`#1A4E78`)의 명도 차가 작아 테두리가 보이지 않는다는 지적이 있었다. 아래 "버튼 색 재구성" 절이 최종 상태다.

## 버튼 색 재구성 (7.5 사용자 검토 반영)

기본과 강조를 맞바꿨다. 적용 범위는 설정 화면이 아니라 **메뉴 화면 전체**다.

| | 이전 | 이후 |
|---|---|---|
| 기본 | `#3A4D78` 남색 / 흰 글자 | `#58E1FF` 밝은 하늘색 / 검정 글자 |
| 강조 | `#58E1FF` 하늘색 | `#3A4D78` 남색 |

### 배색 근거

지그재그 배경의 하늘색 줄무늬는 `#A8E5F7`이다. 메인 메뉴·도감·난이도·결과 화면의 버튼은 카드 없이 이 줄무늬 위에 바로 놓인다. 기본 채움을 옅은 하늘색으로 잡으면 배경에 묻히므로, 줄무늬보다 밝고 진한 `#58E1FF`를 골랐다.

강조를 남색으로 되돌린 것은 밝은 배경에서 어두운 쪽이 오히려 튀기 때문이다.

### 화면별 채움·글자 색

`M3GameController.View`에서 메뉴 5개 화면의 모든 버튼을 읽었다.

```text
--- MainMenu ---
  StartButton: fill=#3A4D78 ink=#FFFFFF      ← 강조
  CatalogButton: fill=#58E1FF ink=#000000
  SettingsButton: fill=#58E1FF ink=#000000
--- Difficulty ---
  DifficultyBack: fill=#58E1FF ink=#000000
  Difficulty1: fill=#A7F432 ink=#000000
  Difficulty2: fill=#58E1FF ink=#000000
  Difficulty3: fill=#FFB648 ink=#000000
  Difficulty4: fill=#FF4FA3 ink=#000000
  Difficulty5: fill=#A675FF ink=#000000
  Difficulty6: fill=#202B49 ink=#FFFFFF
--- Catalog ---
  CatalogBack / CatalogPrevious / CatalogNext: fill=#58E1FF ink=#000000
--- Settings ---
  SettingsBack, VolumeDown, VolumeUp, EffectsToggle, ContrastToggle,
  FullscreenToggle, Resolution, ActionRightShift, ActionSpace,
  AccountCodeCopy, AccountCodePaste: fill=#58E1FF ink=#000000
  AccountCodeApply: fill=#3A4D78 ink=#FFFFFF   ← 강조
--- Result ---
  Retry: fill=#3A4D78 ink=#FFFFFF              ← 강조
  ResultMenu: fill=#58E1FF ink=#000000
```

강조는 화면마다 주 동작 하나씩 정확히 3개다. 글자색은 `CreateButton`이 채움 밝기(`grayscale > 0.55`)로 자동 결정하므로 손으로 지정한 곳이 없다.

### 예외 2건

- 난이도 버튼 6개는 색 다양화를 유지했다 (사용자 결정). 색이 난이도를 구분하는 표시다
- 인게임 `InstructionKeycap`은 `ButtonSecondary`를 그대로 쓴다. 어두운 오버레이(`#080C17F0`) 위에 청록 글자를 얹는 패널이라 밝은 채움으로 바꾸면 읽히지 않는다

### 증거

- `phase7-5-buttons-mainmenu.png` — `게임 시작` 남색 강조, 나머지 하늘색
- `phase7-5-buttons-settings.png` — 카드 위 11개 하늘색 + `적용` 남색. 테두리가 또렷하게 보인다
- `phase7-5-buttons-result.png` — `다시 도전` 남색, `메인 메뉴` 하늘색
- `phase7-5-buttons-difficulty.png` — 난이도 6색 유지, `뒤로`만 하늘색

`recompile` 오류 0, `get_console_logs(types=["error"])` 0건, `Phase7SettingsLabelEditModeTests` 4/4 통과.

### `phase7-5-result-success.png`

```text
resultTitleText=성공!
resultTitleColor=RGBA(0.000, 0.000, 0.000, 1.000)
```

밝은 지그재그 위에서 검정 문구의 대비가 확보된다.

### 계정 코드 왕복 회귀

설정 화면의 코드 입력칸 값을 그대로 디코드해 런타임 상태와 대조했다. 모든 필드가 일치하고 재인코딩 결과가 원본과 같다.

```text
decodeOk=True error=None codeLength=654 prefixOk=True
decoded: volume=0.40 effects=True contrast=False fullscreen=False resolutionIndex=1
live   : volume=0.40 effects=True contrast=False fullscreen=False resolutionIndex=1
keys   : decoded A=Numpad0 B=E | live A=Numpad0 B=E
counts : 1:7/5, 2:3/1, 3:1/1, 4:4/1, 5:2/0, 6:0/0
reEncodedMatchesOriginal=True
```

Phase 7은 계정 코드 스키마와 저장 키를 바꾸지 않았다.

## 콘솔

- `recompile`: 오류 0 (7.2, 7.3, 7.4, 7.5 모두)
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

### 7.5: 실패 원인 규명과 수정

7.5에서 실패 항목의 원인을 모두 특정하고, 사용자 승인 아래 **테스트 코드만** 고쳤다. 게임 동작은 바꾸지 않았다.

| 실패 | 실제 원인 | 조치 |
|---|---|---|
| `GameplayKeys_WasdTwoAxisIncludesAllFourKeys` | 정적 `ActionKeyMap`에 로컬 세이브의 리맵(`Numpad0`/`E`)이 남아 다른 테스트로 샌다 | `CoreEditModeTests`에 `[SetUp] ResetActionKeys` 추가. `Phase4ControlEditModeTests`의 기존 방식과 같다 |
| `VariantCatalog_HasExactlyThirtyUniqueLegacyIds` | 같은 원인 | 같은 조치 |
| `RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy` | `Sprites` 폴더에 SVG 5개(`enter-player-*`, `lane-*`)가 추가돼 58 → 63 | 단언 상수를 63으로 갱신. 개수 감시 자체는 유지 |
| `Catch_InputGainMovesBasketFasterThanDefault` | 45프레임이면 기본·가속 모델 둘 다 ±150 벽에 붙어 값이 같아진다. `8d768c2`에서 이동 모델이 바뀐 뒤로 통과가 불가능했다 | 경계를 ±2000으로 넓혀 포화 전에 재고, 경계에 닿으면 비교가 무의미하다는 단언을 앞에 추가 |
| `Archery_ChargesReleasesAndResolvesArrowTargetCollision` | 과녁이 세 열(`t=0.08 / 0.45 / 0.85`) 중 하나에 무작위로 선다. 가장 오른쪽 열은 화면 중앙을 넘어 `x < 0`이 깨진다 | 고정 좌표 대신 설계 불변조건 `TargetPosition.x < BowPosition.x`를 단언. 세 열 모두에서 참이다 |
| `Catch_AllItemsAreCollectibleAndOnlyMissesCauseDamage` | 1200px 바구니가 400px 놀이터보다 커서 `UpdateCatcher`의 클램프(`lower > upper`)에 밀려 `x = 400`으로 치우친다. 왼쪽에 생성된 아이템은 못 받는다 | 바구니를 놀이터 크기(400x300)로 맞춰 중앙에 고정 |

마지막 두 건은 7.4까지 "플래키"로만 기록돼 있었다. 7.5에서 확률의 근원을 계산으로 특정했다.

- `Archery`: 세 열 중 한 열만 `x < 0`을 만족 → 약 2/3 확률로 실패
- `Catch`: 바구니 유효 범위 `x > -122.5`, 생성 범위 `[-176, 176]` → 약 15% 확률로 실패

### 7.5 최종

88건 중 **87 통과, 1 실패**.

남은 1건은 `MinigameThemeColors_SpreadHuesAwayFromDamageRed`다. Unity 인스펙터에서 저장되지 않은 채 남아 있던 파스텔 팔레트를 7.5에서 디스크에 저장했고(사용자 결정), 이 테스트의 임계값은 어두운 채도 높은 슬롯 배경을 전제로 쓰여 있다.

```text
Dodge   sat=0.132  (임계값 0.22)
Jump    sat=0.000  hue=0
Balance hue=359    (피격 빨강 대역 350~12)
```

파스텔 팔레트에 맞춰 임계값을 다시 정하는 일은 **사용자 결정으로 Phase 7 범위 밖**으로 미뤘다. 색 자체는 사용자가 고른 값이므로 되돌리지 않았다.
