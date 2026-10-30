# CI: 이 PC를 GitHub Actions 러너로 쓰기

GitHub 서버(호스티드)에서 Unity 테스트를 돌리면 매번 Unity 이미지 받기(약 2분), 라이선스 활성화(약 1분), 에셋 가져오기 때문에 9~14분이 걸리고 사용 시간이 과금된다. 이 PC를 **self-hosted runner**로 등록하면 Unity가 이미 설치·인증돼 있고 Library가 남아 있어 몇 분 안에 끝나며 과금되지 않는다.

| 파일 | 쓰임 |
|---|---|
| `SelfHostedRunner/Register-SelfHostedRunner.ps1` | 저장소(또는 조직) 하나에 이 PC를 러너로 등록하고, 로그인 때 모든 러너를 켜는 작업을 만든다 |
| `SelfHostedRunner/Start-Runners.ps1` | `C:\gha` 아래 등록된 러너 중 꺼진 것을 숨은 창으로 켠다(로그인 작업이 실행, 손으로 실행해도 됨) |
| `SelfHostedRunner/Unregister-SelfHostedRunner.ps1` | 러너 등록 해제와 폴더 삭제 |
| `Invoke-UnityTests.ps1` | `ProjectVersion.txt`의 Unity로 EditMode·PlayMode를 배치 모드 실행, 결과 XML·로그·요약, 실패 시 종료 코드 1 |

## 구조

- 러너는 `C:\gha\<owner>-<repo>`에 저장소마다 하나씩 있다. 개인 계정 저장소는 러너를 계정 전체가 아니라 저장소마다 등록해야 하기 때문이다(조직은 `-Org`로 하나를 공유할 수 있다). 루트를 짧게 둔 것은 Unity Library 경로가 Windows 260자 제한을 넘지 않게 하기 위해서다.
- 작업 공간은 `C:\gha\<폴더>\_w\<repo>\<repo>`이고, 워크플로의 `actions/checkout`이 `clean: false`라 Unity `Library`가 실행 사이에 남는다.
- 러너는 Windows 서비스가 아니라 **로그인한 사용자로** 돈다(작업 스케줄러 `GitHub Actions Runners`, 로그인 시 실행, 비밀번호 저장 없음). 그래야 Unity Hub 라이선스, git 자격 증명, LFS를 그대로 쓴다. 대신 이 PC에 로그인해 있어야 작업을 받는다. 꺼져 있으면 작업은 큐에서 기다린다.
- 열려 있는 Unity 에디터와 충돌하지 않는다. 러너는 저장소를 따로 체크아웃한 복사본을 쓴다.

## 다른 저장소에 붙이기

1. 등록(관리자 권한 있는 저장소, `gh auth login` 상태)

```powershell
pwsh -File C:\Unity\2d_multitask_scratch\Tools\CI\SelfHostedRunner\Register-SelfHostedRunner.ps1 -Repo yuchan1203/<repo> -Labels unity -StartNow
```

   - Unity가 아닌 저장소는 `-Labels`를 빼거나 `node`, `dotnet`처럼 그 저장소에 맞는 이름을 붙인다.
2. 워크플로의 `runs-on`을 `[self-hosted, Windows, unity]`(붙인 라벨)로 바꾼다.
3. Unity 저장소면 `Invoke-UnityTests.ps1`을 그 저장소의 `Tools/CI/`로 복사하고, 이 저장소의 `.github/workflows/unity-tests.yml`을 그대로 쓴다. 스크립트는 `ProjectVersion.txt`만 읽으므로 고칠 것이 없다. 그 버전의 Unity가 Unity Hub로 설치돼 있어야 한다.

## 관리

```powershell
gh api repos/<owner>/<repo>/actions/runners --jq '.runners[] | "\(.name) \(.status)"'
pwsh -File C:\gha\Start-Runners.ps1
pwsh -File C:\Unity\2d_multitask_scratch\Tools\CI\SelfHostedRunner\Unregister-SelfHostedRunner.ps1 -Repo <owner>/<repo>
```

- 러너 로그: `C:\gha\<폴더>\_diag`.
- 러너 프로그램은 GitHub가 새 버전을 내면 스스로 업데이트한다.
- 비공개 저장소에만 쓴다. 공개 저장소에 self-hosted runner를 붙이면 남이 보낸 PR 코드가 이 PC에서 실행될 수 있다.
