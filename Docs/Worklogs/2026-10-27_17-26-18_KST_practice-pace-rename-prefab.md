# 작업 내역서: CI main push, 속도 배율, 연습 모드, 개발 단계 이름 폐기, UI 프리팹 전환

- 완료 시각: 2026-10-27 17:26:18 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: (1) Unity 테스트를 main push에서 실행 (2) 난이도 속도 배율 1.0 기본·Inspector 조정 (3) 연습 모드: HP 100, 피격 1 고정, 무한, 언제든 종료, 시작 전 랜덤/AD/방향키 선택, 횟수 미반영 (4) 기본 웹 템플릿 폐기·Multitask 템플릿 사용 (5) 개발 단계 이름 폐기 (6) 사용자가 작업할 수 있도록 프리팹 전환
- 상태: 완료 (미니게임 오브젝트 프리팹 전환은 범위 밖으로 남김)

## 결정

- 연습 조작 선택 해석: "AD"는 왼손 변형(4변형 가족·균형은 A/D, 들어가기·칸피하기XY는 WASD, 동작 가족은 동작 A), "방향키"는 오른손 변형(방향키 좌우/2축, 동작 가족은 동작 B). 랜덤은 그 가족의 모든 변형(세로 포함) 중 무작위. 동작 가족에는 A/D·방향키 변형이 없어 이렇게 대응했다.
- 연습은 난이도 속도 배율을 쓰지 않는다(항상 1). 일시정지 대상도 아니다(Esc = 종료).
- 속도 배율은 두 값: `objectSpeedMultiplier`(이동·게이지 감소), `spawnIntervalMultiplier`(생성 간격·표적 재생성·들어가기 주기). 범위 0.25~4. 플레이어 이동과 피해량은 제외. 균형은 영향 없음.
- 프리팹 전환 범위: 화면 UI 전체(인트로·메뉴·난이도·세션 HUD·결과·도감·설정·일시정지·연습)를 `Assets/03.Prefabs/UI/GameUI.prefab` 하나로. 미니게임 오브젝트(11가족 뷰)는 변형별 방향 전환 로직이 코드에 묶여 있어 이번에는 하지 않았다.
- 이름 매핑: `M3GameController→GameController`, `M3UiFactory→UiFactory`, `M3UiView→UiView`, `Phase2SpriteLibrary→GameSpriteLibrary`, `Phase2GameplayModels.cs→GameplayModels.cs`, `Phase3ValidationRunner→GameplaySmokeRunner`, `Phase8ValidationRunner→WebCanvasCheckRunner`, `Phase3ValidationBuild→SmokeTestBuild`, `Phase8ValidationBuild→ReleaseWebBuild`, `Phase2VisualAssetSetup→VisualAssetSetup`, 테스트 `Phase6*/Phase7*/Phase4*/M3*` → 기능 이름, 필드 `phase2SpriteLibrary→spriteLibrary`, `verticalSliceDefinitions→fixedDefinitions`, `milestoneLabel→introSubtitle`, 미사용 `implementedFamilyCount` 및 도감 "IMPLEMENTED" 배지 제거, Tools 스크립트 6개 이름 변경. 역사 문서(Phase 폴더·Worklogs)는 수정하지 않았다.

## 변경 내용

- CI: `.github/workflows/unity-tests.yml` → `push: main`(Assets/Packages/ProjectSettings/워크플로 경로) + 수동 실행. develop PR 조건 삭제. `Docs/CI.md` 갱신. 메모리에 main 직접 커밋 기록.
- 속도 배율: `DifficultyDefinition`(Header "속도 곡선", Tooltip, `ConfigurePace`), `MinigameModuleBase.ObjectSpeedScale/SpawnIntervalScale`, 10개 모듈 적용, 난이도 에셋 6개에 1/1 명시.
- 연습 모드: `AppFlowState.Practice`(Catalog↔Practice, Practice→MainMenu), `PracticeOptions`, `PracticeController`, 도감 `연습하기` 버튼·조작 선택 카드, 연습 화면(헤더 HP/시간, 슬롯 1칸 크기, 종료 버튼, 결과 카드), `CatalogDefinition.familyId` + Catalog.asset 11페이지, 연습 중 메인 BGM.
- 웹 템플릿: `ProjectSettings.asset`와 개발 웹 빌드 프로필의 `webGLTemplate`를 `PROJECT:Multitask`, `webGLDecompressionFallback` 1로.
- 프리팹: `UiView` 직렬화 클래스로 분리(`UiView.cs`), `UiLayout` 루트 컴포넌트(Bind 시 체력바 재연결·플랫폼 레이아웃), 에디터 `UiPrefabBuilder`(메뉴 `Multitask > UI > Rebuild UI Prefab From Code`, 배치 `BuildAndAssign`), `GameController.uiPrefab` → Main.unity에 연결. 설정 화면 웹 레이아웃을 "데스크톱 배치 후 접기"(`ApplyPlatformLayout`)로 바꿔 프리팹에서도 동작. `SlotPanelFlash`·`MenuZigzagMotion` 필드 직렬화, `MaskedFillBar.AttachHorizontal`.
- 버그 수정: 모듈 재생성 시 피격 빨간 오버레이(HitFlash)가 플레이 영역 자식과 함께 지워져 첫 판 이후 사라지던 문제 → `Trigger`에서 재생성.
- 문서: SPEC §7.3 연습, §11.1 속도 배율, §16 템플릿, PROJECT_STRUCTURE(UI 프리팹 절·수정 위치), USER_TEST_GUIDE 6항목.
- 테스트: `PracticeEditModeTests`(4), `UiPrefabEditModeTests`(3), 배율 테스트 2(자산 기본값·Catch 이동 2배), PlayMode `Practice_RunsOneGameWithFixedDamageAndLeavesCountsAlone`. EditMode asmdef에 `Nobi.UiRoundedCorners` 참조 추가.

## 검증

Unity 6000.3.22f1 배치 모드.

- EditMode 133/134, PlayMode 7/9. 실패 3건은 모두 이전과 같은 LFS 음원 단언(오디오 클립 null).
- `MainScene_UsesRoundedUi…`는 음원 단언에서 멈춰 뒤쪽 글꼴 검사가 돌지 않으므로, 프리팹 텍스트 전체가 번들 한글 폰트를 쓰는지 `UiPrefabEditModeTests`에서 따로 확인(통과).
- 프리팹 생성 로그 정상, Main.unity diff는 클래스 식별자·필드 이름·`uiPrefab` 참조뿐.
- `Invoke-CombinationCheck.ps1`: conflictFailures=0, observed=30.
- 새 컴파일 경고 없음.

## 남은 위험과 다음 작업

- 실제 화면(에디터 Play/WebGL)에서 연습 모드·프리팹 UI를 눈으로 확인하지 않았다. 웹 빌드도 하지 않았다.
- 프리팹 생성 이후 UiFactory 코드만 고치면 화면에 반영되지 않는다. 메뉴로 다시 만들면 프리팹 수동 수정이 덮어써진다(문서화함).
- `randomizedSession` 꺼진 레거시 모드는 프리팹(randomizedSession=true 기준)과 맞지 않을 수 있다. 제품은 켜져 있다.
- 미니게임 오브젝트 프리팹 전환은 미진행.
- **시간 기록 정정:** 오늘 앞선 작업 내역서 3개(`2026-10-27_07-46-28`, `07-57-54`, `08-03-30`)의 파일명·완료 시각은 Git Bash `TZ=Asia/Seoul`이 UTC로 처리돼 9시간 이르게 적혔다. 실제는 약 16:46, 16:57, 17:03 KST다. 기존 로그는 규칙대로 고치지 않았다.

## Git

- main에 커밋. push하지 않음.
