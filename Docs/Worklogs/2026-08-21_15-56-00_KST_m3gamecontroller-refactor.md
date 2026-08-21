# 작업 내역서: M3GameController 분할 · Authoring API 제거

- 완료 시각: 2026-08-21 15:56:00 KST
- 작업자: Auto (Composer)
- 요청: `M3GameController` 점진 분할 및 레거시 `Configure*ForAuthoring` 제거 (attached plan 구현)
- 상태: 완료

## 결정

- `Main.unity`의 `M3GameController`는 facade로 유지하고 내부만 분리한다.
- PlayMode/EditMode 공개 API와 MCP 스모크용 `PrepareNextStageIntroduction` facade를 유지한다.
- M3/M4 authoring 구성 경로는 폐기하고 Phase2 씬 직렬화 + Awake만 사용한다.

## 변경 내용

- 제거: `M3GameController.Configure*ForAuthoring`, `MultitaskBootstrap.ConfigureForAuthoring`
- 추가: `MinigameModuleFactory`, `GameUiPresenter`, `SessionHudPresenter`, `CatalogPresenter`, `SessionFlowController`
- `M3GameController` ~1112줄 → ~362줄 facade
- 문서: `Docs/M3GAMECONTROLLER_REFACTOR_PLAN.md`, `Docs/PROJECT_STRUCTURE.md` 갱신
- EditMode 테스트의 `ConfigureProceduralGauge` 호출을 Factory로 이전

## 검증

- EditMode: 20/20 통과
- PlayMode: 4/4 통과
- Runtime `Configure*ForAuthoring` 정적 검색: 0건
- Runtime Space 게임플레이 키 정적 검색: 0건
- MCP 4슬롯 스모크: seed 1, 매우 쉬움, active=4, HP 정상, 스프라이트 표시
  - 캡처: `Assets/Temp/pipeline-screenshots/refactor-4slot-smoke.png`

## 남은 위험과 다음 작업

- Presenter/Orchestrator는 아직 MonoBehaviour가 아니며 씬 직렬화 대상이 아니다(의도적).
- Prefab 기반 모듈 전환·`M3GameController` 씬 컴포넌트 교체는 범위 밖.

## Git

- 커밋/푸시 없음 (요청 없음)
