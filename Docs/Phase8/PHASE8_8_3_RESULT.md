# Phase 8.3 결과: Release WebGL과 캔버스 정책

- 완료일: 2026-08-25 KST
- 선행: 8.2 파스텔 테마 (사용자 "좋습니다"), Gate P8-A
- 다음: 8.4 itch zip·페이지 초안, WebGL 경고 분류

## 범위

- Release WebGL 빌드 프로필과 16:9 contain 레터박스 템플릿을 넣는다.
- 실제 브라우저에서 화면 제어가 없고, 시작·설정 변경·계정 코드 적용 뒤에도 캔버스 CSS 크기가 유지되는지 확인한다.
- 한글 TMP가 메뉴·설정에서 보이는지 회귀 확인한다.
- 브라우저 **오류**(uncaught exception)가 0인지 확인한다. 엔진 경고 분류는 8.4다.

itch zip과 사용자 배포 폴더는 이번 범위가 아니다.

## 한 일

- `Assets/WebGLTemplates/Multitask/` — 16:9 contain CSS, 레터박스 `#111`, `SetFullscreen` 없음, `favicon.ico`
- `Assets/Settings/Build Profiles/Web - Desktop - Release.asset` — Development 아님, `bundleVersion` `1.0.0`, 템플릿 `PROJECT:Multitask`, Decompression Fallback 켜짐, 기본 웹 해상도 1280 × 720, Threads 꺼짐 유지
- `Phase8ValidationRunner` — WebGL `?phase8-validation=1`에서 설정 오픈, 화면 제어 숨김, 한글, `CycleResolution` + 계정 코드 `ApplyFrom` 후 리포트
- `Tools/Validation/Invoke-Phase8Web.ps1` + `phase8-web-run.js` — 로컬 HTTP + Playwright. 뷰포트 1280 × 800에서 레터박스 촬영

임시 빌드: `ValidationArtifacts/Phase8/web` (Git 제외). 사용자 배포 폴더는 쓰지 않았다.

## 검증

Release 빌드 결과: `Succeeded`, 오류 0, 경고 3(에디터 CS0618 2건 + Pipeline RuntimePipelineManager 안내). 산출 `index.html`은 제품 버전 `1.0.0`, 캔버스 속성 1280 × 720, 16:9 contain CSS다.

Playwright 로컬 HTTP (`python -m http.server`):

| 검사 | 결과 |
|---|---|
| 로드 | 메인 메뉴가 보인다 |
| 화면 제어 | `창/전체 화면`, `해상도 변경` 없음. `ScreenControlsSupported == false` |
| 캔버스 CSS | 적용 전후 모두 1280 × 720 |
| 화면비 | 16:9 contain. 1280 × 800 창에서 상하 레터박스 |
| 한글 TMP | 메뉴·설정(`소리`, `설정`) 보임 |
| page error | 0 |

리포트 JSON: `passed: true`, `errors: []`, `fullscreenButtonActive: false`, `resolutionButtonActive: false`, `settingsKoreanVisible: true`.

증거:

- `Docs/Evidence/Phase8_2026-08-25/phase8-3-web-loaded.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-3-web-settings.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-3-web-validation.json`

설정 캡처에서 화면 묶음은 `고대비 꺼짐`만 있고, 동작 키는 기본값 Right Shift / Space다.

## 압축

Release 프로필의 `webGLCompressionFormat`은 Development와 같은 **2 (Disabled, 무압축)**이다. 기획 초안은 Gzip으로 적었으나 Unity enum은 Brotli=0, Gzip=1, Disabled=2다. 무압축은 itch 정적 호스팅에서 `Content-Encoding`이 없어도 열린다. Decompression Fallback은 켜 두었다.

## 완료 조건 대조

- [x] Release WebGL이 로컬 HTTP에서 로드된다
- [x] 설정 화면에 화면 제어 2개가 없다
- [x] 시작·설정 변경·계정 코드 로드 뒤 `canvas` CSS 크기가 같다
- [x] 한글 TMP가 메뉴·설정에서 보인다
- [x] 브라우저 콘솔 **오류** 0 (경고는 8.4)

## 경고 (8.4에서 분류)

플레이를 막지 않은 항목. 이번 슬라이스에서 코드를 고치지 않는다.

- `WebGL: INVALID_ENUM: getInternalformatParameter`
- URP `Hidden/CoreSRP/CoreCopy`, `Hidden/Universal/HDRDebugView` 미지원 로그
- TMP Distance Field fallback shader 안내
- `JS_FileSystem_Sync` deprecation
- `Trying to get length of sound which is not loaded yet`
