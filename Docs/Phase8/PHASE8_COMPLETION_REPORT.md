# Phase 8 종료 보고: 웹 배포와 버전 1

- 착수: 2026-08-25 KST
- 종료: 2026-08-26 KST (사용자 "8.5 승인합니다")
- 상태: **완료**
- 표시 버전: `1.0.0`
- 다음: itch 업로드는 사용자. git 태그 `v1.0.0`은 요청 시

## 목표와 결과

목표는 itch.io에 WebGL 버전 1을 올리는 것이었다. 다섯 단계로 나눴고 모두 완료했다. Windows 패키징은 하지 않았다.

| 단계 | 한 줄 | 결과 |
|---|---|---|
| 8.1 | 범위·호스팅·캔버스·테마 규칙 확정 | `PHASE8_DETAILED_PLAN.md` |
| 8.2 | Jump/Balance 파스텔, EditMode 88/88 | `PHASE8_8_2_RESULT.md` |
| 8.3 | Release WebGL, 16:9 템플릿, 브라우저 확인 | `PHASE8_8_3_RESULT.md` |
| 8.4 | itch zip·페이지 초안, 경고 분류 | `PHASE8_8_4_RESULT.md` |
| 8.5 | 고대비 캡처, 릴리스 노트, 승인 | `PHASE8_8_5_RESULT.md` |

## 무엇이 달라졌나

### 슬롯 테마

Jump idle은 `#EBF2C7`(hue ≈ 70°), Balance idle은 `#C4F5EB`(hue ≈ 168°)다. 피격 빨강 대역(350°~12°)과 겹치지 않고, 채도는 0.10을 넘는다. SPEC §15.

### 웹 캔버스

커스텀 템플릿 `Assets/WebGLTemplates/Multitask/`가 16:9 contain 레터박스(#111)를 한다. 웹에서 `Screen.SetResolution`과 `SetFullscreen`을 부르지 않는다. 설정에서 창/해상도 버튼을 숨긴다. SPEC §14·§16.

Release 프로필 버전은 `1.0.0`이다. Threads는 꺼 두어 SharedArrayBuffer가 필요 없다. 압축은 Development와 같은 무압축이고, Decompression Fallback은 켜 있다.

### itch 패키지

`ValidationArtifacts/Phase8/multitask-1.0.0-webgl.zip` (약 40.7 MB, zip 루트에 `index.html`). 페이지 초안은 `ITCH_PAGE.md`. 업로드는 사용자가 한다.

## 검증

| 항목 | 결과 |
|---|---|
| EditMode | 88/88 |
| WebGL 로드 | 로컬 HTTP + Playwright 통과 |
| 웹 화면 제어 | 숨김. `ScreenControlsSupported == false` |
| 캔버스 CSS | 적용 전후 1280 × 720 |
| 한글 TMP | 메뉴·설정 보임 |
| page error | 0 |
| 고대비 | on/off 캡처. 알고리즘 변경 없음 |

증거: `Docs/Evidence/Phase8_2026-08-25/`.

## 게이트

| 게이트 | 의미 | 결과 |
|---|---|---|
| Gate P8-A | 기획 인정 (8.1) | 통과 (2026-08-25) |
| Gate P8-B | 테마 88/88 + 실제 WebGL (8.2~8.3) | 통과 (2026-08-25) |
| Gate P8-C | itch 패키지 + 버전 1 승인 (8.4~8.5) | 통과 (2026-08-26) |

## 알려진 문제 (이후 검토)

- 고대비가 강조 버튼을 밝게 만들어 기본 버튼과 구분이 줄어든다
- WebGL `INVALID_ENUM` 및 URP/TMP/오디오 엔진 로그. 플레이를 막지 않음
- itch iframe에서 오른쪽 Shift가 안 먹을 수 있음. 우회는 동작 키 리맵
- Windows Release 패키징은 하지 않음
- Development 웹 프로필 버전은 `0.4.0`으로 남겨 로컬 디버그와 구분한다

## 산출물

- `Assets/WebGLTemplates/Multitask/`
- `Assets/Settings/Build Profiles/Web - Desktop - Release.asset`
- `Assets/Multitask/Runtime/Validation/Phase8ValidationRunner.cs`
- `Assets/Multitask/Editor/Phase8ValidationBuild.cs`
- `Tools/Validation/Invoke-Phase8Web.ps1`, `phase8-web-run.js`, `New-Phase8ItchZip.ps1`
- `Docs/GAME_DESIGN_SPEC.md` §15·§16, §13 itch iframe 한 줄
- `Docs/Phase8/RELEASE_NOTES.md`, `ITCH_PAGE.md`

## 이후 인계

Phase 8은 Windows 빌드와 고대비 수정을 하지 않는다.

- itch 업로드와 Public 전환은 사용자
- git 태그 `v1.0.0`은 요청 시
- 고대비 가독성을 손보려면 `CaptureAndApplyVisualSettings` 또는 강조 버튼 예외
- WebGL 경고를 엔진 업그레이드로 줄일지
- Unity `productName`을 공개 이름 `Multitask`에 맞출지
