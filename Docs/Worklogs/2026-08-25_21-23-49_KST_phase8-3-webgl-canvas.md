# 작업 내역서: Phase 8.3 Release WebGL과 캔버스 정책

- 완료 시각: 2026-08-25 21:23:49 KST
- 작업자: Cursor Grok 4.6
- 요청: 8.2를 커밋한 뒤 8.3(Release WebGL, 16:9 템플릿, 실제 브라우저에서 화면 제어·캔버스 확인)을 진행한다
- 상태: 완료

## 결정

- 8.2는 이미 `0afa878`로 커밋돼 있었다. 이번 슬라이스는 8.3만 구현·검증했다. 8.3 커밋은 요청이 없어 만들지 않았다.
- itch 임베드 1280 × 720, 16:9 contain 레터박스, 게임이 캔버스 크기를 바꾸지 않음. 템플릿은 `unityInstance.SetFullscreen`을 부르지 않는다.
- 임시 빌드는 `ValidationArtifacts/Phase8/web`만 쓴다. 사용자 배포 폴더는 손대지 않는다.
- `webGLCompressionFormat`은 Development와 같은 Disabled(무압축)를 유지한다. 기획 초안의 Gzip(0)은 Unity enum(Brotli=0)과 달랐다. Decompression Fallback은 켠다.
- 브라우저 오류(uncaught)만 8.3에서 막는다. `INVALID_ENUM` 등 경고는 8.4에서 분류한다.

## 변경 내용

신규

- `Assets/WebGLTemplates/Multitask/` — `index.html`, `thumbnail.png`, `favicon.ico`
- `Assets/Settings/Build Profiles/Web - Desktop - Release.asset`
- `Assets/Multitask/Runtime/Validation/Phase8ValidationRunner.cs`
- `Assets/Multitask/Editor/Phase8ValidationBuild.cs`
- `Tools/Validation/Invoke-Phase8Web.ps1`, `Tools/Validation/phase8-web-run.js`
- `Docs/Phase8/PHASE8_8_3_RESULT.md`
- `Docs/Evidence/Phase8_2026-08-25/phase8-3-web-loaded.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-3-web-settings.png`
- `Docs/Evidence/Phase8_2026-08-25/phase8-3-web-validation.json`

수정

- `Docs/GAME_DESIGN_SPEC.md` — §16 웹 배포와 캔버스
- `Docs/Phase8/README.md`, `PHASE8_DETAILED_PLAN.md`, `PHASE8_8_2_RESULT.md`
- `Docs/Evidence/Phase8_2026-08-25/VERIFICATION.md`

WebGL 빌드 중 Unity가 `Catalog.asset`을 유니코드 이스케이프·문구 변경으로 다시 썼다. 8.3 범위가 아니라 `git checkout`으로 되돌렸다. `Docs/Phase4/Evidence/4_3/slot-bias-report.md`는 기존 워킹트리 잔여물이라 만지지 않았다.

## 검증

- Unity MCP `build` `Web - Desktop - Release` / WebGL → `Succeeded`, 오류 0, 경고 3(CS0618 2건, Pipeline RuntimePipelineManager 안내)
- 산출 `index.html`: `productVersion` `1.0.0`, 캔버스 1280 × 720, 16:9 contain CSS, `SetFullscreen` 없음
- `Invoke-Phase8Web.ps1`: Playwright 뷰포트 1280 × 800. 리포트 `passed: true`. 캔버스 CSS 전후 1280 × 720. 화면 제어 버튼 없음. 한글 TMP 보임. page error 0
- 설정 캡처: 화면 묶음은 `고대비 꺼짐`만. 동작 키 기본값 Right Shift / Space

## 남은 위험과 다음 작업

- 브라우저 경고(`INVALID_ENUM`, URP debug 셰이더, TMP fallback, `JS_FileSystem_Sync`, 사운드 길이 로그)는 플레이를 막지 않는다. 8.4에서 분류한다.
- 무압축 wasm+data 합계 약 73MB. Gzip으로 줄일지는 8.4 패키징 때 검토할 수 있다. Fallback은 이미 켜져 있다.
- itch zip·페이지 초안·업로드는 8.4. 업로드는 사용자.
- Gate P8-B는 8.2 색 인정 + 이번 WebGL 확인으로 통과로 기록했다. Gate P8-C는 8.4~8.5.

## Git

8.2 커밋: `0afa878` `feat: Jump/Balance 파스텔을 고치고 Phase 8을 시작한다`

8.3은 커밋하지 않았다.

```text
 M Docs/Evidence/Phase8_2026-08-25/VERIFICATION.md
 M Docs/GAME_DESIGN_SPEC.md
 M Docs/Phase4/Evidence/4_3/slot-bias-report.md
 M Docs/Phase8/PHASE8_8_2_RESULT.md
 M Docs/Phase8/PHASE8_DETAILED_PLAN.md
 M Docs/Phase8/README.md
?? Assets/Multitask/Editor/Phase8ValidationBuild.cs
?? Assets/Multitask/Runtime/Validation/Phase8ValidationRunner.cs
?? Assets/Settings/Build Profiles/Web - Desktop - Release.asset
?? Assets/WebGLTemplates/
?? Docs/Evidence/Phase8_2026-08-25/phase8-3-web-*
?? Docs/Phase8/PHASE8_8_3_RESULT.md
?? Tools/Validation/Invoke-Phase8Web.ps1
?? Tools/Validation/phase8-web-run.js
```
