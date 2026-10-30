# Assets 폴더 구조 정리

## 요청
02.Scripts, 03.Prefabs, 04.Sprites, 06.Sounds, 07.Datas를 기능별 하위 폴더로 정리 (01.Scenes는 예외).

## 결정
- 모든 이동은 `git mv`로 `.meta`와 함께 옮겨 GUID를 보존했다. 새 폴더 `.meta`는 고정 GUID로 직접 만들었다.
- 02.Scripts/Runtime: `Gameplay`를 Modules·Models·Views·Registry로, `UI`를 Menu·Controllers·Session·Factory·Common으로 분리. `Editor`/`Runtime`/`Tests` 구분은 asmdef 경계라 유지.
- 03.Prefabs: 이미 UI/Minigames로 정리되어 변경 없음.
- 04.Sprites: 미니게임별 폴더(Archery, Balance, Catch, ClickGauge, Dodge, EnterTarget, Flight, GridDodge, Jump, LaneDodge, Shoot) + 상태 그림은 `<미니게임>/States`. `PreservedStates` 폴더 제거(enter-player-fail 이름 충돌 때문에 States 하위로 분리).
- 06.Sounds/SFX: UI, Session, Minigame으로 분리. BGM 유지.
- 07.Datas: `Catalog/Catalog.asset`, `Visuals/`(MinigameThemePalette, SpriteLibrary, MinigameViews). Difficulties/Minigames/Variants 유지.

## 변경 파일
- 경로 상수 수정: `UiPrefabBuilder.cs`, `VisualAssetSetup.cs`(상태 그림 경로를 `StateSpritePath`로 계산), `CoreEditModeTests.cs`, `PracticeEditModeTests.cs`, `UiPrefabEditModeTests.cs`, `GameController.cs` 주석.
- `Docs/PROJECT_STRUCTURE.md` 구조도·경로 갱신.
- 역사 문서(Phase*, Worklogs)는 수정하지 않음.

## 검증
- Unity MCP로 EditMode 테스트 139개 전부 통과, 컴파일 실패 없음(콘솔의 CS2001은 이동 도중 일시 오류).
- 배치 모드 별도 실행과 PlayMode 테스트는 하지 않음.

## 남은 위험
- `VisualAssetSetup.ImportAndWire` 메뉴는 원본 SVG 폴더가 필요해 실행해 보지 못함.
- `Tools/IntroVideo/variants/*.json`의 `Assets/06.Sounds/BGM/hidden.wav`는 BGM 미이동으로 유효.
- 씬/프리팹은 GUID 참조라 수정하지 않았으나 PlayMode 확인은 미실시.

## Git 상태
커밋하지 않음(작업 트리에 변경 존재). 기존의 `Assets/05.Materials.meta` 삭제 상태는 그대로.
