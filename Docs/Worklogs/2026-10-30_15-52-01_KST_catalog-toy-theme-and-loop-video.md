# 작업 내역서: 도감 화면 개편(장난감 테마) · 받기 루프 영상 · 메뉴 디자인 규칙

- 완료 시각: 2026-10-30 15:52:01 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: 확정한 B안(목록 + 상세, 빨노초파 장난감 색)으로 도감 화면 제작, 난이도·설정 화면도 같은 디자인으로 만들 수 있게 규칙 명시, 영상은 받기 게임 하나만 먼저 넣기
- 상태: 완료(받기 영상만, 난이도·설정 화면은 규칙만)

## 결정

- 사용자 결정(2026-10-30): 남색·하늘색 테마 폐기 방향, 메뉴는 메인 메뉴 4색 장난감 테마, 도감은 목록 + 상세, 영상은 받기 시험 적용 후 확대.
- 스펙 `Docs/GAME_DESIGN_SPEC.md`
  - §6.3 도감 신설: 영역 배치, 조작 분류 색(파랑 1축 이동 / 노랑 2축 이동 / 빨강 동작 키), 키 조작(W·↑ 이전, S·↓ 다음, Enter 연습 선택, Esc), 영상 규칙(1676×752, 포스터가 있는 가족만 재생, 키 글자 금지, 이음매 없는 루프).
  - §17 메뉴 화면 디자인(장난감 테마) 신설: 색 값, 색의 역할(화면 색·주 동작 빨강·기본 흰 블록·분류 색은 범례 필수·상태), 모양(테두리 5, 누르는 블록 아래 10, 위 줄·본문·아래 치수), 키 조작, 예외. 적용 순서 도감(완료) → 난이도 → 설정 → 결과.
  - §14 `메뉴 버튼 색`은 아직 안 바꾼 화면(난이도·설정·결과)에만 남는 전환 규칙으로 표시. §7.3 연습 선택 카드도 §17로.
- 영상은 손으로 그리지 않고 실제 받기 모듈 + 뷰 프리팹을 자동 입력으로 돌려 녹화. 시드 고정으로 재현 가능. 생성 지점(화면 밖) 사이 3구간 중 처음·끝 그릇 위치 차 ≤ 1px·정지 상태이고 그릇이 300px 이상 오가는 구간을 고름(처음 고른 구간은 그릇이 왼쪽 벽에 붙어 거의 안 움직여 조건 추가).
- 글꼴에 가운뎃점·화살표 글리프가 없어(`RuntimeFontProvider.FormatForDisplay`가 치환) 안내 문구는 글자로 씀.

## 변경 내용

- 새 파일
  - `Assets/02.Scripts/Runtime/UI/Common/MenuTheme.cs`: §17 색·치수 상수, 좌상단 기준 픽셀 → 앵커 변환.
  - `Assets/02.Scripts/Runtime/UI/Factory/UiFactory.Catalog.cs`: 도감·연습 선택 카드 빌더(기존 `UiFactory.cs`에서 이동·재작성), 테마 블록·버튼 헬퍼.
  - `Assets/02.Scripts/Runtime/UI/Menu/CatalogControlGroup.cs`: 변형 데이터로 조작 분류·세로 변형 여부·모듈 종류 판단.
  - `Assets/02.Scripts/Runtime/UI/Menu/CatalogVideoPlayer.cs`: 루프 재생(VideoPlayer 하나·RenderTexture 하나 재사용, 첫 프레임 준비 전 포스터, 오류·배치 모드는 포스터 유지, 씬 언로드 시 자동 정지).
  - `Assets/02.Scripts/Editor/CatalogVideoRecorder.cs`: 메뉴 `Multitask > Catalog > Record Catch Loop Frames`.
  - `Tools/CatalogVideo/encode_catalog_video.py`, `Tools/CatalogVideo/README.md`.
  - `Assets/StreamingAssets/Catalog/catch.mp4`(145 KB, 273프레임 9.1초), `Assets/Resources/UI/CatalogPosters/catch.png`(838×376, NPOT 그대로·밉맵 없음).
  - 테스트: `Assets/02.Scripts/Tests/EditMode/CatalogEditModeTests.cs`(5개), `Assets/02.Scripts/Tests/PlayMode/CatalogPlayModeTests.cs`(키·색·영상·연습 선택).
- 수정
  - `CatalogPresenter.cs`: 목록 선택·색칠·제목 줄·설명 서식(`FormatDetail`)·영상 연결, `SelectPage`.
  - `GameController.cs`: `CatalogVideoPlayer` 추가, `SelectCatalogPage`, `HandleCatalogKeys`.
  - `GameUiPresenter.cs`: 목록 줄 바인딩, `SetBaseColor`(동적 색이 고대비 캐시에 되돌려지지 않게), 영상 층 고대비 제외.
  - `UiView.cs`: 도감 필드 추가, 쓰지 않는 `CatalogPreviousButton`·`CatalogNextButton` 제거.
  - `UiPrefabBuilder.cs`: 메뉴 `Multitask > UI > Rebuild Guide UI (Catalog)`(GuideUI만 재생성 + GuideScene).
  - `Assets/03.Prefabs/UI/GuideUI.prefab`, `Assets/01.Scenes/GuideScene.unity`: 위 메뉴로 재생성. GuideUI는 생성 후 수동 편집 이력이 없음(git log 확인).
  - `Multitask.PlayModeTests.asmdef`: `Unity.InputSystem.TestFramework` 참조 추가.

## 검증

- Unity 6000.3.22f1 열린 에디터(MCP)에서 컴파일 오류 0.
- EditMode 144/144 통과.
- PlayMode 11개: 1차 전체 실행 11/11 통과. 필드 정리 후 재실행에서 `Boot_IntroHandsOverToTheQuadrantMenuWithTheSymbolMusicTail` 1개 실패(OnHover 모드에서 SETTING 라벨 alpha 1) → 단독 재실행 통과. 이번 작업이 건드리지 않은 메인 메뉴이며, 실제 마우스 커서가 게임 창 SETTING 칸 위에 있을 때 생기는 흔들림으로 판단.
- 플레이 모드 화면 캡처로 확인: 받기 페이지에서 영상 재생(`IsShowingVideo=True`), 피하기 페이지는 슬롯 색 + `영상 준비 중`.
- 녹화 결과: 시드 57, 이음매 위치 차 0.98px, 첫·끝 프레임 평균 픽셀 차 0.09.
- MCP 키 시뮬레이션은 에디터가 백그라운드라 기존 Esc 동작에도 닿지 않아 사용 불가 → 키 조작은 InputTestFixture PlayMode 테스트로 검증.
- 웹(WebGL) 빌드에서의 영상 재생·루프 이음매는 확인하지 않음.

## 남은 위험과 다음 작업

- 웹 빌드에서 `isLooping` 루프 지점 끊김·자동 재생 확인 필요.
- 나머지 10개 가족 영상: `ILoopScript` 구현 추가 후 같은 방법으로 녹화.
- 난이도 선택·설정·결과 화면을 §17로 전환(현재 규칙만 있음). 전환 시 §14 남색·하늘색 규칙에서 해당 화면 제거.
- 메인 메뉴 십자선 `#1A4E78`(남색)은 인트로 영상과 묶여 있어 그대로 둠.

## Git

- 커밋 없음. 변경 파일은 작업 트리에 있음(`git status --short` 확인). 오늘 앞서 쓴 작업 로그 3개도 아직 커밋 전.
