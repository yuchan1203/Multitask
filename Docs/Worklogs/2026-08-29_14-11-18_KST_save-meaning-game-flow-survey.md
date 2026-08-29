# 작업 내역서: 세이브 의미·플레이어 플로우 조사

- 완료 시각: 2026-08-29 14:11:18 KST
- 작업자: Cursor Grok 4.5 (file-search subagent)
- 요청: Unity 프로젝트의 플레이어 플로우와 “세이브”가 의미하는 바를 Docs/코드에서 조사
- 상태: 완료

## 결정

조사만 수행. 코드·제품 규칙 변경 없음.

## 변경 내용

- 신규: 본 작업 내역서만 추가

## 검증

문서·소스 읽기 조사. Unity Play Mode / Test Runner 미실행.

근거 요약:
- 빌드 씬: `ProjectSettings/EditorBuildSettings.asset` → `Assets/Multitask/Scenes/Main.unity`만
- 플로우: `AppFlowState` / `AppFlowController` / `SessionFlowController` / `GAME_DESIGN_SPEC.md` §7·§11–§14
- 세이브: `PlayerAccountStore` (`multitask.account.v1`) + `GameSettingsService` PlayerPrefs + `MT6-` 계정 코드
- Scratch: `variables-and-lists.md` Cloud 열 `no`, audit `cloudVariables: 0`
- Phase 8 남은 일: 메뉴/퍼시스턴스 신규 작업이 아니라 itch·고대비·Windows 패키징 등

## 남은 위험과 다음 작업

세이브/클라우드 설계 시 기존 `PlayerAccountState` 스키마와 계정 코드 전체 덮어쓰기 규칙을 깨지 않도록 주의.

## Git

조사만. 커밋 없음. 작업 내역서 untracked 추가 예정.
