# 작업 내역서: Unity CI를 수동 실행으로만

- 완료 시각: 2026-10-30 10:37:03 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: "수동 실행만" (Actions 종량제 과금 최소화)
- 상태: 완료 (로컬 커밋, 푸시는 사용자 확인 후)

## 결정

- `unity-tests.yml`의 `push` 트리거(main, 경로 필터) 삭제, `workflow_dispatch`만 남김. `lightweight-validation.yml`은 이미 수동 전용이라 그대로.
- 이 변경은 원격에 올라가야 효과가 있다. 새 워크플로에는 push 트리거가 없어 이 커밋을 푸시해도 CI는 돌지 않는다.

## 변경 내용

- `.github/workflows/unity-tests.yml`: 트리거를 수동 실행만으로, 실행 방법 주석.
- `Docs/CI.md`: 수동 실행 전용과 실행 방법(Actions 탭 Run workflow, `gh workflow run "Unity tests" --ref main`), 로컬 우선 기준.
- 에이전트 메모리 갱신(저장소 밖).

## 검증

- 두 워크플로 파일에 `push` 트리거가 없음을 확인. 코드 변경이 없어 Unity 테스트는 돌리지 않음.

## 남은 위험과 다음 작업

- 푸시 전까지 원격 main은 여전히 push로 CI를 실행한다(이 커밋 이전 로컬 커밋 `4f1b068`은 Docs만이라 실행 안 됨).

## Git

- main에 로컬 커밋. 푸시하지 않음.
