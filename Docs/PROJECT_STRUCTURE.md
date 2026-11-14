# Unity 프로젝트 구조

## 게임 자산

```text
Assets/
├─ 01.Scenes/
│  ├─ BootScene.unity    빌드 첫 씬. 서비스(오디오·설정·저장·클라우드·입력)와 GameController
│  ├─ TitleScene.unity   인트로·메인 메뉴·난이도 선택 (TitleUI 프리팹)
│  ├─ GuideScene.unity   도감·연습 조작 선택 (GuideUI 프리팹)
│  ├─ SettingScene.unity 설정 (SettingUI 프리팹)
│  └─ GameScene.unity    판 진행·일시정지·결과·연습 화면 (GameUI 프리팹)
├─ 02.Scripts/
│  ├─ Editor/            에디터 메뉴·검증 빌드
│  ├─ Runtime/           실제 실행 코드 (이하 `Runtime/`). 기능별 폴더이며 Gameplay(Modules·Models·Views·Registry)와 UI(Menu·Controllers·Session·Factory·Common)는 한 단계 더 나눈다
│  └─ Tests/
│     ├─ EditMode/
│     └─ PlayMode/
├─ 03.Prefabs/
│  ├─ UI/                화면 씬별 UI 프리팹 4개 (아래 '씬과 프리팹')
│  └─ Minigames/         미니게임 11가족 오브젝트 프리팹
├─ 04.Sprites/            게임에서 사용하는 SVG·PNG. 미니게임별 폴더(Archery, Balance, Catch, ClickGauge, Dodge, EnterTarget, Flight, GridDodge, Jump, LaneDodge, Shoot)와 공용 `Common/`. 폴더 안에 하위 폴더를 두지 않는다
│  └─ 파일 이름: `<접두사>-<이름>[-변형].확장자`, 소문자 kebab-case. 접두사는 폴더의 미니게임(archery, balance, catch, click, dodge, enter, flight, grid, jump, lane, shoot), 공용은 `common-`
├─ 06.Sounds/
│  ├─ BGM/               배경음
│  ├─ UI/                도감·화면 전환·bind-fail
│  ├─ Session/           판 결과(mission-success, session-clear, stage-fail)·timer-warning
│  ├─ M_<미니게임>/      그 미니게임에서만 쓰는 효과음. 폴더는 M_Archery, M_Balance, M_Catch, M_ClickGauge, M_Dodge, M_EnterTarget, M_Flight, M_GridDodge, M_Jump, M_LaneDodge, M_Shoot
│  └─ 파일 이름: M_ 폴더는 `<게임><이름>Clip[번호].확장자` camelCase(게임 접두사는 archery, balance, catch, click, dodge, enter, flight, grid, jump, lane, shoot), 그 밖의 폴더는 소문자 kebab-case. 모든 파일은 `GameAudioService`의 칸 하나에 연결되어 있고, 연결되지 않은 파일이나 비어 있는 칸은 테스트(`Sounds_*`)가 막는다. 공용 대체 소리와 `Lagacy` 폴더는 없다.
├─ 07.Datas/              (이하 `Data/`)
│  ├─ Catalog/Catalog.asset  도감 11페이지 설명 (에디터에서 수정)
│  ├─ Visuals/           MinigameThemePalette(슬롯 배경색, Inspector HEX), SpriteLibrary, MinigameViews
│  ├─ Difficulties/      난이도 6개
│  ├─ Minigames/         미니게임 가족 11개
│  └─ Variants/          legacy ID 기반 조합 후보 30개 (Space 41~44 + Right Shift 33~36 분리)
├─ StreamingAssets/Intro/ 부팅 인트로 영상(그대로 빌드에 복사)
├─ Resources/             런타임 로드 자산 (폰트, `UI/menu-zigzag-stripes.svg`, 로컬 전용 SupabaseSecrets)
├─ ThirdParty/            제3자 에셋 (아래 절)
└─ WebGLTemplates/Multitask/  웹 16:9 템플릿
```

## 수정 위치

- 난이도 수치: `Data/Difficulties`
- 게임 이름과 입력 정의: `Data/Minigames`, `Data/Variants`
- 도감 설명: `Data/Catalog/Catalog.asset` (Inspector에서 페이지별 텍스트 수정. `{ACTION_KEYS}`는 현재 동작 A/B 키 이름)
- 미니게임 슬롯 배경색: `Data/Visuals/MinigameThemePalette.asset` (Inspector 색 칸에서 HEX 입력)
- 메뉴 지그재그 배경: `Assets/Resources/UI/menu-zigzag-stripes.svg` (인게임 세션에는 쓰지 않음)
- 화면과 버튼 배치: `Assets/03.Prefabs/UI/TitleUI·GuideUI·SettingUI·GameUI.prefab` (프리팹 편집기에서 직접 수정. 아래 '씬과 프리팹')
- 미니게임 오브젝트 배치·크기·그림: `Assets/03.Prefabs/Minigames/Stage/*Stage.prefab`(11개 가족 모두 월드 무대), 가족별 연결 `Data/Visuals/MinigameViews.asset`
- 씬 전환: `Runtime/UI/Controllers/GameController.cs`의 `ShowScreen`·`ScenePathFor`
- 부팅 인트로 영상: `Assets/StreamingAssets/Intro/multitask-intro.mp4`(재생 `Runtime/UI/Menu/IntroVideoPlayer.cs`). 새로 만들 때는 `Tools/IntroVideo`(README 참고)로 렌더링해 같은 이름으로 덮어쓴다. TitleUI 프리팹의 `IntroVideo`·`IntroSkipHint`가 화면 요소다.
- 4분할 메인 메뉴: 그림은 `Assets/Resources/UI/MainMenu`(인트로 생성기 `--export-menu`로 만든 제목·글자 PNG와 `layout.json`), 배치 코드 `Runtime/UI/Factory/UiFactory.MainMenu.cs`, 글자 표시·강조 `Runtime/UI/Menu/QuadrantMenu.cs`·`QuadrantMenuItem.cs`(인스펙터 `Label Reveal`: `OnEnter`/`OnHover`). 그림을 다시 내보낸 뒤 `Multitask > UI > Rebuild Main Menu In Title Prefab`. 첫 메인 메뉴의 상징 음악 이어 재생은 `GameAudioService`의 `Intro Tail` 항목.
- 검증 전용 코드: `Runtime/Validation` (별도 어셈블리 `Multitask.Validation`). 에디터와 `MULTITASK_VALIDATION` 정의가 있는 빌드에만 들어간다. 스모크 빌드(`SmokeTestBuild`)는 항상, 릴리스 웹 빌드(`ReleaseWebBuild`)는 `--with-validation`을 줄 때만 넣는다. 제품 빌드에는 없다.
- UI 기본 배치 코드: `Runtime/UI/Factory/UiFactory.cs` (프리팹을 처음 만들 때·프리팹이 없을 때 사용. 일시정지·결과 카드는 `UiFactory.Result.cs`)
- UI 요소 참조 목록: `Runtime/UI/Factory/UiView.cs`, 프리팹 루트 컴포넌트 `Runtime/UI/Factory/UiLayout.cs`
- 연습 모드: `Runtime/UI/Controllers/PracticeController.cs`, 조작 선택 규칙 `Runtime/UI/Controllers/PracticeOptions.cs`, 도감 페이지별 가족 ID `Data/Catalog/Catalog.asset`의 `familyId`
- 난이도 속도 배율: `Data/Difficulties`의 `속도 곡선`(objectSpeedMultiplier, spawnIntervalMultiplier)
- 설정 화면 상태 라벨 문구: `Runtime/UI/Common/SettingsLabelPresentation.cs`
- 화면 조립 facade: `Runtime/UI/Controllers/GameController.cs`
- 모듈 생성: `Runtime/Gameplay/Registry/MinigameModuleFactory.cs`
- 화면·HUD·도감 Presenter: `Runtime/UI/Session/GameUiPresenter.cs`, `Session/SessionHudPresenter.cs`, `Menu/CatalogPresenter.cs`·`Menu/SettingsPresenter.cs`(설정 페이지 선택)
- 세션·스테이지 진행: `Runtime/Session/SessionFlowController.cs`
- 난이도 플레이/클리어 저장: `Runtime/Progress/PlayerAccountStore.cs`
- 클라우드 세이브(bluepixel): `Runtime/Cloud/` (`CloudSyncService`, `SupabaseRestBackend`, newer-wins `CloudConflictResolver`)
- 계정 코드 인코딩: `Runtime/Progress/AccountCodeCodec.cs`
- 동작 키 리맵: `Runtime/Progress/ActionKeyMap.cs`
- 개별 게임 규칙: `Runtime/Gameplay/Modules`
- 세션 시간·체력·진행: `Runtime/Session`
- 입력 매핑: `Runtime/Input`
- 효과음·BGM 교체: `Assets/06.Sounds` (BGM, UI, Session, M_*)
- 게임 Sprite 교체: `Assets/04.Sprites/<미니게임>`, `Data/Visuals/SpriteLibrary.asset`

이식판의 기본 게임 입력은 WASD, 방향키, 넘버패드 0, Space다. Space와 동작 A(논리 `RightShiftAction`)는 별도 변형이다. 상세 규칙은 `Docs/GAME_DESIGN_SPEC.md`를 따른다.

## 제3자 에셋

다음 폴더는 임포트한 원본 패키지 구조를 유지한다. 게임 코드와 섞거나 내부 파일을 임의로 이동하지 않는다.

- `Assets/ThirdParty/300Mind`
- `Assets/ThirdParty/Casual Game Sounds U6`
- `Assets/ThirdParty/vFolders`
- `Packages`의 `com.nobi.roundedcorners`

`Image With Rounded Corners`는 버튼과 카드에 붙어 있다. 프리팹에서 `radius`를 바꾸면 모서리 둥글기가 바뀐다.

## 씬과 프리팹

빌드 첫 씬 `BootScene`에 `MultitaskCore`(GameController, 오디오, 설정, 입력, 저장, 클라우드)와 카메라가 있다. 이 씬은 끝까지 남고, 화면 씬 하나를 그 위에 불러와 바꾼다.

| 화면 | 씬 | UI 프리팹 |
|---|---|---|
| 인트로·메인 메뉴·난이도 선택 | TitleScene | TitleUI |
| 도감·연습 조작 선택 | GuideScene | GuideUI |
| 설정 | SettingScene | SettingUI |
| 판 진행·일시정지·결과·연습 | GameScene | GameUI |

- 화면 씬을 열고 Play를 눌러도 `ContentSceneGuard`가 BootScene부터 다시 시작한다. 화면 씬에는 카메라·서비스를 넣지 않는다.
- 위치·크기·색·문구·글꼴 크기는 프리팹 편집기에서 바꾸면 그대로 반영된다.
- 각 프리팹 루트의 `UiLayout` 컴포넌트가 코드가 쓰는 요소(버튼, 텍스트, 슬롯 등)를 참조한다. 오브젝트 이름과 계층 위치는 바꿔도 되지만, 참조된 오브젝트를 지우면 그 기능이 동작하지 않는다. 새 요소를 추가하는 것은 자유다.
- 흰 스프라이트·둥근 모서리 재질·메뉴 줄무늬 텍스처는 실행 중에 다시 만들어지므로 프리팹에서는 비어 있는 것이 정상이다. 씬을 열면 둥근 모서리 컴포넌트가 재질을 붙여 `m_Material` 오버라이드가 생기는데, 실행에는 영향이 없다.
- 웹에서는 설정 `소리·화면` 페이지의 `DisplayRow`(창 모드·해상도)를 통째로 숨긴다(SPEC §14). 그 줄은 페이지 맨 아래에 두고 이름을 바꾸지 않는다(`UiFactory.SettingsDisplayRowName`).
- 버튼 색 규칙(SPEC §14)은 코드가 실행 중에 적용한다.

### 미니게임 프리팹

`Assets/03.Prefabs/Minigames/Stage/{가족}Stage.prefab` 11개(모두 월드 무대). 피하기·클릭·칸피하기·칸피하기XY·점프·들어가기 6개는 루트에 가족별 레이아웃(`DodgeStageLayout`, `LaneDodgeStageLayout`, `GridDodgeStageLayout`, `JumpStageLayout`, `EnterTargetStageLayout`, `ClickGaugeStageLayout`)을 두고, 이들은 공통 `MinigameStageLayout`(배경·플레이어·생성 원본)을 상속한다. 날기·받기·양궁·균형·쏘기는 각자의 `*StageView`를 쓰며, 11개 모두 최상위 `StageViewBase`(카메라·머티리얼)를 상속한다. 밸런스 값은 각 루트 컴포넌트의 인스펙터에서 바꾼다(쏘기는 `ShootStageView`, 그림은 `04.Sprites/Shoot/Defense/`, 빌더는 `Multitask/Stage/Rebuild Shoot Stage Prefab`; 클릭 모닥불은 `Multitask/Stage/Apply Click Campfire Theme`, 그림은 `04.Sprites/ClickGauge/`). 각 칸의 툴팁에 어떤 가족이 쓰는지 적혀 있다.

- 위치·크기·그림·색은 프리팹에서 바꾼다. 플레이어 기본 그림과 장애물 원본 그림도 프리팹의 Image가 기준이다.
- 피격 그림, 받기 음식 7종, 양궁 활 단계 같은 상태별 그림은 `Data/Visuals/SpriteLibrary.asset`에서 바꾼다.
- 조작 키, 이동 규칙, 가로/세로 변형의 회전은 코드가 정한다. 칸피하기 세로 변형의 보드·플레이어 크기는 프리팹의 `Vertical Background Size`·`Vertical Player Size`로 정한다.
- `Data/Visuals/MinigameViews.asset`에서 가족의 프리팹을 비우면 그 가족은 코드 기본 모양으로 만들어진다.

### 다시 만들기 (덮어쓰기 주의)

- `Multitask > UI > Rebuild UI Prefabs From Code`: UI 프리팹 4개를 `UiFactory` 기본 배치로 덮어쓴다.
- `Multitask > Minigames > Rebuild View Prefabs From Code`: 미니게임 프리팹 11개를 `MinigameModuleFactory.BuildDefaultView`로 덮어쓴다.
- 배치 모드 `-executeMethod Multitask.EditorTools.UiPrefabBuilder.SetupAll`: 위 둘과 화면 씬 4개, Build Settings까지 다시 만든다.
- 모두 프리팹에서 직접 고친 내용을 지운다. 코드에 새 요소를 추가했을 때만 쓴다.
- 월드 무대(날기): `Runtime/Gameplay/Views/WorldStageHost.cs`(슬롯의 RenderTexture 호스트), `FlightStageView.cs`(무대 프리팹 루트), 프리팹 `Assets/03.Prefabs/Minigames/Stage/FlightStage.prefab`, 생성 도구 `Editor/FlightStagePrefabBuilder.cs`(메뉴 Multitask/Stage). 나머지 7개 가족은 `Runtime/Gameplay/Views/MinigameStageLayout.cs`, 픽셀 좌표 스프라이트 `StageSprite.cs`(풀 `StageSpritePool` 포함), 생성 도구 `Editor/ArcadeStagePrefabBuilder.cs`(메뉴 Multitask/Minigames). 판정 도우미 `Runtime/Gameplay/Models/SpriteHitShape.cs`.
