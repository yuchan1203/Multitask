# 작업 내역서: 인트로 미재생 수정과 레거시 로고 화면 제거

- 완료 시각: 2026-10-30 16:38:23 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: BootScene 실행 시 레거시 화면(MULTI TASK 로고, 줄무늬, 분홍 시작 버튼)이 보이고 인트로가 안 나오는 문제 해결, 레거시 화면 정리
- 상태: 완료

## 원인

- `IntroVideoPlayer`가 `VideoTimeReference.ExternalTime`을 쓰고 `externalReferenceTime`을 0에 둔 채 `Play()`. 그런데 `externalReferenceTime`은 `started` 이벤트 뒤에만 움직였고, 음악도 `started` 뒤에만 시작했다. 외부 시계가 0에 머무는 동안 영상이 시작되지 않아 서로를 기다리다가 6초 시간 제한으로 끝남.
- 그 순간 영상 층이 꺼지면서 밑에 깔린 옛 로고 화면(대체 화면)이 보였다 → 사용자가 본 "레거시 화면".
- 확인: 부팅 뒤 같은 파일을 별도 VideoPlayer로 준비하면 0.23초. ExternalTime 설정 그대로면 준비 후에도 시작하지 않았고, 기본 시간 모드는 바로 시작. 에디터가 백그라운드일 때 이벤트 전달이 늦어 시각 측정은 대략적.

## 결정

- 영상은 자기 시계(`InternalTime`)로 재생하고, 음악 위치와 0.1초 넘게 어긋나면 그 위치로 다시 맞춘다(박자 동기 유지).
- 인트로 화면은 검은 바탕(로딩 커버와 같은 검정) + 영상 + "ESC 건너뛰기"만. 영상 실패 시는 이미 스펙대로 바로 메인 메뉴로 가므로 로고 대체 화면은 필요 없음.
- TitleUI 프리팹은 전체 재생성 대신 해당 요소만 지우는 메뉴로 처리(다른 프리팹 수정 보존).

## 변경 내용

- `IntroVideoPlayer.cs`: ExternalTime 제거, 드리프트 보정, 미사용 `startedAt` 삭제.
- `UiFactory.cs`: 인트로 화면을 검은 패널로, 로고·부제·시작 버튼 생성 제거, `introSubtitle` 매개변수 제거.
- `UiLayout.cs`: `RemoveLegacyIntroLogo`, `BuildForPrefab` 시그니처 정리.
- `UiPrefabBuilder.cs`: 메뉴 `Multitask > UI > Remove Legacy Intro Logo From Title Prefab` 추가 후 실행 → `TitleUI.prefab`에서 LogoMulti·LogoTask·Subtitle·IntroContinue·인트로 줄무늬 삭제, 배경 검정.
- `UiView.IntroContinueButton`, `GameController.introSubtitle`/`IntroSubtitle` 제거, 프레젠터 바인딩·라벨 갱신 제거. BootScene·GameUI·GuideUI·SettingUI YAML의 남은 빈 키 삭제.
- 테스트·검증: `CorePlayModeTests`(인트로 화면에는 건너뛰기 글자만), `ProgressPlayModeTests`(시작 버튼 라벨 검사 제거), `UiFactoryEditModeTests`(Create 인자), `GameplaySmokeRunner`(레거시 로고 없음 검사).
- `Docs/GAME_DESIGN_SPEC.md` §6.1 동기 방식·인트로 화면 구성 갱신.

## 검증

- 플레이 모드(BootScene): 영상 재생 중 영상 2.83초 / 음악 2.88초, 화면 캡처로 인트로 그림 확인, 약 15초에 메인 메뉴로 넘어감.
- EditMode 144/144, PlayMode 11/11 통과.
- 웹 빌드 인트로는 확인하지 않음.

## 남은 위험과 다음 작업

- 큰 끊김 뒤에는 영상이 음악 위치로 한 번 건너뛴다(이전보다 동기는 덜 부드러울 수 있음).

## Git

- 이 로그와 함께 main에 커밋. push 안 함.
