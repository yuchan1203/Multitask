# 작업 내역서: Unity CI runner 디스크 용량 보강

- 완료 시각: 2026-09-02 14:26:07 KST
- 작업자: Codex
- 요청: Phase 22 원격 Unity CI 실행 및 결함 교정
- 상태: 부분 완료

## 결정

GitHub-hosted runner가 Unity 6 Linux IL2CPP 이미지를 푸는 도중 디스크가 소진되는 문제를
secret 또는 테스트 실패와 분리했다. 외부 action은 최신 안정 릴리스의 정확한 commit SHA로
고정하고, Unity 실행에 필요하지 않은 runner SDK와 swap만 제거한다.

## 변경 내용

- Unity test job 앞에 `jlumbroso/free-disk-space` 고정 SHA 단계를 추가했다.
- 실패 전에는 action output이 비어 artifact 경로까지 사라지던 문제를 없애기 위해
  EditMode/PlayMode artifact 경로를 명시적으로 고정했다.

## 검증

- 첫 GitHub Actions 실행에서 세 Unity secret가 모두 마스킹된 값으로 주입됨을 확인했다.
- 첫 실행의 두 mode는 Unity 테스트 시작 전 Docker image 추출 중
  `no space left on device`로 실패했다.
- YAML diff 및 `git diff --check`를 통과했다. 수정 후 원격 재실행 결과는 PR check에 남긴다.

## 남은 위험과 다음 작업

- GitHub-hosted runner 이미지 구성에 따라 확보 용량이 달라질 수 있으므로 실제 재실행으로
  Unity image 추출과 license activation을 확인해야 한다.
- 세 secret의 실제 값은 로그·문서·Git에 기록하지 않았다.

## Git

- 브랜치: `agent/phase22-structure`
- 이 로그와 workflow 수정은 같은 후속 커밋에 포함한다.
