# 작업 내역서: 부팅 인트로 영상 적용

- 완료 시각: 2026-10-30 11:16:02 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: 게임을 처음 실행할 때 인트로 재생, ESC로 스킵, 인트로가 끝나면 아무 키로 메인 화면 입장. 사용자가 에디터에서 확인한 뒤 커밋·푸시·테스트.
- 상태: 구현 완료, **커밋하지 않음**(사용자 에디터 확인 대기)

## 결정

- 2차안 B2 확정(4박 07:27, 30fps 해석 사용자 확인). `render_intro.py --no-audio`로 소리 없는 영상을 만들어 `Assets/StreamingAssets/Intro/multitask-intro.mp4`(H.264 1280×720 30fps, 8.6초, 95KB)에 두었다. StreamingAssets URL 재생이라 에디터·Windows·WebGL이 같은 파일을 쓴다. `.gitattributes`상 mp4는 LFS.
- 음악은 영상에 넣지 않고 게임 오디오가 상징 음악(hidden.wav)을 영상 첫 프레임(`VideoPlayer.started`)에 처음부터 재생해 맞춘다. Intro 상태 진입 시에는 음악을 멈춰 둔다.
- 입력: Esc는 언제든 메인 메뉴, 다른 키·마우스 왼쪽 클릭은 영상이 끝난 뒤에만. 판정은 `IntroVideoPlayer.ShouldLeave`.
- 영상 실패(파일 없음, 오류, 6초 안에 시작 못 함)·배치 모드는 영상 레이어를 숨기고 기존 로고 화면으로 대체.
- TitleUI 프리팹은 전체 재생성 대신 `UiPrefabBuilder.AddIntroVideoToTitlePrefab`로 인트로 레이어만 추가(213줄 추가, 삭제 0). 사용자 커밋 `5edfbb9`의 프리팹 변화는 에디터 재직렬화(TMP 색, 둥근 모서리 재질)였고 그대로 보존.
- 2026-08-23 "인트로 생략" 결정은 이번 사용자 지시로 대체(SPEC §6.1).

## 변경 내용

- 신규 `Runtime/UI/IntroVideoPlayer.cs`: VideoPlayer(URL → RenderTexture → RawImage), 시작·종료·오류·시간 초과 처리, 마지막 프레임 유지.
- `GameController`: Awake에서 Boot→Intro 전환 후 TitleScene 로드, `BeginIntro`, `HandleIntroKeys`, `CompleteIntro`에서 영상 정지. `Intro` 공개 속성.
- `GameAudioService`: Boot/Intro는 음악 정지, `PlayIntroMusic()` 추가.
- `SessionFlowController`: 기존 인트로 키 처리(게임 키로 진행) 제거.
- `UiView`(`IntroVideoImage`, `IntroSkipHint`), `UiFactory.BuildIntroVideo`, `UiLayout.EnsureIntroVideo`, `UiPrefabBuilder.AddIntroVideoToTitlePrefab`(메뉴 `Multitask > UI > Add Intro Video To Title Prefab`).
- `Assets/03.Prefabs/UI/TitleUI.prefab`: 인트로 영상 레이어·건너뛰기 안내 추가.
- `GameplaySmokeRunner`: 인트로 통과와 씬 전환 대기 추가(씬 분리 이후 대기 없이 진행하던 문제도 함께 수정).
- `Tools/IntroVideo/render_intro.py`: `--no-audio`.
- 테스트: EditMode `Intro_EscSkipsAnytimeOtherInputOnlyAfterTheVideo`, `IntroVideo_IsARealH264FileInStreamingAssets`, PlayMode `Boot_OpensTheIntroAndEscLeavesItForTheMainMenu`, 음악 테스트 2건을 인트로 상징 음악 기준으로 수정.
- 문서: SPEC §6.1, PROJECT_STRUCTURE, USER_TEST_GUIDE.

## 검증

- Unity 6000.3.22f1 배치: EditMode 139/139, PlayMode 10/10, 컴파일 경고 0.
- WebGL 실제 재생 확인(앱 내장 브라우저, 로컬 서버):
  - 첫 Release 빌드에서 검은 화면 발견. 개발 빌드 추적 로그로 원인 확인: 웹에서는 TitleScene 로드가 `Start()`(Boot→Intro)보다 먼저 끝나 `BeginIntro`가 Boot 상태에서 그냥 돌아감. 전환을 Awake로 옮겨 해결. `Play` 예외 시 대체 화면으로 가도록 try/catch 추가.
  - 수정 후 개발 빌드: Prepared → Started, 영상 재생, 끝나면 마지막 프레임 유지·건너뛰기 안내 사라짐, 클릭으로 메인 메뉴, 재생 중 Esc로 즉시 메인 메뉴 확인.
  - 확인용 임시 로그는 제거.
- 빌드 산출물은 scratch 폴더(저장소 밖).

## 남은 위험과 다음 작업

- 에디터 Play에서의 확인은 사용자가 진행.
- 브라우저의 오디오 자동재생 정책 때문에 사용자 입력 전에는 소리가 안 날 수 있다(itch는 보통 클릭 후 실행).
- 최종 Release 빌드로는 수정 후 다시 확인하지 않았다(같은 코드의 개발 빌드로 확인).

## Git

- 커밋·푸시하지 않음. 사용자 확인 후 커밋·푸시하고 CI(수동 실행)를 돌린다.
