# M3GameController 분할 · 레거시 Authoring API 정리 계획

> **레거시 구현 기록입니다.** 2026-08-21에 완료된 분할 계획이며 **현재 제품 규칙이 아닙니다.**  
> **현재 규칙:** [`GAME_DESIGN_SPEC.md`](GAME_DESIGN_SPEC.md) · 현재 코드 위치는 [`PROJECT_STRUCTURE.md`](PROJECT_STRUCTURE.md)

- 기준 시각: 2026-08-21 KST
- 상태: 구현 완료 (2026-08-21)
- 원칙: 동작 동일(behavior-preserving), `Main.unity` facade 유지

## 목표

1. [`M3GameController.cs`](../Assets/Multitask/Runtime/UI/M3GameController.cs) 책임을 Factory / Presenter / Orchestrator로 분리한다.
2. 호출되지 않는 M3/M4 `Configure*ForAuthoring` API를 제거한다.
3. PlayMode/EditMode가 쓰는 공개 facade 시그니처는 1차에서 유지한다.

## 목표 구조

| 타입 | 책임 |
|---|---|
| `MinigameModuleFactory` | 슬롯 모듈·뷰 생성 |
| `GameUiPresenter` | 화면 전환·버튼 바인딩·설정/난이도 UI |
| `SessionHudPresenter` | HP/시간/슬롯/안내 |
| `CatalogPresenter` | 도감 |
| `SessionFlowController` | 세션·스테이지 진행 |
| `M3GameController` | SerializeField·Awake 조립·테스트 facade |

## 단계

0. 테스트 기준선 + 이 문서
1. Authoring API 제거
2. ModuleFactory 추출
3. UI Presenter 분리
4. Session Orchestrator 분리
5. PROJECT_STRUCTURE·Worklog·회귀 검증

## 범위 밖

- `Main.unity`에서 `M3GameController` 컴포넌트 교체
- 미니게임 Prefab 전면 전환
- Web 빌드 경로 변경

## 구현 결과 (2026-08-21)

- M3/M4 `Configure*ForAuthoring` 및 `MultitaskBootstrap.ConfigureForAuthoring` 제거. 구성 경로는 Phase2 씬 직렬화 + Awake만 사용.
- 신규 타입: `MinigameModuleFactory`, `GameUiPresenter`, `SessionHudPresenter`, `CatalogPresenter`, `SessionFlowController`.
- `M3GameController`는 SerializeField·조립·테스트 facade로 유지.
