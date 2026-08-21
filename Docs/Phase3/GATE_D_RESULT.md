# Phase 3 Gate D 결과: 사용자 최신 빌드 교차 검증

- 수행일: 2026-08-13 KST
- 선행 승인: Gate A, Gate C, Gate D 승인
- 검증 대상: 사용자가 만든 최신 Windows 및 Web 빌드
- 상태: 부분 통과, Web 차단 이슈로 Gate E 보류
- 빌드 생성·덮어쓰기: 수행하지 않음

## 결론

Gate C의 핵심 수정인 SVG 정상 크기 표시와 일반 HUD의 `SEED` 제거는 Windows와 Web 양쪽에서 확인됐다. Windows 빌드는 한글을 포함한 메뉴·난이도·게임 준비 화면을 정상 표시했고, 관리 코드 예외 없이 종료됐다.

Web 빌드는 실행과 입력은 가능하지만 한글 글리프가 표시되지 않고, 남은 영문 조각과 인트로 제목이 겹친다. 따라서 현재 Web 빌드는 배포 승인 상태가 아니다. Gate D 전체 승인과 Gate E 진행은 Web 폰트·레이아웃 수정 후 재검증까지 보류한다.

## 검증한 빌드

### Windows

```text
C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows
└─ 2d_multitask_scratch.exe
```

- 생성 시각: 2026-08-13 11:45 KST
- 파일 수/크기: 191개, 150,359,779 bytes
- EXE SHA-256: `4E33A14C3EC94BF336FCDEF8E56429F865A2BF5FEF67261AA64713B15BF75D0B`
- Development Build가 아닌 Windows Build Profile

### Web

```text
C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_web_development
```

- 생성 시각: 2026-08-13 11:34 KST
- 파일 수/크기: 19개, 95,552,190 bytes
- WebGL Development Build
- 로컬 HTTP에서 `index.html`, `.data`, `.framework.js`, `.loader.js`, `.wasm` 모두 HTTP 200

사용자가 알려 준 폴더명과 실제 Web 출력 폴더명이 다르므로, 이번 검증 기록에는 실제 경로인 `_web_development`를 사용한다. 두 외부 빌드 폴더는 읽기·실행만 했고 파일을 만들거나 수정하지 않았다.

## 결과 행렬

| 항목 | Windows | Web | 판정 |
|---|---:|---:|---|
| 플레이어 기동 | 통과 | 통과 | 통과 |
| 대표 Sprite가 점이 아닌 정상 크기 | 통과 | 통과 | 통과 |
| 일반 HUD의 `SEED` 미노출 | 통과 | 통과 | 통과 |
| 한글 메뉴·안내 표시 | 통과 | 실패 | 차단 |
| 인트로·안내 레이아웃 | 통과 | 실패 | 차단 |
| 브라우저 `ShiftRight`로 인트로 진행 | 해당 없음 | 통과 | 통과 |
| Windows 실제 오른쪽 Shift | 자동입력 도구로 확정 불가 | 해당 없음 | 사용자 확인 필요 |
| 시작 시 관리 코드 예외 | 없음 | Playwright 오류 0 | 통과 |
| 그래픽·셰이더 경고 | D3D12 정보 큐 메시지 1건 | WebGL 경고 7건 및 셰이더 호환 로그 | 추적 필요 |
| 10분 실제 키보드 플레이 | 미수행 | 미수행 | 사용자 확인 필요 |

## Windows 관찰

- 인트로의 `MULTI`와 `TASK`가 서로 겹치지 않았다.
- 메인 메뉴의 `게임 시작`, `게임 도감`, `설정`이 정상 표시됐다.
- 난이도 화면의 한글과 수치가 정상 표시됐다.
- 첫 게임 준비 화면에서 클릭 버튼·세로 게이지, 격자 보드, 들어가기 플레이어·사다리, 균형 공·막대가 점이 아닌 의도된 크기로 보였다.
- 게임 HUD에 `SEED` 또는 `SEED 1203`이 보이지 않았다.
- 플레이어 로그에서 C# 예외, `NullReferenceException`, `MissingReferenceException`은 발견되지 않았다.
- 종료 로그에 `GarbageCollector disposing of ComputeBuffer`가 남았다. 즉시 크래시 원인은 아니지만 후속 정리 대상으로 기록한다.
- `d3d12: failed to query info queue interface`는 디버그 정보 큐 조회 메시지이며 게임 관리 코드 예외로 분류하지 않았다.

Computer Use가 전달한 `Shift_R`가 Unity Windows 플레이어에서 실제 오른쪽 Shift로 인식되지 않았다. 같은 입력을 반복하며 대기하지 않았고, 제품 입력 실패로 단정하지도 않았다. 실제 키보드 확인은 아래 사용자 체크리스트에 남긴다.

## Web 관찰

### 통과

- 로컬 서버에서 빌드가 정상 로드됐다.
- 브라우저 `ShiftRight` 입력으로 최초 인트로에서 메인 메뉴로 진행했다.
- 게임 준비 화면의 네 패널에서 Sprite가 정상 크기로 표시됐다.
- 일반 HUD에 `SEED`가 보이지 않았다.

### 차단 이슈

1. 한글 글리프가 대부분 사라진다.
2. 한글이 빠진 뒤 남은 영문과 기호가 서로 겹치거나 문맥을 잃는다.
3. 기본 960×600과 전체 화면에서 인트로의 `MULTI`/`TASK`가 겹친다.

직접 원인 후보는 `M3UiFactory.GetFont()`다. 현재 코드는 `Font.CreateDynamicFontFromOSFont()`로 `Malgun Gothic`, `Apple SD Gothic Neo`, `Arial`을 요청한다. Windows에서는 설치 폰트를 사용할 수 있지만 WebGL에는 같은 OS 폰트가 없고, fallback인 `LegacyRuntime.ttf`에도 한국어 글리프가 없다. 프로젝트에 한국어를 포함한 폰트 자산을 넣고 WebGL 빌드에 포함시키는 방식으로 수정해야 한다.

### 브라우저 로그

- Playwright 분류 오류: 0
- WebGL 경고: 7
  - `INVALID_ENUM: getInternalformatParameter` 6회
  - `INVALID_OPERATION: drawArrays: no buffer is bound to enabled attribute` 1회
- Unity 로그 레벨 메시지:
  - `Hidden/CoreSRP/CoreCopy` 셰이더 미지원
  - `Hidden/Universal/HDRDebugView` 셰이더 미지원
  - 로드 전 AudioClip 길이 조회 반복

로그가 화면 진행을 막지는 않았지만 깨끗한 배포 기준은 충족하지 않는다.

## 증거

- 브라우저 콘솔: `output/playwright/gate-d/.playwright-cli/console-2026-08-13T06-09-42-084Z.log`
- Web 인트로 960×600: `output/playwright/gate-d/.playwright-cli/page-2026-08-13T06-10-00-297Z.png`
- Web 인트로 전체 화면: `output/playwright/gate-d/.playwright-cli/page-2026-08-13T06-11-07-203Z.png`
- Web 메인 메뉴 한글 누락: `output/playwright/gate-d/.playwright-cli/page-2026-08-13T06-11-37-337Z.png`
- Web 난이도 화면 한글 누락: `output/playwright/gate-d/.playwright-cli/page-2026-08-13T06-12-07-696Z.png`
- Web 게임 준비 화면: `output/playwright/gate-d/.playwright-cli/page-2026-08-13T06-12-42-083Z.png`
- Windows 플레이어 로그: `output/playwright/gate-d/windows-player.log`

## Gate D 판정과 다음 게이트

- Gate C 핵심 수정의 양 플랫폼 회귀: 통과
- Windows 기동·대표 화면: 통과
- Web 배포 품질: 실패
- Windows 실제 키보드·장시간 감각 승인: 미완료
- 종합 Gate D: 부분 통과
- Gate E: 진행 보류

다음 코드 변경은 별도 승인 범위로 잡는다. 우선순위는 한국어 폰트 자산 내장, Web 인트로/안내 레이아웃 수정, WebGL 경고 분류 및 AudioClip 길이 조회 순서 정리다. 수정 뒤 동일한 두 플랫폼 빌드로 Gate D를 다시 닫는다.
