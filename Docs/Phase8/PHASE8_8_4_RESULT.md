# Phase 8.4 결과: itch 패키지와 경고 분류

- 완료일: 2026-08-26 KST
- 선행: 8.3 Release WebGL (`dd86e8d`)
- 다음: 8.5 고대비 캡처, 릴리스 노트, 사용자 승인

## 범위

- 8.3 Release 산출을 itch HTML5 zip으로 묶는다.
- 페이지 초안(제목 `Multitask`, 한국어 조작, 임베드 1280 × 720)을 적는다.
- 브라우저 콘솔 경고를 엔진/드라이버 vs 우리 코드로 분류한다. 코드를 고치지 않는다.
- 업로드는 사용자가 한다.

## zip

| 항목 | 값 |
|---|---|
| 경로 | `ValidationArtifacts/Phase8/multitask-1.0.0-webgl.zip` (Git 제외) |
| 크기 | 42,636,966 bytes (약 40.7 MB) |
| 출처 | `ValidationArtifacts/Phase8/web` (8.3 Release) |
| 재생성 | `Tools/Validation/New-Phase8ItchZip.ps1` |

zip 루트:

```text
index.html
favicon.ico
Build/web.data
Build/web.framework.js
Build/web.loader.js
Build/web.wasm
```

사용자 배포 폴더는 쓰지 않았다.

## 페이지 초안

`Docs/Phase8/ITCH_PAGE.md`

- Title `Multitask`
- Kind of project HTML
- Embed 1280 × 720, SharedArrayBuffer 끄기, itch Fullscreen 버튼 켜기
- 조작: WASD·방향키·동작 A/B 기본 Right Shift / Space
- iframe에서 Right Shift가 안 먹을 수 있음. 우회는 설정 리맵. SPEC §13에 같은 한 줄을 넣었다

## 경고 분류

근거: 8.3 Playwright 콘솔 (`Docs/Evidence/Phase8_2026-08-25/phase8-3-web-validation.json`)과 Release 빌드 경고 3건. **page error 0**. 플레이를 막는 항목은 없다.

### 브라우저 (플레이어)

| 메시지 | 출처 | 플레이 | 처리 |
|---|---|---|---|
| `WebGL: INVALID_ENUM: getInternalformatParameter` | Unity/URP가 WebGL에서 지원하지 않는 internalformat을 조회 | 경고만. 화면은 그려짐 | 알려진 문제. 코드 수정 없음 |
| `Hidden/CoreSRP/CoreCopy shader is not supported` | URP 카피/디버그 셰이더. WebGL GPU 피처 부족 | 메뉴·세션 렌더는 됨 | 알려진 문제 |
| `Hidden/Universal/HDRDebugView shader is not supported` | URP HDR 디버그 셰이더 | 디버그 뷰를 쓰지 않음 | 알려진 문제 |
| `Shader 'TextMeshPro/Distance Field': fallback shader 'TextMeshPro/Mobile/Distance Field' not found` | TMP 패키지 폴백 셰이더 누락 로그 | 주 셰이더로 한글이 그려짐 (8.3 통과) | 알려진 문제 |
| `JS_FileSystem_Sync() is deprecated` | Unity WebGL 파일시스템 API | 세이브·로드와 무관하게 안내만 | 알려진 문제 |
| `Trying to get length of sound which is not loaded yet` | Unity WebGL 오디오 비동기 디코드. 우리 코드는 `AudioClip.length`를 직접 읽지 않음 | 부팅 직후 로그. 이후 BGM·효과음 재생 | 알려진 문제 |

### 에디터 빌드 (플레이어 콘솔 아님)

| 메시지 | 출처 | 처리 |
|---|---|---|
| Pipeline: No RuntimePipelineManager components found | Unity MCP Pipeline 패키지. 플레이 씬에 런타임 컴포넌트 없음 | 플레이와 무관 |
| CS0618 `Key.IMESelected` | `ActionKeyMap.cs`, Input System obsolete API | 컴파일 경고. 8.4에서 고치지 않음 |
| CS0618 `TMP_Text.enableWordWrapping` | `M3UiFactory.cs` | 컴파일 경고. 8.4에서 고치지 않음 |

우리 게임 로직이 던진 예외나 누락 글리프 경고는 없었다.

## 완료 조건 대조

- [x] zip 경로와 임베드 설정이 8.4 결과 문서에 있다
- [x] 페이지 초안(제목, 조작, 임베드 1280 × 720)이 있다
- [x] 콘솔 경고를 엔진/드라이버 vs 우리 코드로 나눴다
- [ ] 업로드는 사용자가 한다
