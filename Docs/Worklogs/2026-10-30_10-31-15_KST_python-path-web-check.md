# 작업 내역서: PowerShell python 실행 문제 해결과 웹 검사 재실행

- 완료 시각: 2026-10-30 10:31:15 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: 로컬/CI 테스트 차이 설명, TMP 기능 폐기 의미 설명, Chrome 설치 완료 알림, PowerShell에서 파이썬이 실행되지 않는 원인 파악·해결
- 상태: 완료

## 결정

- 원인: Python install manager가 26.3.2 → 26.4로 업데이트되면서 `...\Microsoft\WindowsApps`의 앱 실행 별칭 중 `py.exe`만 새 패키지 폴더(2642400)를 가리키고, `python.exe`·`python3.exe`는 지워진 옛 폴더(2632400)를 가리켜 "지정된 경로를 찾을 수 없습니다"로 실패. 사용자 PATH에서 WindowsApps가 `Python\bin`보다 앞이라 PowerShell은 고장 난 별칭을 먼저 집었다. Git Bash는 `Python\bin`의 실제 `python.exe`를 먼저 찾아 정상.
- 해결 1(사용자 환경, 요청에 따라): 사용자 PATH(`HKCU\Environment\Path`, ExpandString 유지)에서 `C:\Users\hwang\AppData\Local\Python\bin`을 WindowsApps 앞으로 옮김. 항목 집합은 그대로(순서만 변경). 변경 전 값은 scratchpad `user-path-backup.txt`에 백업. WM_SETTINGCHANGE 브로드캐스트로 새 창부터 적용.
- 해결 2(저장소): 검증 스크립트가 WindowsApps 별칭을 건너뛰고 실제 python.exe(없으면 `py`가 알려 주는 sys.executable)를 쓰도록 `Tools/Validation/Resolve-Python.ps1` 추가. 다른 PC에서도 같은 문제를 피한다.
- 별칭 파일 삭제나 Windows 설정 변경은 하지 않았다. 고장 난 별칭 자체는 Windows 설정 > 앱 > 고급 앱 설정 > 앱 실행 별칭에서 python.exe/python3.exe를 껐다 켜면 갱신된다(사용자 선택).

## 변경 내용

- `Tools/Validation/Resolve-Python.ps1` 추가, `Invoke-WebCanvasCheck.ps1`·`Invoke-GameplaySmokeTest.ps1`이 사용.
- 사용자 PATH 순서 변경(저장소 밖).

## 검증

- 새 PATH 기준: `Get-Command python` → `...\Python\bin\python.exe`, `python --version` 3.14.7, `Start-Process python` 종료 코드 0.
- Chrome: `C:\Program Files\Google\Chrome\Application\chrome.exe` 설치 확인.
- `Invoke-WebCanvasCheck.ps1`(원래 경로, Playwright + Chrome)로 WebGL 빌드 검사 통과: passed true, 1280×720 전후 동일, 씬 왕복 7단계 최대 0.07초, errors 없음. 콘솔은 Phase 8 알려진 문제(INVALID_ENUM, URP 셰이더 미지원, TMP 폴백, 사운드 길이, JS_FileSystem_Sync)뿐.
- 옛 PATH(WindowsApps 우선) 셸에서도 `Resolve-Python`이 실제 python.exe를 찾아 스크립트 통과.

## 남은 위험과 다음 작업

- 이미 열려 있던 터미널·에디터는 옛 PATH를 갖고 있어 다시 열어야 적용된다.
- 직전 커밋 `01fc2c7`의 CI(40985318393)는 작성 시점에 실행 중.

## Git

- main에 커밋·푸시.
