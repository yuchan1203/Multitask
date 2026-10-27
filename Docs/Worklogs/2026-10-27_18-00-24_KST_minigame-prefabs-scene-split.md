# 작업 내역서: 미니게임 오브젝트 프리팹 전환과 씬 분리

- 완료 시각: 2026-10-27 18:00:24 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: "미니게임 오브젝트 프리팹 전환과 씬 분리 작업해줘."
- 상태: 완료

## 결정

- 씬 구성: 처음에 Boot+Menu+Game을 골랐으나, 작업 중 사용자가 커밋 `6137a66`(Main.unity → GameScene.unity, Title/Guide/Setting 빈 씬 추가)을 올려 다시 확인했다. 사용자 결정: **사용자가 만든 4개 씬(Title/Guide/Setting/Game) + 별도 BootScene**.
- 사용자 GameScene.unity(GUID 9bbff1…)는 유지하고, 그 안의 MultitaskCore·Main Camera를 새 BootScene.unity로 옮겼다. 화면 씬에는 UI 프리팹 인스턴스와 `ContentSceneGuard`만 둔다(사용자가 넣어 둔 카메라는 제거. 추가 로드 씬에 카메라가 겹치지 않게).
- 컨트롤러는 BootScene에 상주하며 화면 씬을 Additive로 바꿔 불러온다(`ShowScreen` → `ScenePathFor`). 공개 API(OpenCatalog, SelectDifficulty 등)는 유지하고, 씬 로드 후 화면을 보여 주도록 비동기화했다.
- 미니게임: 가족별 뷰 프리팹 11개 + `MinigameViewSet` 에셋. 프리팹은 모양(위치·크기·기본 그림)만 담고, 키·이동·가로/세로 회전은 코드가 유지. 칸피하기 세로 변형 크기는 프리팹 필드로 노출.
- 둥근 모서리 패키지(`[ExecuteInEditMode]`)가 씬 저장 시 `m_Material` 오버라이드와 재질을 씬에 넣는다. 되돌리기를 두 방식 시도했으나 저장 시 다시 붙어 수용하고 문서화했다(실행 영향 없음).

## 변경 내용

- 미니게임: `MinigameViewLayout`, `MinigameViewSet`, `MinigameModuleFactory` 재작성(`AcquireView`/`BuildDefaultView`), `Assets/03.Prefabs/Minigames/*View.prefab` 11개, `Assets/07.Datas/MinigameViews.asset`.
- 씬: `Assets/01.Scenes/BootScene.unity` 신규, Title/Guide/Setting/GameScene 재구성, Build Settings 5개(BootScene 첫 번째), `templateDefaultScene` → BootScene.
- UI: `UiFactory.CreateHalf`(Title/Guide/Setting/Game), `UiLayout`(`UiHalf`, `CanvasName`), `UiView.MergeFrom`, `UiScreen` 열거형, 프리팹 `TitleUI/GuideUI/SettingUI/GameUI`(기존 GameUI.prefab은 게임 절반으로 덮어씀, GUID 유지), `ContentSceneGuard`.
- 컨트롤러: 씬 교체 코루틴, 절반 바인딩, 게임 씬 해제 시 풀 템플릿 해제·모듈 목록 비움, `GameUiPresenter.BindUi(host, half)` null 안전, `CatalogPresenter`·`PracticeController`·설정 화면이 `ShowScreen` 사용. 파괴된 UI 객체에 `?.` 쓰던 5곳을 Unity null 검사로 교체.
- 에디터: `UiPrefabBuilder` 재작성(UI·미니게임 재생성 메뉴, 배치 `SetupAll`).
- 테스트: `PlayModeBoot` 헬퍼(Boot 로드·씬 전환 대기·정리, 남은 씬 정리), PlayMode 테스트 3개 파일 전환, `UiPrefabEditModeTests` 6개(씬 분할 겹침/누락, 프리팹 일치·폰트, 씬 구성, Boot 연결, 미니게임 역할), `CurrentGameAssets` 씬 5개·빌드 순서 확인. LFS 음원 단언은 각 테스트 끝으로 옮겨 다른 검사가 먼저 돌게 했다.
- 문서: README, Docs/README, PROJECT_STRUCTURE('씬과 프리팹'), SPEC §16.1, USER_TEST_GUIDE, bluepixel multitask-1.md.

## 검증

Unity 6000.3.22f1 배치 모드.

- `SetupAll` 성공. BootScene `minigameViews` 연결 확인.
- EditMode 135/137. 실패 2건:
  - `CurrentGameAssets_…`: LFS 음원(AssignedMusicCount 0). 씬·빌드 설정 검사는 통과.
  - `MinigameThemeColors_SpreadHuesAwayFromDamageRed`: **사용자의 미커밋 변경**(MinigameThemePalette Balance `#F5C9C4`, hue 약 6°)이 SPEC §15 금지 대역(350°~12°)에 들어감. 이 파일은 커밋에 넣지 않았다.
- PlayMode 7/9. 실패 2건 모두 LFS 음원(메인 음악·음악 테스트). MainScene 테스트는 UI·폰트·조합·씬 전환 검사를 모두 통과한 뒤 마지막 음악 단언에서 실패.
- PlayMode 로그에 Missing/NullReferenceException 0건.

## 남은 위험과 다음 작업

- 에디터 Play·웹 빌드로 씬 전환을 직접 보지 않았다. WebGL에서 Additive 씬 로드 지연(첫 전환 때 한두 프레임 빈 화면 가능)은 미확인.
- 화면 씬을 에디터에서 열 때마다 둥근 모서리 재질 오버라이드가 생긴다(무해).
- 사용자 미커밋 변경 2개(MinigameThemePalette Balance 색, vFolders Data)는 그대로 둠. Balance 색은 SPEC과 충돌.
- LFS 음원 복원 후 전체 재검증 필요.

## Git

- 시작 HEAD: `6137a66`(사용자 커밋). main에 커밋, push하지 않음. 사용자 미커밋 파일 2개 제외.
