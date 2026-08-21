# 작업 내역서: Phase 3 Gate D 사용자 빌드 검증

- 완료 시각: 2026-08-13 15:23:51 KST
- 작업자: Codex
- 요청: 사용자가 만든 최신 Windows/Web 빌드를 활용한 Gate D 검증
- 상태: 부분 통과, Web 차단 이슈 확인

## 수행 범위

- 외부 Windows 빌드 실행과 메뉴·난이도·첫 게임 준비 화면 확인
- 외부 Web Development 빌드를 로컬 HTTP로 실행하고 Chromium에서 확인
- SVG 정상 크기와 일반 HUD의 Seed 미노출을 두 플랫폼에서 비교
- Windows Player 로그와 Web 브라우저 콘솔 수집
- 코드 변경 없이 Web 한글 누락의 원인 경로 조사
- Gate D 결과와 사용자 인수인계 문서 갱신

두 빌드 폴더는 사용자가 만든 결과물로 취급해 덮어쓰기·재빌드·정리를 수행하지 않았다.

## 주요 결과

- Windows: 한글, Sprite 크기, Seed 미노출, 기동 및 종료 정상
- Web: Sprite 크기, Seed 미노출, 최초 `ShiftRight` 진행 정상
- Web 차단: 한글 글리프 누락과 인트로·안내 레이아웃 겹침
- Web 로그: Playwright 오류 0, WebGL 경고 7, 셰이더 미지원 및 AudioClip 길이 조회 로그
- Windows 로그: 관리 코드 예외 없음, 종료 시 ComputeBuffer 미해제 경고 1건
- Windows 실제 오른쪽 Shift: 자동입력 도구의 키 주입 한계로 미확정

## 원인 판단

`M3UiFactory.GetFont()`가 OS 설치 폰트를 동적으로 요청한다. Windows에서는 `Malgun Gothic`을 찾지만 WebGL에서는 OS 폰트가 없으며 `LegacyRuntime.ttf` fallback에도 한국어 글리프가 없다. 한국어 포함 폰트를 프로젝트 자산으로 내장해 런타임 UI가 플랫폼과 무관하게 같은 폰트를 쓰도록 바꾸는 것이 다음 수정의 핵심이다.

## 생성한 프로젝트 내 증거

- `Docs/Phase3/GATE_D_RESULT.md`
- `output/playwright/gate-d/.playwright-cli/*.png`
- `output/playwright/gate-d/.playwright-cli/console-*.log`
- `output/playwright/gate-d/windows-player.log`
- `output/playwright/gate-d/web-server.stderr.log`

## 미수행·보류

- 사용자 빌드 재생성 또는 변경
- Web 폰트·레이아웃 코드 수정
- Windows 실제 물리 키 롤오버 확인
- 세 해상도 전체와 11개 가족 전 상태 확인
- 10분 안정성 플레이
- 커밋, 푸시, Gate E 정리

## Git

- 브랜치: `main`
- 기준 HEAD: `bb93538`
- 기존 Phase 2/3 및 사용자의 Build Profile·Package 변경 보존
- 이번 작업의 쓰기 범위: Gate D 문서와 `output/playwright/gate-d` 증거
