# 작업 내역서: 다른 컴퓨터에서 Git 클론 후 Unity Hub로 이어 작업 가능 여부

- 완료 시각: 2026-08-25 12:34:12 KST
- 작업자: Cursor Grok 4.6
- 요청: 푸시한 저장소를 다른 컴퓨터 로컬 폴더로 복사해 Unity Hub로 열고 이어 작업한 뒤, 다시 이 노트북에서 작업할 수 있는지 확인
- 상태: 완료 (조사만, 코드 변경 없음)

## 결정

- 가능하다. 표준 Git + Unity Hub 워크플로다.
- 폴더 전체를 USB/압축으로 복사하기보다 `git clone`을 권한다. `Library`, `Temp`, `UserSettings`는 Git 제외이며 머신별로 재생성한다.
- 다른 PC에는 Unity `6000.3.15f1`, Git, Git LFS가 필요하다.
- Unity Hub는 `Assets`/`Packages`/`ProjectSettings`가 있는 저장소 루트를 연다.

## 변경 내용

- 문서만 추가: 이 작업 내역서

## 검증

- `git status`: `main`이 `origin/main`과 동기화, working tree clean, HEAD `7697d27`
- 원격: `https://github.com/yuchan1203/2d_multitask_scratch.git`
- Git LFS 추적 파일 128개
- 에디터 버전: `ProjectSettings/ProjectVersion.txt` → `6000.3.15f1`
- 진행 저장은 `PlayerPrefs` (`multitask.account.v1`)라 기기 간에 자동 공유되지 않음

## 남은 위험과 다음 작업

- 두 컴퓨터를 동시에 수정하면 충돌이 난다. 한쪽에 푸시한 뒤 다른 쪽에서 `git pull`한다.
- 첫 오픈은 에셋 임포트로 시간이 걸린다.
- GitHub 패키지 `com.nobi.roundedcorners`는 클론 시 네트워크가 필요하다.
- Cursor Unity MCP 설정(`.cursor/mcp.json`)은 Git 제외라 다른 PC에서 다시 잡아야 한다.

## Git

- 브랜치: `main` @ `7697d27` (origin과 동기화)
- 이 로그는 커밋하지 않음
