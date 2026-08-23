# Phase 3 자동 검증 가이드

이 검증은 사람이 Windows 창을 직접 조작하지 않아도 Unity 테스트, Windows 플레이어, WebGL 브라우저를 순서대로 확인한다. 모든 임시 빌드와 로그는 Git에서 제외된 `ValidationArtifacts/Phase3/<시각>` 아래에 생성한다. 사용자의 `2d_multitask_scratch_windows` 및 Web 빌드 폴더를 덮어쓰지 않는다.

## 권장 명령

프로젝트 루트에서 실행한다.

```powershell
& .\Tools\Validation\Invoke-Phase3Gate.ps1 -BuildTemporaryPlayers -TimeoutSeconds 180
```

수행 항목은 다음과 같다.

1. Unity 컴파일
2. EditMode 테스트
3. PlayMode 테스트
4. 임시 Windows Development Build 생성 및 자체 검증
5. 임시 WebGL Development Build 생성
6. 로컬 HTTP 서버와 Playwright CLI로 `ShiftRight` 입력 및 자체 검증
7. JSON, XML, 로그, PNG, 종합 `report.md` 저장

## 빠른 사용법

코드 테스트만:

```powershell
& .\Tools\Validation\Invoke-Phase3Gate.ps1 -SkipWindows -SkipWeb -TimeoutSeconds 180
```

이미 존재하는 Windows 빌드만 검사:

```powershell
& .\Tools\Validation\Invoke-Phase3Gate.ps1 `
  -SkipUnityTests -SkipWeb `
  -WindowsBuild 'C:\빌드\2d_multitask_scratch.exe' `
  -TimeoutSeconds 120
```

이미 존재하는 Web 빌드만 검사:

```powershell
& .\Tools\Validation\Invoke-Phase3Gate.ps1 `
  -SkipUnityTests -SkipWindows `
  -WebBuild 'C:\빌드\web' `
  -TimeoutSeconds 180
```

## 자동 판정 범위

- `RIGHT SHIFT` / `SPACE` 입력 라우팅 및 금지 키(숫자 `0`, 왼쪽 Shift) 차단
- Web 브라우저의 실제 `ShiftRight` 키 이벤트로 인트로 진행
- 내장 BMJUA TMP 폰트, 정적 아틀라스, 셰이더, 한글 글리프
- 모든 런타임 TMP 텍스트의 폰트 연결 및 누락 글리프
- 일반 화면의 `SEED`와 `1203` 미노출
- 11개 미니게임 카탈로그 텍스트
- 게임 Sprite 개수와 최소 표시 크기
- 자동 4단계 세션의 성공 화면 도달
- Windows 단계별 PNG와 Web 브라우저 PNG

## 자동화가 대신하지 않는 것

릴리스 후보에서는 다음 두 항목만 사람이 한 번 확인한다.

- 실제 키보드의 RIGHT SHIFT 및 여러 키 동시 입력 롤오버
- 원본과 비교한 최종 플레이 감각과 시각 취향

자동 검증의 `PASS`는 위 두 사용자 승인까지 대신하지 않는다.

## 실패 시 먼저 볼 파일

- `report.md`: 전체 판정
- `editmode.xml`, `playmode.xml`: Unity 테스트 결과
- `windows/phase3-validation.json`: Windows 런타임 구조 판정
- `windows/*.png`: Windows 단계별 화면
- `web/web-phase3-validation.json`: Web 런타임 구조 판정
- `web/run-code.stdout.log`: 브라우저 콘솔과 자동 입력 결과
- `web/web-*.png`: Web 화면

