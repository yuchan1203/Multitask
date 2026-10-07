# 작업 내역서: CI 테스트 필요성과 Actions 저장 공간 조사

- 완료 시각: 2026-10-07 14:48:56 KST
- 작업자: Codex (/root)
- 요청: 커밋 때 실행되는 테스트가 필요한지, GitHub Actions storage 낭비 여부 조사
- 상태: 완료

## 결정

- 조사만 수행. 워크플로, 테스트, 원격 설정, artifact를 변경하거나 삭제하지 않음.
- 테스트의 보호 가치와 실행 범위/결과 보관 비용을 구분함.
- 입력/조합 판단은 Docs/GAME_DESIGN_SPEC.md를 기준으로 검토함.
- 권장: 실제 코드/데이터 변경에서 Unity 검증 유지, 문서 전용 변경 제외, PR에서 검증하고 main 재실행 정책은 직접 푸시 여부에 맞춰 선택, concurrency로 오래된 실행 취소, 결과 artifact retention-days 3~7 적용.
- 현재 실패 경로부터 수정해야 의미 있는 CI가 됨. 로컬 Unity 검증 후 수동 CI를 사용하는 대안도 가능하지만 중앙 검증 보장은 약해짐.
- PowerShell 조합 검사는 C# 알고리즘을 복제하며 Unity 조합 테스트와 겹침. C# 실제 구현 검증을 남기고 중복 경량 검사는 제거/수동화 검토 가능.

## 변경 내용

- 이 작업 내역서만 새로 추가.
- 확인 파일: .github/workflows/unity-tests.yml, lightweight-validation.yml, Tools/Validation/Invoke-Phase4CombinationEvidence.ps1, Assets/02.Scripts/Tests, ProjectSettings/ProjectVersion.txt, Docs/GAME_DESIGN_SPEC.md, Docs/PROJECT_STRUCTURE.md, Git LFS hooks.

## 검증

- 초기 git status --short: clean. 로컬 develop, HEAD b667e76aa65599995b6e1a2021d3dadc1300e435. 원격 main 최신 실행도 같은 SHA.
- 원격 main workflow 파일 내용과 로컬 설정을 대조. Unity 6000.3.22f1 고정은 프로젝트 버전과 일치.
- 로컬 post-commit/pre-push는 Git LFS 작업만 함. 테스트는 로컬 커밋마다 실행되지 않음.
- 두 workflow는 main push 및 pull_request 이벤트에서 실행. Unity workflow는 수동 실행도 제공. paths 필터와 concurrency 없음.
- GitHub API에서 보이는 실행 전체 7개: Unity tests 3개 모두 failure, 경량 4개 중 3개 failure / 1개 success. 삭제된 이력은 확인할 수 없음.
- 최신 Unity 실행 37575693096: EditMode 114 total / 96 passed / 18 failed, PlayMode 6 total / 1 passed / 5 failed.
- PlayMode 실패 5개 모두 Assets/Multitask/Scenes/Main.unity 로딩 오류. 현재 씬은 Assets/01.Scenes/Main.unity.
- EditMode 실패에는 이전 Assets/Multitask 데이터/스프라이트 경로 오류, 빈 에셋 검색, 추가 assertion 실패가 포함됨. 모든 18개가 경로 수정만으로 해결된다고 단정하지 않음.
- 최신 경량 실행 37575693230: Assets/Multitask/Data/Variants 경로가 없어 Get-ChildItem에서 실패. 현재 변형 위치는 Assets/07.Datas/Variants.
- 최신 두 Unity job 실제 경과는 11분 11초 + 12분 50초, 합계 약 24분. 병렬 실행의 벽시계 시간은 약 13분. billing timing API의 billable.total_ms는 0이므로 이 시간만으로 청구액을 계산하지 않음.
- artifact 6개, 모두 미만료, size_in_bytes 합계 1,701,908 bytes (약 1.62 MiB). 최신 2개 합계 567,141 bytes. 생성일/만료일에서 약 90일 보관 확인.
- active cache 0개 / 0 bytes. workflows에 actions/cache 없음.
- Unity 결과 artifacts를 always()로 저장하며 retention-days 미지정. 경량 검사는 결과를 runner에 만들지만 upload하지 않음.
- API로 branch protection 조회는 403 (private repo plan restriction). 필수 status checks 설정은 검증 못함.
- 공식 자료: https://docs.github.com/en/billing/concepts/product-billing/github-actions 및 https://docs.github.com/en/actions/how-tos/manage-workflow-runs/remove-workflow-artifacts . 실행 시간과 저장 공간은 별개이며 artifacts/Packages는 공유 allowance를 사용. 보관 기간은 upload-artifact 설정으로 조정 가능.
- 조사 목적이므로 새 Unity 실행/재실행 및 dotnet build를 수행하지 않음. 현재 CI 로그와 소스가 근거이며 수정 후 성공 여부는 미검증.

## 남은 위험과 다음 작업

- 이 저장소의 현재 artifacts는 작으므로 계정 storage 초과의 주원인이라는 근거 없음. 계정 전체의 다른 저장소, GitHub Packages, 누적 GB-hours 및 청구 화면은 미조회.
- 새 retention 설정은 기존 결과를 바로 정리하는 수단이 아님. 기존 artifact 삭제는 별도 승인 필요.
- C# 조합 검사는 현재 경로 오류로 일부 실패하고 있으므로 경량 검사 제거 전에 정상화/검증해야 함.
- 추천 변경은 미적용. 테스트 18개 전체 원인의 상세 분류와 수정 후 전체 Unity 회귀 검증은 다음 구현 작업 범위.

## Git

- 시작 상태 clean, develop / b667e76 (chore: 정리).
- 새 Worklog 1개만 추가, stage/commit/push 없음.
- 종료 git status --short를 별도 확인.
