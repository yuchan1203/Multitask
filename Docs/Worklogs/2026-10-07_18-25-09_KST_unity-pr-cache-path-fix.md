# 작업 내역서: 테스트 경로 수정과 PR 전용 캐시 검증

- 완료 시각: 2026-10-07 18:25:09 KST
- 작업자: Codex (/root)
- 요청: Unity 테스트 경로 오류 수정, 재검증, develop→main PR 전용화 및 캐시로 임포트 최소화
- 상태: 완료

## 결정

- 현재 develop 작업을 유지하고 PR #6에서 자동 실행을 실제 검증. main merge는 하지 않음.
- push 자동 실행 제거, main 대상 develop head의 non-draft PR에 한정. opened/synchronize/reopened/ready_for_review와 workflow_dispatch 사용.
- 두 mode는 단일 job의 testMode all로 실행하여 Library를 공유.
- Library cache는 OS/Unity 고정 버전/패키지 해시/에셋 및 프로젝트 설정 해시로 구분하고 같은 패키지 prefix를 fallback으로 사용. 캐시 저장 공간 한도 증액 없음.
- 기존 assertion을 완화/삭제하거나 실패를 성공으로 처리하지 않음.
- 로컬 원본 오디오 LFS 포인터는 변경하지 않고 실제 LFS checkout을 하는 CI로 전체 검증.

## 변경 내용

- .github/workflows/unity-tests.yml: PR 조건, draft 생략, push 제거, 단일 all-mode job, actions/cache@v4 Library 복원/저장, 회차별 artifact 이름. 기존 concurrency/7일 retention/40분 timeout 유지.
- Assets/02.Scripts/Tests/EditMode/CoreEditModeTests.cs: 현재 Scenes/Data/Sprites/Audio/Resources 경로 및 검증 보고서 출력 경로 수정.
- Assets/02.Scripts/Tests/EditMode/Phase4ControlEditModeTests.cs: 변형 데이터 경로 수정.
- Assets/02.Scripts/Tests/PlayMode/CorePlayModeTests.cs, Phase6PlayModeTests.cs, VeryHardCodeRevealPlayModeTests.cs: 메인 씬 경로 수정.
- Tools/Validation/Invoke-Phase4CombinationEvidence.ps1: 변형 데이터 경로 및 기본 출력 경로 수정.
- 과거 Phase4 문서에 쓰던 테스트 부작용을 발견하고 이번 실행이 변경한 Generated timestamp를 HEAD의 원래 내용으로 복원. 이후 보고서는 ValidationArtifacts/combinations에 출력. 기존 역사 문서 변경 없음.
- 씬/asset/meta/GUID 변경 없음. 현재 Main 씬 meta GUID와 EditorBuildSettings 참조 일치 확인.
- 기존 PR 정책 조사 로그를 함께 커밋. 이 완료 로그는 로컬에 보존하며 추가 PR synchronize 실행 방지를 위해 push하지 않음. 열린 PR은 누적 diff가 paths 필터에 걸리므로 로그-only head 변경도 재실행을 유발할 수 있음.

## 검증

### 로컬

- Unity CLI 스킬로 고정 6000.3.22f1 batch Test Runner 사용. dotnet build 미사용.
- EditMode 114개 중 113개 통과, 오디오 자산 count가 0인 1개 실패.
- PlayMode 6개 중 4개 통과, 오디오 참조 equality 검사 2개 실패.
- Assets/06.Sounds의 파일들이 git-lfs 포인터이고 git lfs ls-files에서 미복원 상태임을 확인. 검사 무시/완화 없이 remote LFS checkout 검증으로 진행.
- 경량 조합 검사: conflictFailures=0, observed=30, missing 없음, retryOk=True, changed=40, axisOk=True.
- stale Assets/Multitask 참조가 Tests와 해당 validator에서 모두 제거됨. PR 조건/paths/cache/retention 단일 job 정적 확인 및 git diff --check 통과.

### 최초 PR 실행 (cache miss)

- PR: https://github.com/yuchan1203/2d_multitask_scratch/pull/6
- run: https://github.com/yuchan1203/2d_multitask_scratch/actions/runs/37597349132
- commit a78080240824e8bb3ec0be26f979aa957ff0f1fb, pull_request 이벤트.
- 전체 job 14분 22초. 모든 단계 success.
- NUnit XML: EditMode 114/114 passed, PlayMode 6/6 passed, 실패 0.
- PlayMode 첫 assetDatabaseRefresh 361.587683479초, projectLoad 369.65196705초.
- 같은 job의 EditMode refresh 16.900929907초: 최초 임포트 중복 감소 확인.
- Cache not found 후 cache saved 로그 확인. 저장 크기 1,252,910,653 bytes.

### 캐시 재사용 PR 실행

- run: https://github.com/yuchan1203/2d_multitask_scratch/actions/runs/37599129354
- commit ed264eeaada064025ccc3f534a6d4736e9e0b102, PR synchronize 자동 실행.
- 직전 commit과 차이는 artifact 이름에 github.run_attempt를 추가한 workflow 1줄. 테스트 코드와 cache key는 같음.
- 전체 job 9분 6초. 모든 단계 success, PR check EditMode and PlayMode SUCCESS.
- NUnit XML: EditMode 114/114 passed, PlayMode 6/6 passed, 실패 0.
- Cache restored successfully, exact primary key hit, not saving cache 로그 확인.
- PlayMode refresh 65.294657703초, projectLoad 75.973489816초. EditMode refresh 16.972001212초.
- 최초 refresh 약 82% 감소 (361.59→65.29초). 전체 job 약 37% 단축 (862→546초).
- 디스크 정리 2분 1초, cache 복원 24초, Run Unity tests 6분 24초. 이미지 준비/라이선스/Editor 재시작 등은 남음.
- 활성 cache 1개, 1,252,910,653 bytes (약 1.17 GiB). 중복 save 없음.
- 최신 artifact multitask-unity-results-1: 44,256 bytes, 생성 2026-10-07T09:22:39Z, 만료 2026-10-14T09:22:37Z, 약 7일 보관.
- 결과 파일/로그는 gitignored ValidationArtifacts/ci-cold-37597349132 및 ci-warm-37599129354에 저장.
- PR 설명을 최종 검증 결과로 갱신하고 Codex task에 PR attachment 추가.

## 남은 위험과 다음 작업

- 최초 cache miss는 14분 22초로 이전 두 병렬 job의 약 12분 대기보다 길었음. 안정적인 성능 보장으로 일반화하지 않고 동일 PR 두 실행 측정치만 보고.
- 최신 cache hit도 9분 6초 걸림. Library 캐시는 Docker 이미지 준비나 disk cleanup을 제거하지 않음.
- PR-scoped 캐시이므로 새 PR에서 재사용 범위가 달라 첫 실행은 miss일 수 있음. default/base main의 cache seed는 이번 작업에서 만들지 않음.
- 로컬 오디오 LFS 미복원 상태는 그대로임. 로컬 전체 검사 통과라고 주장하지 않음.
- Unity 120개 자동 검사 통과이며 WebGL build/수동 제품 acceptance까지 검증한 것은 아님.
- main 정책 반영은 PR merge 후 적용. main direct push/다른 head branch PR은 의도적으로 자동 Unity 검사 대상이 아님.
- 기존 artifacts 삭제 및 cache 한도 증액 없음. Node20 deprecation/ubuntu-latest 미래 이동 안내는 남아 있음.

## Git

- a780802 ci: validate release PRs with cached Unity imports — origin/develop push 완료.
- ed264ee ci: keep test artifacts distinct across reruns — origin/develop push 완료, 최신 PR head와 일치.
- PR #6 OPEN, develop→main, non-draft, 최신 check SUCCESS. merge 미수행.
- 이 완료 Worklog 1개만 untracked. 나머지 코드/설정 변경은 모두 commit/push 완료.
