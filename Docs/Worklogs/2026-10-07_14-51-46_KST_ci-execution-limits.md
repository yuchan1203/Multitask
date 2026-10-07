# 작업 내역서: CI 실행 및 결과 보관 제한 반영

- 완료 시각: 2026-10-07 14:51:46 KST
- 작업자: Codex (/root)
- 요청: 앞선 테스트/storage 조사에서 제안한 제한사항 반영
- 상태: 완료

## 결정

- 이번 요청은 CI 실행 범위, 중복 실행 취소, 결과 보관 제한 적용으로 해석함.
- 핵심 Unity EditMode/PlayMode 검사와 프로젝트 고정 버전 6000.3.22f1을 유지.
- 원격에서 main 직접 push를 사용하는 이력이 확인되어 main 코드 변경 검증도 유지. PR과 merge 후 main 실행의 중복을 완전히 제거하지 않음.
- 중복 PowerShell 조합 검사는 삭제 대신 workflow_dispatch 수동 실행으로 전환.
- 테스트 및 게임 코드 경로 오류 수정, 원격 artifact 삭제/설정 변경, 커밋/push는 이번 작업에 포함하지 않음.

## 변경 내용

- .github/workflows/unity-tests.yml
  - pull_request / main push에서 Assets/**, Packages/**, ProjectSettings/**, Unity workflow 자체, .gitattributes 변경 때만 실행.
  - Docs/Worklogs, 디자인 문서, README 등 문서 전용 변경은 실행 생략.
  - 같은 workflow와 github.ref의 이전 진행 중 실행을 취소하도록 concurrency 추가.
  - 업로드 결과에 retention-days: 7 명시. 실패 진단을 위해 always() 업로드 유지.
  - 수동 실행 및 기존 40분 job timeout 유지.
- .github/workflows/lightweight-validation.yml
  - push/pull_request 자동 트리거를 workflow_dispatch로 교체.
  - 같은 브랜치의 중복 수동 실행을 취소하는 concurrency 추가.
- 이 작업 내역서 추가. 이전 조사 로그는 보존.

## 검증

- git diff --check 통과.
- 임시 Python 표준 라이브러리 검사에서 두 workflow의 트리거 구성, PR/main 동일 paths 목록, 버전, 두 testMode, 보관 기간, concurrency 확인.
- 경로 매칭 12개 시나리오 통과: 작업 로그/디자인 문서/README만 변경하면 skip, 코드/씬/변형/패키지/프로젝트 설정/Unity workflow/LFS 설정/문서+코드 변경이면 run, 수동 경량 workflow만 변경하면 Unity skip.
- 변경 diff 직접 검토. 별도 YAML/Actions linter는 설치되어 있지 않아 실행하지 않음. 기존 Node 및 번들 Python에 YAML 모듈이 없는 것도 확인했으며 추가 설치하지 않음. 경로 시나리오 검사는 공식 GitHub 필터를 실제 실행한 결과가 아닌 로컬 정적 검증임.
- Unity C# 및 씬/asset 변경이 없어 Unity Test Runner 재실행 생략. GitHub Actions 원격 실행도 발생시키지 않음.
- 참고: https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax 및 https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency , https://github.com/actions/upload-artifact .

## 남은 위험과 다음 작업

- 기존 테스트의 Assets/Multitask 참조 오류는 남음. 이번 설정 변경은 테스트 성공을 보장하지 않음.
- 기존 artifact는 삭제하지 않았으며 새 retention은 향후 업로드에 적용됨.
- 향후 paths로 생략 가능한 checks를 branch protection 필수 검사로 지정할 경우 pending으로 merge가 막힐 수 있으므로 별도 검토 필요.
- GitHub 문서의 changed-file filter 한계(300개 파일) 및 대규모 diff의 동작은 이번 설정에 그대로 적용됨.
- main 또는 대상 PR에 변경이 반영된 뒤 실제 GitHub 트리거 동작 확인 필요.

## Git

- 브랜치 develop, HEAD b667e76aa65599995b6e1a2021d3dadc1300e435.
- 시작 시 앞선 조사 로그 1개가 untracked였으며 그대로 보존.
- 변경 workflow 2개와 신규 작업 로그 1개. 기존 조사 로그 1개 포함 총 Worklog untracked 2개.
- stage/commit/push 없음.
