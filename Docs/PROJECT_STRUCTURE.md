# Unity 프로젝트 구조

## 게임 자산

```text
Assets/
├─ 01.Scenes/
│  └─ Main.unity         유일한 실행 씬
├─ 02.Scripts/
│  ├─ Editor/            에디터 메뉴·검증 빌드
│  ├─ Runtime/           실제 실행 코드 (이하 `Runtime/`)
│  └─ Tests/
│     ├─ EditMode/
│     └─ PlayMode/
├─ 04.Sprites/            게임에서 사용하는 원본 SVG
├─ 06.Sounds/
│  ├─ BGM/               배경음
│  └─ SFX/               효과음 (받기 reward, 쏘기 shoot, timer-warning, bind-fail, session-clear 등)
├─ 07.Datas/              (이하 `Data/`)
│  ├─ Catalog.asset      도감 11페이지 설명 (에디터에서 수정)
│  ├─ MinigameThemePalette.asset  미니게임 슬롯 배경색 (Inspector HEX)
│  ├─ Difficulties/      난이도 6개
│  ├─ Minigames/         미니게임 가족 11개
│  ├─ Variants/          legacy ID 기반 조합 후보 30개 (Space 41~44 + Right Shift 33~36 분리)
│  └─ SpriteLibrary.asset
├─ Resources/             런타임 로드 자산 (폰트, `UI/menu-zigzag-stripes.svg`, 로컬 전용 SupabaseSecrets)
├─ ThirdParty/            제3자 에셋 (아래 절)
└─ WebGLTemplates/Multitask/  웹 16:9 템플릿
```

## 수정 위치

- 난이도 수치: `Data/Difficulties`
- 게임 이름과 입력 정의: `Data/Minigames`, `Data/Variants`
- 도감 설명: `Data/Catalog.asset` (Inspector에서 페이지별 텍스트 수정. `{ACTION_KEYS}`는 현재 동작 A/B 키 이름)
- 미니게임 슬롯 배경색: `Data/MinigameThemePalette.asset` (Inspector 색 칸에서 HEX 입력)
- 메뉴 지그재그 배경: `Assets/Resources/UI/menu-zigzag-stripes.svg` (인게임 세션에는 쓰지 않음)
- 화면과 버튼 배치: `Runtime/UI/M3UiFactory.cs` (메뉴 버튼 색은 `MenuButtonFill`·`MenuButtonAccent` 두 상수)
- 설정 화면 상태 라벨 문구: `Runtime/UI/SettingsLabelPresentation.cs`
- 화면 조립 facade: `Runtime/UI/M3GameController.cs`
- 모듈 생성: `Runtime/Gameplay/MinigameModuleFactory.cs`
- 화면·HUD·도감 Presenter: `Runtime/UI/GameUiPresenter.cs`, `SessionHudPresenter.cs`, `CatalogPresenter.cs`
- 세션·스테이지 진행: `Runtime/Session/SessionFlowController.cs`
- 난이도 플레이/클리어 저장: `Runtime/Progress/PlayerAccountStore.cs`
- 클라우드 세이브(bluepixel): `Runtime/Cloud/` (`CloudSyncService`, `SupabaseRestBackend`, newer-wins `CloudConflictResolver`)
- 계정 코드 인코딩: `Runtime/Progress/AccountCodeCodec.cs`
- 동작 키 리맵: `Runtime/Progress/ActionKeyMap.cs`
- 개별 게임 규칙: `Runtime/Gameplay`
- 세션 시간·체력·진행: `Runtime/Session`
- 입력 매핑: `Runtime/Input`
- 효과음·BGM 교체: `Assets/06.Sounds/BGM`, `Assets/06.Sounds/SFX`
- 게임 Sprite 교체: `Assets/04.Sprites`, `Data/SpriteLibrary.asset`

이식판의 기본 게임 입력은 WASD, 방향키, 넘버패드 0, Space다. Space와 동작 A(논리 `RightShiftAction`)는 별도 변형이다. 상세 규칙은 `Docs/GAME_DESIGN_SPEC.md`를 따른다.

## 제3자 에셋

다음 폴더는 임포트한 원본 패키지 구조를 유지한다. 게임 코드와 섞거나 내부 파일을 임의로 이동하지 않는다.

- `Assets/ThirdParty/300Mind`
- `Assets/ThirdParty/Casual Game Sounds U6`
- `Assets/ThirdParty/vFolders`
- `Packages`의 `com.nobi.roundedcorners`

`Image With Rounded Corners`는 런타임 UI 생성 시 버튼과 카드에 자동으로 붙는다. Unity Inspector에서 런타임 생성 오브젝트를 확인하면 `Image With Rounded Corners` 컴포넌트를 볼 수 있다.
