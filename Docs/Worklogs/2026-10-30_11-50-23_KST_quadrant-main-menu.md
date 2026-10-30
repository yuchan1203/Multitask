# 작업 내역서: 인트로와 이어지는 4분할 메인 메뉴

- 완료 시각: 2026-10-30 11:50:23 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: 인트로 마지막 화면과 메인 메뉴를 같은 디자인으로. MULTITASK는 오른쪽 위 칸, PLAY 왼쪽 위, 도감(영어) 왼쪽 아래, SETTING 오른쪽 아래. 색 칸 자체가 버튼. 인트로가 끝나거나 스킵되면 최대한 자연스럽게 메인 메뉴로. 인트로에는 MULTITASK만, 메인에서 글자 페이드 인(또는 마우스를 올린 칸만). 첫 메인 메뉴 음악은 hidden의 8.6초 이후, 다 재생되거나 다른 씬으로 가면 다시 나오지 않음.
- 상태: 구현·검증 완료, **커밋하지 않음**(사용자 에디터 확인 대기)

## 결정

- 도감 영어 표기는 `GUIDE`.
- 영상 변형 B3(`Tools/IntroVideo/variants/game_theme_v3.json`): B2와 같은 박자·색에 제목만 오른쪽 위 칸 한 단어 `MULTITASK`, 시작 안내 문구 없음. 1920×1080(`--scale 1.5`).
- 메뉴 그림(제목·PLAY/GUIDE/SETTING)은 같은 생성기가 같은 마지막 프레임에서 잘라 PNG로 내보낸다(`--export-menu`). Bahnschrift를 게임에 넣지 않고도 영상과 픽셀 단위로 맞추기 위해서다. 칸 색·선은 `layout.json` 값으로 UI Image가 그린다.
- 영상 → 메뉴 전환: 영상이 끝나면 키 입력 없이 바로 메인 메뉴. 마지막(또는 스킵 시점) 프레임을 0.3초 동안 메뉴 위에서 지운다(`GameController.introHandoffSeconds`). 이 전환에는 화면 전환 효과음을 내지 않는다. 영상 재생 실패 시 바로 메인 메뉴. 다른 키·클릭은 인트로 동안 무시, `Esc`만 스킵.
- 글자 표시: `QuadrantMenu.Label Reveal` 기본 `OnEnter`(0.25초 뒤 0.12초 간격 0.45초 페이드), `OnHover` 선택 가능. 두 방식 모두 마우스 오버·키보드 선택 시 칸이 밝아지고 글자가 1.06배.
- 음악: 인트로 hidden은 반복 없이 재생. Intro→MainMenu에서 hidden을 8.6초 이후로 이어(스킵이면 8.6초로 이동) 끝까지 한 번. 메인 메뉴를 떠나면 꼬리 해제, 이후 메인 메뉴는 메인 BGM. 메뉴에 머문 채 곡(238초)이 끝나면 메인 BGM 페이드 인(`mainMusicAfterIntroTail`, 끄면 무음).
- 색 맞춤: ffmpeg 기본(BT.601, 표기 없음) 인코딩은 Unity VideoPlayer에서 칸 색이 최대 12 정도 어긋났다. 생성기를 BT.709 변환·표기로 바꿔 ±3 이내로 맞췄다.
- SPEC 메뉴 버튼 색 규칙의 "메인 메뉴 `게임 시작` 강조"는 버튼이 없어져 제외하고, 메인 메뉴를 색 규칙 예외로 추가.

## 변경 내용

- 신규 `Runtime/UI/QuadrantMenu.cs`(글자 표시 방식·순차 페이드), `QuadrantMenuItem.cs`(칸 강조·포인터/선택), `UiFactory.MainMenu.cs`(4칸·십자선·제목·글자 배치, `layout.json` 읽기, 리소스가 없으면 TMP 글자로 대체).
- `UiFactory.BuildTitleScreens`: 기존 지그재그·`게임 시작`/`게임 도감`/`설정` 버튼 메인 메뉴를 4분할로 교체. `UiView.MainMenu` 추가. `StartButton`/`CatalogButton`/`SettingsButton`은 각 칸 버튼.
- `IntroVideoPlayer`: 1920×1080 RenderTexture, `FadeOutAndStop`(프레임 고정, 영상만 남기고 위로 올려 페이드), `ShouldLeave` 제거, 스킵 시 늦게 도착한 시작 이벤트가 음악을 다시 트는 경우 방지(`Detach`).
- `GameController`: 영상 종료 시 자동 `CompleteIntro`, `Esc`만 스킵, 전환 시 페이드.
- `GameAudioService`: `Intro Tail` 설정 2개, `BeginIntroTail`/`FinishIntroTail`, `IsIntroTailActive`·`IsMusicLooping`·`IntroTailStartSeconds`.
- `GameUiPresenter`: 고대비 색 처리에서 `IntroVideo` 제외(페이드 중 색 캡처 방지).
- `UiLayout.RebuildMainMenu`, `MainMenuCellColor`, `MainMenuLabelCount`. 에디터 `UiPrefabBuilder.RebuildTitleMainMenu`(메뉴 `Multitask > UI > Rebuild Main Menu In Title Prefab`), `MainMenuSpriteImporter`(Resources/UI/MainMenu PNG를 UI 스프라이트로).
- `Assets/03.Prefabs/UI/TitleUI.prefab`: 메인 메뉴 화면만 교체(인트로·난이도는 그대로).
- 에셋: `Assets/Resources/UI/MainMenu/`(title·label-play·label-guide·label-setting PNG, layout.json), `Assets/StreamingAssets/Intro/multitask-intro.mp4` 재생성(1920×1080, 8.6초, 125KB, BT.709). PNG `.meta`는 생성기가 첫 가져오기 때 자동 분할한 잔여 스프라이트 항목을 지워 단일 스프라이트로 정리.
- `Tools/IntroVideo/render_intro.py`: `--scale`, `--export-menu`, 제목 `layout: quadrant`, `menuLabel`, BT.709 인코딩. README 갱신.
- 테스트: EditMode `MainMenu_IsFourCellsWithWholeCellButtonsMatchingTheIntroEnd`(인트로 Esc 판정 테스트 대체), PlayMode `Boot_IntroHandsOverToTheQuadrantMenuWithTheSymbolMusicTail`(인트로 테스트 대체: 꼬리 음악, OnEnter/OnHover, 칸 클릭 이동, 꼬리 해제), 음악·메인 씬 테스트를 새 흐름에 맞춤. 테스트는 배치(영상 없음)와 에디터(영상 재생) 모두에서 통과하도록 인트로를 명시적으로 넘긴다.
- 문서: SPEC §6.1 갱신·§6.2 신설·§8·§14, PROJECT_STRUCTURE, USER_TEST_GUIDE.

## 검증

- 사용자 에디터가 프로젝트를 열고 있어 배치 모드 대신 **열린 에디터의 Test Runner**(TestRunnerApi)로 실행: EditMode 139/139, PlayMode 10/10, 스크립트 경고 0. 실행용 임시 에디터 스크립트는 삭제.
- 에디터 Play 확인: 영상 8.6초 재생 후 자동으로 MainMenu, 글자 3개 표시(alpha 1), hidden 반복 없이 15.7초 지점 재생 중(꼬리 활성). 전환 순간 화면 캡처와 메뉴 캡처를 비교해 칸 색 차이 ±3 이내, 선·제목 위치 일치.
- 배치 모드 테스트와 CI는 아직 실행하지 않음. 웹 빌드는 이번 변경으로 다시 확인하지 않음.

## 남은 위험

- 웹(WebGL)에서 hidden을 8.6초로 이동하는 `AudioSource.time` 설정과 곡 끝 감지는 확인하지 않았다.
- 화면 비율이 16:9가 아니면 칸은 늘어나고 글자 이미지는 비율을 유지해 영상 마지막 프레임과 약간 어긋날 수 있다.
- 기존 인트로 로고 화면(`LogoMulti` 등)과 `IntroContinueButton`은 영상 실패 시에도 이제 보이지 않지만, 테스트·계정 코드 라벨 갱신이 참조하므로 남겨 두었다.

## Git

- 커밋·푸시하지 않음. `Packages/manifest.json`·`packages-lock.json`은 이전부터 있던 사용자 에디터 변경으로 이번 작업과 무관.
- 미푸시 로컬 커밋: 4f1b068, ce14bfd, 966bd9d, bfd23a2, a865165.
