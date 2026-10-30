# 작업 내역서: Unity CI를 이 PC의 self-hosted runner로 전환

- 완료 시각: 2026-10-30 16:07:38 KST
- 작업자: Claude Code (claude-opus-5-5)
- 요청: GitHub Actions 테스트 시간 단축안 1(이 PC를 러너로) 적용, 다른 저장소에도 재사용할 수 있게 세팅
- 상태: 완료

## 결정

- 개인 계정 저장소는 계정 단위 러너가 없어 저장소마다 러너를 등록한다. 한 스크립트로 `-Repo`(또는 조직 `-Org`)만 바꿔 반복 등록.
- 러너는 Windows 서비스가 아니라 로그인 사용자로 실행(작업 스케줄러 `GitHub Actions Runners`, 로그인 시, 비밀번호 저장 없음). Unity Hub 라이선스·git 자격 증명·LFS를 그대로 쓰기 위해. 대신 로그인해 있어야 작업을 받는다.
- 루트 `C:\gha`(짧은 경로, Unity Library 260자 제한 회피). `actions/checkout`은 `clean: false`로 Library 유지.
- 공개 저장소는 남의 PR이 이 PC에서 실행될 수 있어 등록 스크립트가 기본 거부(`-AllowPublic`으로만 허용).
- 등록 토큰은 `gh api`로 받아 바로 `config.cmd`에 넘기고 출력·저장하지 않음. 러너 패키지는 공식 릴리스의 SHA-256으로 검증.
- 트리거는 기존처럼 수동(`workflow_dispatch`) 유지. 기존 호스티드 워크플로는 `Unity tests (GitHub-hosted)`로 남김(PC가 꺼져 있을 때 예비).

## 변경 내용

- `Tools/CI/SelfHostedRunner/Register-SelfHostedRunner.ps1`, `Start-Runners.ps1`, `Unregister-SelfHostedRunner.ps1`
- `Tools/CI/Invoke-UnityTests.ps1`: `ProjectVersion.txt`의 Unity(UNITY_EDITOR_ROOT → Hub 보조 경로 → Program Files) 찾기, EditMode·PlayMode 배치 실행, XML 파싱, 실패 주석·잡 요약, 실패 시 exit 1.
- `Tools/CI/README.md`: 구조와 다른 저장소 적용 방법.
- `.github/workflows/unity-tests.yml`: `runs-on: [self-hosted, Windows, unity]`. 기존 파일은 `unity-tests-hosted.yml`로 이름 변경.
- PC 설정(저장소 밖): `C:\gha\yuchan1203-2d_multitask_scratch`(러너 2.338.2), `C:\gha\Start-Runners.ps1`, 작업 스케줄러 `GitHub Actions Runners`. GitHub에 러너 `laptop-ebe9dqvl-yuchan1203-2d_multitask_scratch` 등록(online).

## 검증

- PowerShell 파서로 스크립트 4개 문법 오류 0.
- 실제 실행 `41017740579`(첫 실행, 새 체크아웃): 성공, 2분 32초. EditMode 144/144(107초, Library 처음 생성 포함), PlayMode 11/11(18초).
- 실제 실행 `41018044777`(두 번째): 성공, 전체 44초. EditMode 144/144(12초), PlayMode 11/11(18초).
- 비교: 호스티드 직전 실행 9분 11초~14분 4초.

## 남은 위험과 다음 작업

- PC가 꺼져 있거나 로그아웃 상태면 작업이 큐에서 대기(최대 24시간 뒤 실패). 그때는 호스티드 워크플로 사용.
- 사용자가 열어 둔 에디터와 같은 PC에서 Unity를 하나 더 띄우므로 실행 중 PC가 잠깐 바빠짐.
- 다른 저장소는 아직 등록하지 않음(README 절차대로 저장소마다 한 번 실행).

## Git

- `2aefab7 👷 ci: Unity 테스트를 이 PC의 self-hosted runner에서 실행` push 완료. 이 로그는 다음 커밋에 포함.
