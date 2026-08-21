# 작업 내역서: Phase 3 Web 폰트와 자동 Gate 완성

- 완료 시각: 2026-08-13 17:21:41 KST
- 작업자: Codex
- 요청: 제공받은 한글 TMP 폰트를 적용하고, 수동 Windows 조작을 반복하지 않는 검증 체계를 만든 뒤 Phase 3 완료 여부 보고
- 상태: 기술 구현 및 자동 Gate 완료, 사용자 Gate E 승인 대기

## 결정

- 제공받은 `BMJUA_ttf SDF 2.asset`을 바이트 변경 없이 프로젝트의 정적 TMP 폰트로 내장한다.
- 폰트 머티리얼에 필요한 `TextMeshPro/Distance Field` 셰이더와 include 파일도 원본 프로젝트의 GUID 그대로 포함한다.
- 런타임 UI를 OS 동적 폰트가 아닌 내장 TMP 폰트로 통일한다.
- Windows/Web 검증 빌드는 사용자의 외부 빌드 폴더가 아니라 Git 제외 `ValidationArtifacts`에만 생성한다.
- 사람의 키 주입을 기다리지 않고 Unity Input Test, Windows 자체 검증, Web Playwright `ShiftRight`를 사용한다.
- 자동 PASS와 사용자의 실제 키보드·플레이 감각 승인을 구분한다.

## 변경 내용

- `Assets/Multitask/Resources/Fonts`: BMJUA TMP 폰트와 TMP Settings/줄바꿈 자원 추가
- `Assets/Multitask/TMPShaders`: TMP Distance Field 셰이더 의존성 추가
- `RuntimeFontProvider.cs`: 폰트 로딩, 글리프 검사, 표시 문자열 호환 변환 추가
- `M3UiFactory.cs`, `M3GameController.cs`, 각 미니게임 모듈: uGUI Text를 TMP로 전환하고 Seed 제품 HUD를 유지하지 않도록 검증
- 인트로 `MULTI`/`TASK`를 독립 TMP 요소로 분리
- `Phase3ValidationRunner.cs`: 단계 자동 진행, 폰트/셰이더/글리프/Seed/Sprite 검사, Windows PNG와 JSON 생성
- `Phase3ValidationBuild.cs`: 임시 Windows/WebGL Development Build 진입점 추가
- `InputRouterEditModeTests.cs` 및 기존 테스트: 실제 RightShift, 금지 입력, 정적 폰트와 셰이더 회귀 검사
- `Assets/InputSystem_Actions.inputactions`: 사용되지 않는 leftShift Sprint 바인딩 제거
- `Tools/Validation`: 단일 PowerShell Gate와 Web Playwright CLI 실행 코드 추가
- `Docs/Phase3`: 자동 Gate 가이드, 재검증 결과, 완료 판정, 사용자 인수인계 갱신
- `.gitignore`: `/ValidationArtifacts/` 제외

## 검증

- 제공 폰트 SHA-256 일치: `BFDE5D6CDC87DB798B01B78D91099625B6AB98DEEEC7FD9D53A384B39BECE321`
- Unity `6000.3.15f1` 컴파일: PASS
- EditMode: 20/20 PASS (`ValidationArtifacts/Phase3/20260813-171547/editmode.xml`)
- PlayMode: 4/4 PASS (`ValidationArtifacts/Phase3/20260813-171547/playmode.xml`)
- 단일 명령 임시 Windows 빌드: PASS (`ValidationArtifacts/Phase3/20260813-171752/windows-build.log`)
- Windows 자체 검증: PASS, TMP 61, Sprite 8, 최소 32×34px, 오류/경고 0
- 단일 명령 임시 WebGL 빌드: PASS (`ValidationArtifacts/Phase3/20260813-171752/web-build.log`)
- WebGL 자체 검증: PASS, TMP 61, Sprite 8, 최소 32×34px, 오류/경고 0
- Web 브라우저 실제 `ShiftRight`: 인트로에서 메뉴로 전환 PASS
- Windows/Web 최종 PNG: 한글 정상, 로고 분리, Seed 미노출, Sprite 정상 크기 확인
- 금지 런타임 입력 정적 검색: Space, 숫자 0, leftShift, anyKey 경로 0
- 최종 런타임 로그 검색: `NullReferenceException`, `MissingReferenceException`, 내부 오류 셰이더, TMP 누락 글리프 0
- `git diff --check`: 오류 없음. 줄바꿈 변환 예고 경고만 존재

초기 Windows 자체 검증은 구조상 PASS였지만 PNG에서 글자가 자홍색 블록으로 보여 폐기했다. 폰트가 참조하는 TMP 셰이더 누락이 원인이었으며, 셰이더 추가와 자동 셰이더 지원 검사를 반영한 뒤 최종 빌드로 다시 통과했다.

## 남은 위험과 다음 작업

- 실제 Windows 키보드에서 RIGHT SHIFT와 WASD/방향키 동시 입력 롤오버를 사용자가 한 번 확인해야 한다.
- 원본 대비 최종 플레이 감각과 시각은 약 10분 사용자 플레이로 승인해야 한다.
- 위 두 항목 전까지 Phase 3 전체 Gate E는 닫지 않는다.
- 커밋, 푸시, 외부 사용자 빌드 갱신은 수행하지 않았다.

## Git

- 브랜치: `main`
- 기준 HEAD: `bb93538`
- 커밋: 없음
- 기존 Phase 2/3 및 사용자 Build Profile/Package 변경을 보존했다.
- 사용자 외부 `2d_multitask_scratch_windows`, Web 빌드 폴더는 변경하지 않았다.
