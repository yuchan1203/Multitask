# 작업 내역서: 인트로 시작 대기 화면과 수렴하는 영상·음악 동기

- 완료 시각: 2026-10-30 17:17:56 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: 조사(`2026-10-30_17-00-28_KST_intro-playback-root-cause.md`)에서 제안한 A안에, 사전 조건(로딩 완료·창 포커스)이 갖춰지기 전에는 `LOADING...`, 갖춰지면 `PRESS ANY KEY TO START`를 띄우고 키·클릭으로 인트로를 시작하는 방식을 더해 구현. Esc는 건너뛰기 유지.
- 상태: 완료(커밋 안 함)

## 결정

- 시작 조건은 시간 추측 대신 상태로 판단한다: TitleScene 로드 끝, 영상 `prepareCompleted`, 상징 음악 `loadState` Loaded(또는 Failed), `Application.isFocused`. 다 맞으면 문구를 깜빡이는 `PRESS ANY KEY TO START`로 바꾼다.
- 시작 입력: Esc를 뺀 아무 키, 마우스 왼쪽·오른쪽·가운데 클릭. Alt·Ctrl·Windows 키 단독 입력은 제외한다(Alt+Tab으로 돌아올 때 시작되지 않게). Esc는 대기 중에도 건너뛴다.
- 문구는 Boot의 검은 덮개(`LoadingCover`)에 둔다. Boot에서 코드로 만들기 때문에 첫 프레임부터 보이고 프리팹은 바꾸지 않는다.
- 동기: 음악이 기준이다. 0.15초 넘게 어긋나면 한 번만 seek한다. 그 seek가 끝나고 0.5초 동안은 다시 seek하지 않는다. seek 완료 신호가 1초 안에 안 오면 기다림을 푼다.
- 영상은 모든 프레임을 키프레임(`-g 1`)으로 다시 인코딩했다(163KB → 2.6MB, 원본과 PSNR 59dB).
- `hidden.wav`는 Streaming에서 Compressed In Memory + Preload로 바꿨다. 시작 지연을 일정하게 하고 준비 상태를 확인할 수 있게 하려는 것이다.
- 재생 중 포커스를 잃으면(`OnApplicationFocus(false)`) 영상과 음악을 함께 멈추고, 포커스가 돌아오면 함께 이어 간다.
- 실패 시간 제한은 6초에서 10초로 늘렸고, 대기(준비·시작) 동안만 센다. 한 프레임은 최대 0.1초까지만 센다. 부팅 후 1초 대기, 안정 프레임 4개 대기, `introLoadingSeconds` 필드는 없앴다(BootScene YAML에는 이 필드 값이 저장되어 있지 않았다).

## 변경 내용

- `Runtime/UI/Menu/IntroVideoPlayer.cs`
  - `Play`를 `Prepare`(준비 후 첫 프레임 전에서 대기, `IsReady`)와 `Begin`(시작)으로 나눴다.
  - `SetPaused`, 순수 판단 함수 `ShouldSeek`, `SeekCount`를 추가했다.
  - seek 대기·쿨다운·시간 제한을 넣었다.
  - 재개나 seek 뒤에 다시 오는 `started`는 무시한다.
- `Runtime/UI/Common/LoadingCover.cs`: 정적 생성기를 컴포넌트로 바꿨다. 아래쪽 문구를 두고 `Show(text, blink)`를 추가했다. 1920×1080 기준 CanvasScaler를 쓴다.
- `Runtime/UI/Controllers/GameController.cs`
  - `BeginIntro`는 준비만 한다. `IntroCanStart`, `StartIntro`, `LoadingCoverMessage`를 추가했다.
  - `HandleIntroKeys`가 문구 갱신과 시작 입력을 처리하고, `IsIntroStartKey`를 추가했다.
  - 포커스 변화 때 인트로를 일시정지·재개한다.
  - 로딩 대기 코루틴과 `introLoadingSeconds`, `bootStartedAt`을 없앴다.
- `Runtime/Audio/GameAudioService.cs`: `IsIntroMusicReady`, `SetIntroMusicPaused`를 추가했다.
- `Assets/06.Sounds/BGM/hidden.wav.meta`: loadType 2→1, preloadAudioData 0→1.
- `Assets/StreamingAssets/Intro/multitask-intro.mp4`: 모든 프레임을 키프레임으로 다시 인코딩. `Tools/IntroVideo/render_intro.py`에 `-g 1`을 넣고 README에 설명을 추가했다.
- 테스트(`ImprovementEditModeTests`)
  - `IntroSync_SeeksOnlyPastTheDriftAndNeverOverAPendingSeek`
  - `IntroSync_RecoversFromAHitchWithAFewSeeksEvenAtAThousandFramesPerSecond`
  - `IntroStart_AnyKeyButEscAndBareModifiers`
  - `LoadingCover_ReadsLoadingThenPressAnyKey`
- 문서: `GAME_DESIGN_SPEC.md` §6.1(시작 대기, 동기 규칙, 포커스, 시간 제한), `USER_TEST_GUIDE.md` 인트로 항목.

## 검증

- 열린 에디터(Unity 6000.3.22f1)에서 컴파일 오류·경고 0.
- Test Runner: EditMode 148/148, PlayMode 11/11.
- 에디터 Play 실측(프레임별 영상·음악 시간 기록, MCP 자동 틱으로 루프 유지):
  - 문구: 부팅 0.01초 뒤 `LOADING...`, 준비가 끝나자 `PRESS ANY KEY TO START`로 바뀜.
  - 입력: Input System 키 이벤트(Space)로 시작됨. MCP `simulate_key`는 Game 뷰 포커스 규칙(`PointersAndKeyboardsRespectGameViewFocus`) 때문에 무시되어, 이벤트를 직접 넣어 확인했다.
  - 멈춤 없는 재생: 영상−음악 차이 최대 0.047초(이전 0.066초), seek 0회, 끝까지 재생 후 메인 메뉴.
  - 재생 중 0.4초 멈춤 주입(영상 2.0초 지점): 차이 −0.325초에서 seek 1회, 31ms 만에 차이 −0.025초로 회복. 이전 코드는 같은 상황에서 seek 4,710회 반복에 영상이 고정됐다.
  - 재생 중 포커스 상실 1.5초(`OnApplicationFocus(false/true)` 전송): 영상 4.000초·음악 4.011초에서 함께 멈췄다가 재개 후 함께 이어짐. 이후 seek 추가 없음, 인트로 끝까지 정상.

## 남은 위험과 다음 작업

- 실제 사람의 키 입력·창 전환은 사용자 눈 확인이 필요하다(측정은 이벤트를 넣어서 했다).
- WebGL 빌드는 확인하지 않았다. 클릭 뒤 시작하므로 자동재생 차단은 피하지만, 브라우저 `playbackRate`와 seek, 2.6MB 영상 로딩 시간은 빌드로 확인해야 한다.
- 영상 용량이 2.6MB로 늘었다(웹 첫 로딩 시간에 조금 영향).
- seek가 0.15초보다 오래 걸리는 환경에서는 0.5초 간격으로 다시 seek할 수 있다(반복 고착은 아니고 주기적 보정).

## Git

- 커밋하지 않음. 변경 파일 11개와 작업 로그 2개(조사 로그 포함)가 커밋되지 않은 상태다.
