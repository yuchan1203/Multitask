# 작업 내역서: PR 전용 Unity 테스트 정책 및 실행 시간 검토

- 완료 시각: 2026-10-07 15:08:25 KST
- 작업자: Codex (/root)
- 요청: develop에서 main으로 PR할 때만 Unity 테스트를 실행하는 정책의 타당성과 긴 실행 시간 검토
- 상태: 완료 (조사/추천)

## 결정

- 사용자 질문은 정책 검토로 해석. workflow 수정, commit/push, 원격 테스트 재실행을 수행하지 않음.
- 권장: develop→main PR 생성 및 코드 갱신 때 검증, develop 일반 push 및 merge 후 main push는 실행하지 않음. 필요시 workflow_dispatch 유지.
- PR이 열려 있는 상태의 develop push는 PR synchronize 이벤트로 검증해야 함. 최초 PR 생성만 검증하면 최신 코드가 검증되지 않음.
- draft PR에서는 Unity job 생략하고 ready_for_review 이벤트에서 실행하는 방안 권장.
- 속도 최적화는 테스트 수를 줄이기보다 Library cache와 두 mode의 중복 초기화 감소를 우선 검토.
- 향후 main 직접 push/다른 source branch hotfix를 허용하면 PR 전용 정책의 검증 사각지대를 별도로 처리해야 함.

## 변경 내용

- 이 작업 내역서만 새로 추가. 기존 workflow 및 게임/테스트 코드 변경 없음.

## 검증

- git 시작 상태 clean.
- 현재 develop workflow: Unity push 이벤트는 main만 대상, pull_request는 base branch 제한 없이 기존 paths 필터 적용, 수동 workflow_dispatch 제공. develop push 자동 검증은 이미 없음.
- 직전 실행 37578545629는 사용자가 통과 여부 확인을 요청해서 실행한 workflow_dispatch임.
- API jobs/steps timing 재조회 및 다운로드 보존 결과 XML, Unity editor 로그 확인.
- EditMode 전체 job 12분 1초. 디스크 정리 1분 56초, Unity runner step 9분 56초. 최초 Asset Pipeline Refresh 357.347초, 전체 projectLoad 366.297초, NUnit test-run duration 1.7671415초.
- PlayMode 전체 job 10분 2초. 디스크 정리 1분 22초, Unity runner step 8분 27초. 최초 Asset Pipeline Refresh 235.635초, 전체 projectLoad 242.021초, NUnit test-run duration 0.2235199초.
- 두 matrix job은 병렬이므로 벽시계 대기는 약 12분, job 시간 합계는 22분 3초. 실제 billed minutes/비용이라고 단정하지 않음.
- 테스트 본체 숫자는 17개/5개 실패가 있는 실행의 값. 경로 정상화 후 실제 테스트 시간이 달라질 수 있음.
- GameCI 공식 문서는 Library cache로 재임포트를 줄일 수 있음을 안내하며 test runner는 두 mode를 모두 지원함. https://game.ci/docs/github/test-runner/
- GitHub 공식 workflow 문서의 PR base branch filters 및 head_ref 조건, concurrency 확인. https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax
- GitHub billing 문서에서 cache는 artifact/Packages와 별도인 repository당 10GB allowance임을 확인. https://docs.github.com/en/billing/concepts/product-billing/github-actions

## 남은 위험과 다음 작업

- PR 전용화는 실행 횟수를 줄이며 단일 실행 시간은 직접 줄이지 않음.
- Library cache의 실제 CI 크기, cache hit 이후 시간, 두 mode를 한 job으로 실행할 때 벽시계 시간은 미측정. 개선 시간을 확정하거나 50% 단축 등을 보장하지 않음.
- 두 mode 단일 job화는 이미지 준비/임포트 중복 및 총 runner 시간을 줄일 후보이나 순차 실행으로 인한 벽시계 시간 tradeoff를 측정해야 함.
- Cache는 저장 공간을 사용하므로 한도를 올리지 않고 플랫폼/Unity 버전/패키지 기준으로 관리하고 실제 크기 확인 필요.
- 오래된 Assets/Multitask 테스트 참조 오류는 여전히 미수정. 캐시나 트리거 변경으로 해결되지 않음.
- 제안 설정 미적용. 기존 제한은 develop에만 반영되어 있으며 main 반영 상태는 이전 검증 이후 변경 확인하지 않음.

## Git

- develop, HEAD 1515961dd57891bd19b1db8629bb46e9841f8220.
- 새 조사 로그 1개만 untracked. 기존 파일 변경 없음. commit/push 없음.
