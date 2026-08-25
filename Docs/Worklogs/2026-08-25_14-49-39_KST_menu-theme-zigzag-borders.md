# 작업 내역서: 미니게임 테마 팔레트, 메뉴 지그재그 배경, 버튼 테두리

- 완료 시각: 2026-08-25 14:49:39 KST
- 작업자: Cursor Grok 4.6
- 요청: (1) 미니게임별 배경색을 쉽게 수정 (2) 메뉴 전용 흰/하늘색 반복 지그재그 배경을 SVG로 임시 제작 (3) 버튼 테두리
- 상태: 완료

## 결정

- 슬롯 배경색은 `Assets/Multitask/Data/MinigameThemePalette.asset`에서 Inspector HEX로 바꾼다. 기본값은 기존 하드코드 팔레트와 같다.
- 지그재그는 메뉴 화면만: 인트로, 메인, 난이도, 결과, 도감, 설정. 세션/인게임은 검정.
- SVG는 `Assets/Multitask/Sprites`가 아니라 `Resources/UI`에 둔다. EditMode가 Sprites SVG 개수를 고정하기 때문이다.
- Vector Graphics 임포트 텍스처는 wrap이 Clamp라서, 런타임에 Instantiate한 복사본만 Repeat로 켠다. 원본 에셋은 건드리지 않는다.
- 밝은 배경에서 읽히도록 메뉴 본문·제목은 남색(`MenuInk`/`MenuTitle`)으로 둔다. 버튼 Fill 색은 그대로 둔다.
- 버튼은 남색 외곽 패널 + 5px inset Fill. 클릭 타깃은 외곽 Image.

## 변경 내용

- `MinigameThemePalette.cs` + `Data/MinigameThemePalette.asset`, `Main.unity`의 `themePalette`
- `MinigameThemeColors.Bind` / `M3GameController.Awake`
- `Resources/UI/menu-zigzag-stripes.svg` (80×80 타일, `#A8E5F7` / `#FFFFFF`)
- `MenuZigzagMotion.cs` — RawImage `uvRect` 대각 스크롤
- `M3UiFactory` — 메뉴 배경, 런타임 Repeat 텍스처, `CreateButton` 테두리, 메뉴 텍스트 대비
- `GameUiPresenter.ShouldSkipVisualSettings` — `MenuZigzag` 고대비 변환 제외
- `Docs/PROJECT_STRUCTURE.md` 수정 위치
- EditMode: 팔레트 에셋 HSV 검사, 씬 ThemePalette 연결

## 검증

- Unity 재컴파일 오류 0
- EditMode `MinigameThemeColors_SpreadHuesAwayFromDamageRed`, `CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants` PASS
- Play Mode: 지그재그 6개 화면, wrap Repeat, 세션에 MenuZigzag 없음, 시작 버튼 테두리 `#1A4E78`
- 스크린샷 `Docs/Evidence/MenuChrome_2026-08-25/`
- 콘솔 게임 오류 없음

## 남은 위험과 다음 작업

- 지그재그는 임시 타일이다. SVG 모양·색·스크롤 속도는 취향에 맞게 바꿔도 된다.
- 결과 화면에도 같은 메뉴 배경이 들어간다. 결과만 빼려면 추가로 끄면 된다.
- 인게임 안내 키캡(`InstructionKeycap`)은 Button이 아니라 패널이라 이번 테두리가 없다.
- 고대비 모드는 지그재그를 건너뛰므로, 켠 상태에서도 메뉴 배경 패턴은 그대로다.

## Git

- 커밋하지 않음
- 이 작업 관련 신규: `MinigameThemePalette`, `Catalog`는 이전 작업 잔여, `Resources/UI/`, `MenuZigzagMotion.cs`
- 이 작업 관련 수정: `M3UiFactory.cs`, `MinigameThemeColors.cs`, `M3GameController.cs`, `GameUiPresenter.cs`, `Main.unity`, `CoreEditModeTests.cs`, `PROJECT_STRUCTURE.md`
