# 작업 내역서: CI 제한 커밋·푸시 및 원격 테스트 판정 확인

- 완료 시각: 2026-10-07 15:06:43 KST
- 작업자: Codex (/root)
- 요청: 새 커밋을 만들고 푸시한 후 이번 테스트 통과 여부 확인
- 상태: 완료 (커밋/푸시 및 판정 확인 완료, 테스트 결과는 실패)

## 결정

- 현재 작업 브랜치 develop을 유지하고 origin/develop에 일반 push. main은 변경하지 않음.
- develop push는 자동 테스트 대상이 아니므로 해당 커밋을 workflow_dispatch로 수동 검증.
- 사용자 요청은 통과 여부 확인으로 범위를 해석. 기존 게임 코드 및 테스트 경로 수정은 하지 않음. 최초 안내에서 실패 시 수정/재검증도 언급했으나 실제 수행 범위는 판정 확인이며 수정 완료로 주장하지 않음.
- 실패 assertion을 무시하거나 continue-on-error로 성공 처리하지 않음.

## 변경 내용

- 이전 CI 설정 변경 및 조사/설정 작업 로그 2개를 68220b7a1f9841bc098a8ff4e57a7a14bfe20fc8 (ci: limit Unity validation runs and artifact retention)으로 커밋.
- origin/develop push 완료, 원격 ref SHA와 로컬 커밋 동일함을 API로 확인.
- 이 검증 작업 로그 추가. 테스트 결과 파일은 gitignore 대상 ValidationArtifacts/ci-37578545629에 다운로드하여 보존.

## 검증

- git fetch 후 develop/origin/develop의 시작 SHA b667e76 확인. stage 전/후 git diff --check 및 git status --short 확인.
- Unity workflow 실행: https://github.com/yuchan1203/2d_multitask_scratch/actions/runs/37578545629
- event workflow_dispatch, branch develop, head_sha 68220b7a1f9841bc098a8ff4e57a7a14bfe20fc8.
- status completed / conclusion failure. 실제 Unity 6000.3.22f1 GitHub 배치 Test Runner 결과이며 dotnet build 사용하지 않음.
- EditMode: 114 total / 97 passed / 17 failed / 0 skipped.
- PlayMode: 6 total / 1 passed / 5 failed / 0 skipped.
- 두 job은 각각 12분 1초(EditMode), 10분 2초(PlayMode). checkout 및 환경 준비, 결과 업로드는 성공; Run Unity tests 단계는 실패.
- GitHub API 상태와 다운로드한 editmode-results.xml/playmode-results.xml을 함께 확인.
- PlayMode 실패 5개는 모두 Assets/Multitask/Scenes/Main.unity 로딩 오류. 현재 씬은 Assets/01.Scenes/Main.unity.
- EditMode 실패 17개는 에셋/폰트/스프라이트/변형 조회 실패 및 그에 따른 조합 검사 실패이며 테스트 소스의 Assets/Multitask 참조와 부합. 런타임 수정이나 경로 수정 후 통과 여부는 미검증.
- 이전 실행의 18개 실패 중 Lane_FatalHitDuringTickDoesNotThrowWhenStopClearsHazards는 이번 실패 목록에 없음. 이전과 실패 개수가 다르므로 동일 결과로 간주하지 않음.
- 원격 커밋의 workflow 설정에서 retention-days: 7 / cancel-in-progress: true 재확인.
- 신규 playmode artifact: 279270 bytes, created_at 2026-10-07T06:03:13Z, expires_at 2026-10-14T06:03:12Z.
- 신규 editmode artifact: 287831 bytes, created_at 2026-10-07T06:05:13Z, expires_at 2026-10-14T06:05:12Z.
- 각 신규 artifact의 보관 기간 약 7일 실제 확인.
- 해당 SHA 실행 목록에는 수동 Unity tests 1개만 있음. 경량 workflow 자동 실행 없음.
- 로컬 unity status에는 연결 인스턴스가 없었으므로 로컬 Test Runner 중복 실행은 생략. GitHub 실제 결과가 검증 근거.

## 남은 위험과 다음 작업

- 테스트는 통과하지 못함. CoreEditModeTests / Phase4ControlEditModeTests 및 PlayMode 클래스들의 오래된 경로 수정과 고정 Unity 버전 재검증이 필요.
- 이번 커밋은 develop에만 반영되었으며 main의 자동 CI 정책은 아직 이전 설정임.
- PR/main paths 필터로 생략되는 동작은 이번 수동 실행으로 검증되지 않음. 7일 artifact 보관은 실제 확인됨.
- 기존 원격 artifacts는 삭제하지 않음.
- Node.js 20 action deprecation 및 ubuntu-latest 향후 이동 안내가 있었지만 이번 테스트 실패 원인은 NUnit 검사 실패임.

## Git

- 검증 대상 커밋: 68220b7a1f9841bc098a8ff4e57a7a14bfe20fc8.
- 해당 커밋은 origin/develop에 push 완료.
- 검증 후 workflow/게임/테스트 파일 변경 없음. 이 작업 로그만 추가하여 별도 docs 커밋·푸시 예정.
- 최종 상태 및 원격 SHA를 문서 커밋 push 후 별도 확인.
