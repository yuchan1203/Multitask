# 작업 내역서: 컴파일 경고 정리, 검증 코드 분리, 웹 빌드 씬 분리 확인

- 완료 시각: 2026-10-30 10:20:33 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: CI 통과 후 개선 작업 계속. 사용자 선택: 웹 빌드로 씬 분리 확인, 검증 코드 제품 분리, 인트로 화면 복구, 컴파일 경고 정리
- 상태: 완료 (인트로는 보류)

## 결정

- 인트로: 2026-08-23 사용자 요청으로 생략된 것임을 확인하고 다시 물었다. 사용자 답: 원본처럼 배경음악에 맞춘 게임 요소·화면 분할 연출이 있는 인트로를 구현해 첫 부팅 때 넣고 ESC로 건너뛰게 하고 싶으나, 추가 설명이 있으니 **보류**. 손대지 않았다.
- 검증 코드: 별도 어셈블리 `Multitask.Validation`, `defineConstraints: UNITY_EDITOR || MULTITASK_VALIDATION`. 제품 빌드에서 빠지고 에디터에서는 계속 컴파일돼 오류를 잡는다.
- `Key.IMESelected`는 Input System이 여전히 보고할 수 있어 동작 키 거부 목록에 남기고 그 줄만 경고를 끈다.

## 변경 내용

- 경고 4종 제거: `UiFactory` `enableWordWrapping` → `textWrappingMode`(2곳), `ActionKeyMap` `IMESelected` 국소 pragma, `ControlEditModeTests.TearDown` → `DestroyTrackedObjects`(InputTestFixture.TearDown 숨김 해소, 둘 다 실행).
- `Assets/02.Scripts/Runtime/Validation/Multitask.Validation.asmdef` 추가.
- `SmokeTestBuild`: 항상 `MULTITASK_VALIDATION` 추가. `ReleaseWebBuild`: `--with-validation` 인자일 때만 추가.
- `WebCanvasCheckRunner`: 씬 로드를 기다린 뒤 검사하고, Title→Setting→Title→Guide→Title→Game→Title 왕복과 단계별 로드 시간(`sceneSteps`, `slowestSceneSeconds`)을 보고. GameScene에서 세션 시작·미니게임 4개 생성, 복귀 후 메인 메뉴 표시도 확인.
- `web-canvas-check-run.js`: 보고 대기 45초 → 120초.
- PROJECT_STRUCTURE에 검증 어셈블리 설명.

## 검증

- Unity 6000.3.22f1 배치: EditMode 137/137, PlayMode 9/9, 프로젝트 C# 컴파일 경고 0.
- WebGL Release 빌드(`--with-validation`, 버전 1.2.0) 성공(빌드는 scratch 폴더, 저장소 밖).
- `Invoke-WebCanvasCheck.ps1`은 이 PC에서 실행 불가: PowerShell `python`이 Microsoft Store 별칭이라 서버가 안 뜨고(PATH 임시 조정으로 우회), Playwright가 `C:\Users\hwang\AppData\Local\Google\Chrome\Application\chrome.exe`를 요구하는데 없음. 다운로드는 하지 않았다.
- 대신 로컬 `python -m http.server` + 앱 내장 브라우저로 `?web-canvas-check=1` 열어 콘솔 보고 확인: `passed: true`, 화면 제어 버튼 숨김, 한글 표시, 1280×720, 씬 7단계 모두 성공(가장 느린 단계 0.21초), 콘솔 오류 0건. 1400×600 창에서 16:9 레터박스(좌우 검은 여백) 확인.

## 남은 위험과 다음 작업

- 인트로 연출: 사용자 추가 설명 후 진행.
- 웹 검사 스크립트를 이 PC에서 그대로 돌리려면 Chrome 설치 또는 `npx playwright install chrome`(사용자 판단), PowerShell Python 경로 정리가 필요하다.
- itch 실제 페이지에서는 확인하지 않았다.

## Git

- main에 커밋·푸시.
