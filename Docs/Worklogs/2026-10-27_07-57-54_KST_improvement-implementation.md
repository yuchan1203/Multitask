# 작업 내역서: 개선안 일괄 구현

- 완료 시각: 2026-10-27 07:57:54 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: "가능한거 싹 진행해준 다음에 다시 보고해줘" (직전 개선안 `2026-10-27_07-46-28_KST_improvement-plan.md` 기준)
- 상태: 부분 완료 (가능한 항목 구현, 설계 결정이 필요한 항목은 보류)

## 결정

- 사용자의 "싹 진행" 지시를 SPEC 변경 승인으로 보고, 게임 규칙이 바뀌는 항목(슬롯 순서, 일시정지, 기록, 고대비)은 `GAME_DESIGN_SPEC.md`를 먼저 갱신했다.
- 2026-09-16 사용자 결정 유지: 오디오(LFS 복원, 효과음/음악 볼륨 분리)는 손대지 않았다. 숫자 0 = 넘버패드 0 별칭은 유지했고, 이 별칭으로 노트북 사용자가 이미 동작 A를 쓸 수 있어 넘버패드 안내(C-13)는 추가하지 않았다.
- Phase8 `RELEASE_NOTES.md`의 "동작 A 기본 오른쪽 Shift"는 1.0.0 출시 시점 기준으로 사실이며 역사 스냅샷(읽기 전용)이라 고치지 않았다(개선안 D-14 철회).
- 보류: 난이도별 속도 곡선(B-6), 연습 모드(B-9), 가족 등장 빈도 가중치, Phase2/M3 이름 정리, 프리팹 전환(D-17), 개발 웹 프로필의 템플릿 변경. 모두 튜닝·사용자 결정·대규모 직렬화 변경이 필요하다.

## 변경 내용

### 안정화
- 경로: `Assets/Multitask/...` → 현재 폴더(`01.Scenes`, `02.Scripts`, `04.Sprites`, `06.Sounds`, `07.Datas`, `Resources`). README, Docs/README, PROJECT_STRUCTURE(트리 재작성), USER_TEST_GUIDE, SPEC, Bluepixel 문서, `Phase2VisualAssetSetup.cs`, `ProjectSettings.asset` templateDefaultScene, 개발 Build Profile.
- `.gitignore`: 새 위치 `Assets/Resources/SupabaseSecrets.asset`(+meta)과 `Assets/07.Datas/Local/...` 추가. 기존 규칙은 옛 경로만 막고 있어 키 에셋이 커밋될 수 있었다.
- 클라우드: `CloudSyncService`에 `sessionEpoch` 추가. Bind/Logout마다 증가, Login/GET/Upsert/Refresh 콜백은 다른 세대면 버린다. `SupabaseRestBackend.ParseGet`은 `v`가 1 미만이거나 현재보다 크면 `CloudKind.UnsupportedVersion`으로 실패(문구 "새 버전의 클라우드 세이브입니다. 게임을 업데이트하세요").
- 진행 중 판 보호: 클라우드 설정 적용이 판 도중이면 모듈 재생성을 미루고(`modulesNeedRebuild`) 다음 판 준비 때 재생성.
- 풀: `PoolService.ReleaseTemplatesUnder(Transform)`. `RebuildModules`가 슬롯별로 호출해 템플릿 버킷·대기 복제본·매핑을 해제.
- `GameUiPresenter`: 파괴된 Graphic을 `baseGraphicColors`에서 제거.
- 테스트 격리: `CloudSessionStore.UseKeyPrefixForTests`. 클라우드 테스트는 `multitask.tests.cloud.` 키만 지운다.
- 테스트가 Docs를 덮어쓰는 문제는 이미 `ValidationArtifacts/`(gitignore)로 옮겨져 있어 추가 변경 없음.

### 게임성
- `CombinationGenerator`: 네 게임 선택 후 같은 RNG로 슬롯 순서를 섞음(`ShuffleSlots`). PowerShell 검증 스크립트도 동일하게 맞춤. 시뮬레이션상 수정 전 4번째 슬롯의 들어가기·칸피하기XY 점유율 2.4%(1번째 6.7%).
- 일시정지: 단계 안내/실행 중 Esc, 실행 중 포커스 이탈 시 자동. `Time.timeScale=0`, `AudioListener.pause`, 모듈 컴포넌트 비활성. 카드에 `계속`·`메인 메뉴`. 배치 모드에서는 포커스 자동 정지를 건너뜀.
- 기록: `DifficultyCountRecord.bestSeconds`(선택 필드, `v`=1 유지), `RunSession.SurvivedSeconds`, `PlayerAccountStore.RecordSurvival/BestSeconds`, 실패 결과 요약 `버틴 시간 … · 게임 n/4` + `최고 …초`/`새 기록!`(`ResultPresentation`).
- 고대비: `HighContrastColor`로 분리. grayscale ≤ 0.55 채움은 0.6배로 어둡게 해 남색 강조가 기본 하늘색과 구분됨.

### 정리
- `MinigameDefinition`: 미사용 `prefab`, `startAction`, `preferredSlot`, `selectionWeight`와 `ConfigureVariant`, `SetPrefab`, `SetStartAction` 제거. 41개 Minigames/Variants 에셋 YAML에서 해당 키(모두 null/기본값) 삭제. GUID·m_Script 참조는 그대로.
- `Phase8ValidationBuild`: 버전 `1.0.0` 하드코딩 제거. `--build-version=` 인자를 줄 때만 덮어씀.

### 문서
- SPEC: 기준일, §6 슬롯 순서·가족 빈도 차이, §7.1 일시정지, §7.2 결과 기록, §11·§12 기록 포함, §14 예외·고대비 규칙.
- USER_TEST_GUIDE 체크리스트 6줄, api-contract `bestSeconds`.

### 테스트 추가
- `ImprovementEditModeTests`(7개), Cloud 테스트 4개(늦은 GET 무시 2, 미지원 버전, 테스트 키 공간), 슬롯 편향 수치 단언(CoreEditModeTests), PlayMode `Pause_FreezesRunAndCanQuitToMainMenu`, `Failure_ShowsSurvivedTimeAndStoresBest`.

## 검증

Unity 6000.3.22f1 배치 모드 Test Runner.

- 기준선(변경 전): EditMode 113/114. 실패 `CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants`(AudioClip 기대 27, 실제 0 — LFS 포인터).
- 최종: EditMode 124/125, 실패는 같은 1건. PlayMode 6/8, 실패 2건 `MainScene_UsesRoundedUi…`(:109)와 `Music_UsesSymbolTheme…`(:190) 모두 `CurrentMusic`/`MainMusic` 오디오 클립 null 단언. 새 테스트 전부 통과. PlayMode 변경 전 기준선은 따로 돌리지 않았고, 실패 지점이 음원 클립 단언이라 LFS 원인으로 판단했다.
- 새 컴파일 경고 없음(남은 CS0618/CS0114는 기존).
- `Tools/Validation/Invoke-Phase4CombinationEvidence.ps1`(scratch 출력): conflictFailures=0, observed=30, retryOk=True, axisOk=True.

## 남은 위험과 다음 작업

- LFS 음원 미복원(사용자 담당). 복원 후 EditMode/PlayMode 전체 재실행 필요.
- 이미 배포된 1.0.0 웹 클라이언트는 `bestSeconds`를 모른다. 그 클라이언트가 클라우드에 올리면 newer-wins 전체 덮어쓰기로 기록이 0이 될 수 있다.
- 슬롯 순서 섞기로 같은 시드의 조합 순서가 이전 버전과 달라졌다(고정 시드 재현 기록은 재생성 필요).
- 고대비에서 0.25~0.55 밝기 채움이 모두 어두워진다. 실제 화면 캡처 확인은 하지 않았다.
- 일시정지·포커스 자동 정지의 WebGL/itch iframe 실기 확인은 하지 않았다.
- 개발 웹 Build Profile은 템플릿이 `APPLICATION:Default`라 SPEC §16의 16:9 레터박스가 빠진다. 프로필 사용 의도를 사용자가 정해야 한다.
- 보류 항목: 난이도 속도 곡선, 연습 모드, 가족 빈도 가중치, 이름 정리, 프리팹 전환.

## Git

- HEAD 0bfdd6c(main). 커밋하지 않음. 변경: 수정 74파일, 신규 `ResultPresentation.cs`, `ImprovementEditModeTests.cs`와 각 .meta, 작업 내역서 2개.
