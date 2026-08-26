# Phase 8 상세 기획서

- 문서 ID: Phase 8.1 산출물
- 작성일: 2026-08-25 KST
- 상태: **완료 (8.5 승인 2026-08-26). Gate P8-A·P8-B·P8-C 통과**
- 선행: Phase 7 종료(7.5 승인, 2026-08-25). 인계는 `Docs/Phase7/PHASE7_COMPLETION_REPORT.md`의 `Phase 8 인계`
- 제품 기준: `Docs/GAME_DESIGN_SPEC.md` (구현 슬라이스에서 본 문서의 확정 규칙을 반영)
- 실행 씬: `Assets/Multitask/Scenes/Main.unity`
- Unity: `6000.3.15f1`

---

## 1. 사용자 확정 결정

1. 이번 작업 묶음을 **Phase 8**로 부른다. 목표는 **웹 배포와 버전 1 릴리스**다.
2. **8.1 = 기획**, **8.2 이후 = 개발·검증** 패키지다.
3. 플랫폼은 **WebGL만**이다. Windows 패키징은 버전 1에 넣지 않는다.
4. 호스트는 **itch.io**다. 임베드 크기는 **1280 × 720**, 화면비는 **16:9 레터박스**(비율을 늘리지 않음, contain 스케일).
5. 버전 1을 막는 제품 작업은 **Jump / Balance 파스텔 재색**과 **EditMode 88/88**이다.
6. 고대비는 **캡처로 확인만** 한다. WebGL `INVALID_ENUM` 등 엔진 경고는 **분류만** 한다. 둘 다 이번 페이즈에서 코드를 고치지 않는다.
7. 커밋·푸시·itch 업로드·git 태그 `v1.0.0`은 **사용자 요청 시에만** 한다.

### 용어

| 표현 | Phase 8에서의 의미 |
|---|---|
| 버전 1 | itch.io에 올리는 첫 WebGL 공개본. 표시 버전 문자열은 `1.0.0` |
| 레터박스 | 창이 16:9가 아닐 때 남는 영역을 단색으로 채우고, 게임 화면은 비율을 유지한 채 contain으로 맞춘다 |
| 임베드 | itch.io 페이지에 넣는 iframe 크기. 이번 값은 1280 × 720 |
| Release 빌드 | Development가 아닌 WebGL 플레이어. 프로파일러 연결·개발 콘솔을 끈다 |
| 슬롯 테마 | 미니게임 가족 idle 배경 채움. `MinigameThemePalette.asset`의 11색 |
| 피격 빨강 대역 | 피격 플래시가 쓰는 색상 구간 350°~12°. idle 테마 hue는 이 안에 들어가지 않는다 |
| 화면 제어 | `창 / 전체 화면` 토글과 `해상도 변경` 순환 버튼 두 개 (Phase 7 용어 유지) |
| 사용자 배포 폴더 | `C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_web`. 에이전트가 덮어쓰지 않는다 |

### Phase 7 인계를 어떻게 나눴는가

`PHASE7_COMPLETION_REPORT.md`의 인계 7항목을 아래처럼 나눈다.

| 인계 | Phase 8에서의 처리 |
|---|---|
| 1. WebGL 빌드에서 화면 제어 숨김·캔버스 크기 유지 | **한다.** 8.3에서 실제 브라우저로 확인 |
| 2. 파스텔 팔레트 테마 색 임계값 | **한다.** 8.2에서 Jump/Balance 재색 + 채도 하한 재설정 |
| 3. 고대비와 새 배색의 대비 | **확인만.** 8.5에서 캡처. 알고리즘은 고치지 않음 |
| 4. 로컬 세이브 `NUMPAD 0` / `E` | **제품 결함 아님.** 증거 촬영 전에 동작 키를 기본값으로 되돌림 |
| 5. 웹 빌드 경고 (`INVALID_ENUM` 등) | **분류만.** 8.4. 플레이를 막지 않으면 릴리스 노트의 알려진 문제 |
| 6. 배포 대상 호스팅과 캔버스 크기 정책 | **한다.** itch.io, 1280 × 720, 16:9 레터박스 |
| 7. 버전 1 릴리스 노트와 태그 | **한다.** 8.5. 태그는 사용자 요청 시 |

Phase 3 Gate D를 막았던 웹 한글 폰트 문제는 재검증에서 해결됐다. 새 장애물이 아니다. 8.3에서 회귀만 본다.

---

## 2. 현재 기준선(기획 시점)

### 이미 갖춘 것

- 설정 화면이 카드 + 4섹션이고, 웹에서는 화면 제어를 숨기며 `Apply()`가 `Screen.SetResolution`을 호출하지 않는다 (`GameSettingsService.ScreenControlsSupported`)
- BMJUA 정적 TMP 폰트와 셰이더가 내장돼 있다. Phase 3 Gate D 재검증에서 Windows·WebGL 한글이 통과했다
- 난이도 순차 해금, 계정 코드, 동작 키 리맵 2개가 동작한다 (Phase 6)
- 입력 30변형, 11가족 (Phase 4 이후 Space 대역 분리)
- Web 빌드 프로필은 **Development 하나**만 있다: `Assets/Settings/Build Profiles/Web - Desktop - Development.asset`
- WebGL 템플릿은 Unity Default (`webGLTemplate: APPLICATION:Default`)
- `webGLThreadsSupport: 0` — SharedArrayBuffer / COOP·COEP가 필요 없다
- `webGLDecompressionFallback: 0` — itch 정적 호스팅에서 Gzip `Content-Encoding`이 없으면 로드가 실패할 수 있다
- `webGLCompressionFormat: 0` (Gzip)
- `ProjectSettings`의 `bundleVersion`은 `1.0`, Development 프로필은 `0.4.0`로 어긋나 있다
- EditMode **87/88**. 남은 1건은 `MinigameThemeColors_SpreadHuesAwayFromDamageRed`

### Phase 8이 닫아야 할 것

- 파스텔 슬롯 색 계약. Jump는 무채색(sat 0.000, hue 0)이고, Balance는 hue 359°가 피격 빨강 대역과 겹친다. 채도 하한 0.22는 어두운 고채도 슬롯을 전제로 쓰여 파스텔과 맞지 않는다 (Dodge sat ≈ 0.132, GridDodge sat ≈ 0.118)
- Release WebGL 프로필과 16:9 레터박스 템플릿
- 실제 브라우저에서 Phase 7.3 규칙 확인 (에디터에서는 `ScreenControlsSupported`가 항상 `true`)
- itch 업로드용 zip과 페이지 초안
- 버전 문자열 `1.0.0` 통일과 릴리스 노트

### 테마 테스트가 실패하는 이유

`MinigameThemeColors_SpreadHuesAwayFromDamageRed`는 세 가지를 단언한다.

1. idle hue가 350°~12°에 있지 않다
2. 채도가 0.22를 초과한다
3. 가족 사이 hue 간격이 12°를 초과한다

7.5에서 사용자가 파스텔 팔레트를 디스크에 저장했다. 2번은 어두운 고채도 슬롯을 전제로 한 임계값이라 거의 모든 슬롯이 걸린다. 1번과 Jump의 무채색은 **실제 색 문제**다.

```text
Dodge   sat ≈ 0.132  (임계값 0.22)
Jump    sat = 0.000  hue = 0      ← 완전 무채색
Balance hue = 359                 ← 피격 빨강 대역(350~12)
```

8.2는 Jump와 Balance를 다시 칠하고, 채도 하한만 파스텔에 맞게 낮춘다. 빨강 대역 금지와 12° 간격은 유지한다.

### 웹에서 화면 제어 확인이 아직 안 된 이유

`ScreenControlsSupported`는 `Application.platform != RuntimePlatform.WebGLPlayer`다. 에디터와 배치 모드에서는 항상 데스크톱 분기다. 7.3은 팩토리 플래그를 잠시 꺼서 레이아웃을 촬영했고, `Apply()` 가드는 코드 경로로만 보장했다. 실제 플레이어에서 버튼이 안 보이고 캔버스 CSS 크기가 안 바뀌는지는 8.3 빌드에서만 확정된다.

---

## 3. 목표와 비목표

### 목표

1. Jump idle이 테마로 읽히는 색을 갖고, Balance idle이 피격 플래시 빨강과 겹치지 않는다.
2. 테마 테스트가 파스텔과 맞고 EditMode가 **88/88**이다.
3. Release WebGL이 브라우저에서 로드되고, 설정에 `창 / 전체 화면`과 `해상도 변경`이 없으며, 시작·설정 변경·계정 코드 로드 어느 경로도 캔버스 CSS 크기를 바꾸지 않는다.
4. itch 임베드가 1280 × 720이고, 창이 달라도 16:9 contain 레터박스가 유지된다.
5. 릴리스 노트와 버전 `1.0.0`이 있다. 8.5에서 사용자가 Phase 8을 승인한다.

### 비목표

- Windows / macOS / 모바일 스토어 패키징
- 고대비 알고리즘 변경 (`CaptureAndApplyVisualSettings` 수정)
- WebGL 경고를 코드로 제거
- 계정 코드 스키마, 키 리맵 허용 목록, 새 미니게임, 난이도 수치 재설계
- Prefab 전환, UI Toolkit 도입
- 사용자 배포 폴더(`02. Unity_Build_Profiles\2d_multitask_scratch_web`)를 쓰거나 정리
- 에이전트가 itch 계정에 로그인하거나 업로드를 대신 수행 (zip과 페이지 문구만 준비. `butler`는 사용자가 요청할 때만)

---

## 성공 정의(완료 체크리스트)

Phase 8은 아래가 **모두** 충족되면 종료한다.

- [x] Jump idle이 무채색이 아니다. Balance idle hue가 350°~12° 밖이다.
- [x] EditMode 전체 88건 통과.
- [x] Release WebGL 프로필이 있고, 커스텀 템플릿이 16:9 contain 레터박스를 한다.
- [x] 실제 웹 플레이어에서 `창 / 전체 화면`과 `해상도 변경`이 보이지 않는다.
- [x] 실제 웹 플레이어에서 시작·설정 변경·계정 코드 로드 뒤에도 캔버스 CSS 크기가 유지된다.
- [x] itch 업로드용 zip과 페이지 초안(제목, 조작, 임베드 1280 × 720)이 있다.
- [x] 고대비 on/off 캡처와 WebGL 경고 분류가 릴리스 노트에 있다.
- [x] 버전 문자열이 `1.0.0`으로 통일돼 있다.
- [x] 사용자 8.5 승인.

---

## 4. 제품 규칙 초안 (8.2부터 `GAME_DESIGN_SPEC`에 병합)

### 4.1 슬롯 테마 (파스텔)

11가족 idle 채움은 밝은 저채도여도 된다. 어두운 고채도 슬롯을 전제로 한 채도 하한 0.22는 쓰지 않는다.

금지 두 가지:

1. idle hue가 피격 플래시 빨강 대역 **350°~12°**에 들어가지 않는다. 피격이 테마처럼 보이면 안 된다.
2. idle이 무채색이면 가족 테마로 읽히지 않는다. 채도 하한은 파스텔 기준으로 **약 0.10**이다 (현재 GridDodge sat ≈ 0.118이 하한 근처).

가족 사이 hue 간격은 **12° 초과**를 유지한다.

#### 8.2 확정 HEX

구현 때 HSV를 다시 계산했다. 초안 `#C4EBF5`는 Click과 4°라 쓰지 않는다.

| 가족 | 저장값 | HSV |
|---|---|---|
| Jump | `#EBF2C7` | hue 69.8°, sat 0.178 |
| Balance | `#C4F5EB` | hue 167.8°, sat 0.200 |

나머지 9색은 7.5에서 확정한 파스텔을 유지한다.

### 4.2 웹 캔버스와 배포

게임이 브라우저 캔버스 엘리먼트 크기를 바꾸지 않는다. Phase 7 §14 플랫폼 규칙을 유지한다. 페이지와 임베드가 크기를 책임진다.

| 항목 | 값 |
|---|---|
| 호스트 | itch.io |
| 임베드 | 1280 × 720 |
| 화면비 | 16:9 contain. 창이 다르면 레터박스. 늘리지 않음 |
| 전체 화면 | 브라우저·itch 기능. 게임이 `Screen.SetResolution`을 호출하지 않음 |
| 빌드 종류 | WebGL Release (Development 아님) |
| 표시 이름 | itch 페이지 제목 `Multitask`. Unity `productName` `2d_multitask_scratch`는 빌드 경로 안정성을 위해 유지 |
| 버전 | `1.0.0` |

커스텀 WebGL 템플릿이 레터박스를 담당한다. Unity Default 템플릿은 캔버스를 창에 늘리므로 쓰지 않는다.

### 4.3 고대비 (관찰)

`CaptureAndApplyVisualSettings`는 고대비가 켜지면 `TMP_Text`를 흰색 쪽으로 25% 옮기고, 채움 Graphic은 채널을 스케일해 밝힌다. Phase 6부터 있던 동작이다. 메뉴 기본 채움이 `#58E1FF`로 밝아진 뒤 대비가 더 줄 수 있다.

Phase 8은 on/off 캡처와 메모만 한다. 읽기 어려우면 릴리스 노트의 알려진 문제로 적고, 수정은 이후 페이즈다.

### 4.4 동작 키 증거

검증 기계의 PlayerPrefs에 `NUMPAD 0` / `E`가 남아 있을 수 있다. 제품 기본값은 동작 A = Right Shift, 동작 B = Space다. Phase 8 증거 화면은 기본값으로 찍는다. 리맵 UI를 바꾸거나 세이브를 코드로 지우지 않는다.

---

## 5. 패키지 분할

### 8.1 기획·기준 확정 — **본 문서**

**목적:** 범위·성공 조건·호스팅·캔버스·테마 규칙·패키지 경계를 문서로 고정한다.

**산출물**

- `Docs/Phase8/README.md`
- `Docs/Phase8/PHASE8_DETAILED_PLAN.md` (본 문서)
- `Docs/README.md` Phase 8 항목
- `AGENTS.md` 실행 계획 위치
- Worklog

**완료 조건:** 사용자가 이 기획을 8.2 진입 기준으로 인정한다. — **2026-08-25 충족**
**런타임 코드 변경:** 없음.

---

### 8.2 파스텔 테마 색 — **완료 (`PHASE8_8_2_RESULT.md`)**

**목적:** Jump와 Balance가 테마로 읽히고, 테스트가 파스텔과 맞으며 EditMode가 88/88이다.

**주요 파일**

- `Assets/Multitask/Data/MinigameThemePalette.asset`
  - Jump / Balance HEX를 4.1 표(또는 사용자 수정값)로 저장
- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs`
  - `MinigameThemeColors_SpreadHuesAwayFromDamageRed`의 채도 하한을 약 0.10으로
  - 빨강 대역·12° 간격 단언은 유지
- `Docs/GAME_DESIGN_SPEC.md`
  - 슬롯 테마 규칙 병합

**완료 조건**

- [x] Jump sat가 하한을 넘고 hue가 정의된다
- [x] Balance hue가 350°~12° 밖이다
- [x] 11가족 hue 간격 12° 초과
- [x] EditMode 88/88
- [x] 사용자가 슬롯 캡처를 보고 색을 인정한다 — 2026-08-25 "좋습니다"

**의존:** 8.1 (기획 인정). Gate P8-A 통과.

---

### 8.3 Release WebGL과 캔버스 정책 — **완료 (`PHASE8_8_3_RESULT.md`)**

**목적:** 배포용 플레이어가 브라우저에서 돌고, Phase 7.3 규칙이 실제 WebGL에서 참이다.

**주요 파일**

- `Assets/Settings/Build Profiles/Web - Desktop - Release.asset` (신규)
  - Development 아님, `bundleVersion` `1.0.0`
- `Assets/WebGLTemplates/Multitask/` (신규)
  - 16:9 contain, 레터박스 배경, itch 임베드 1280 × 720에 맞춤
- Player Settings (Release 프로필)
  - Decompression Fallback **켜기** (Gzip + 정적 호스팅)
  - Threads **끄기 유지** (SharedArrayBuffer 불필요)
- `Tools/Validation/` 웹 러너
  - Phase 3 `phase3-web-run.js`를 복사·확장해 캔버스 크기와 설정 화면 단언을 넣는다
  - Phase 3 증거 폴더는 덮어쓰지 않는다

**산출 위치**

- 임시 빌드: `ValidationArtifacts/Phase8/` (Git 제외)
- 사용자 배포 폴더는 쓰지 않는다

**완료 조건**

- [x] Release WebGL이 로컬 HTTP에서 로드된다
- [x] 설정 화면에 화면 제어 2개가 없다
- [x] 시작·설정 변경·계정 코드 로드 뒤 `canvas` CSS 크기가 같다
- [x] 한글 TMP가 메뉴·설정에서 보인다
- [x] 브라우저 콘솔 **오류** 0 (경고는 8.4에서 분류)

**의존:** 8.2는 색만 바꾸므로 빌드와 독립이다. 8.3은 8.1 이후면 착수할 수 있으나, 배포 후보 빌드는 8.2 색이 들어간 뒤에 다시 뽑는다. — **2026-08-25 충족**

---

### 8.4 itch 패키지와 경고 분류 — **완료 (`PHASE8_8_4_RESULT.md`)**

**목적:** 사용자가 itch에 올릴 수 있는 zip과 페이지 문구를 만들고, 콘솔 경고를 알려진 문제로 분류한다.

**한 일**

- 8.3 Release 산출을 zip으로 묶는다
- 페이지 초안: 제목 `Multitask`, 한국어, 조작(WASD·방향키·동작 A/B 기본 Right Shift / Space), 임베드 1280 × 720, 브라우저 전체 화면 안내
- 콘솔 경고를 엔진/드라이버 vs 우리 코드로 나눈다. `INVALID_ENUM: getInternalformatParameter`가 플레이를 막지 않으면 릴리스 노트의 알려진 문제다
- itch iframe에서 Right Shift가 안 먹을 수 있다는 기존 SPEC §13 한계를 조작 절에 한 줄로 적는다. 우회는 설정 리맵이다

**완료 조건**

- [x] zip 경로와 임베드 설정이 8.4 결과 문서에 있다
- [ ] 업로드는 사용자가 한다

**의존:** 8.3 산출물 — **2026-08-26 충족** (zip·초안·분류. 업로드는 사용자)

---

### 8.5 통합 검증 · 버전 1 승인 — **완료 (`PHASE8_8_5_RESULT.md`)**

**목적:** 회귀를 잠그고 사용자 승인으로 Phase 8을 종료한다.

**한 일**

- EditMode 88/88 재확인
- 고대비 on/off 메뉴·설정 캡처. 대비 메모. 코드 수정 없음
- 동작 키 기본값으로 증거 촬영
- `Docs/Phase8/RELEASE_NOTES.md`
- `bundleVersion` / 프로필 버전 `1.0.0` 통일
- 승인 후 `PHASE8_COMPLETION_REPORT.md`
- 태그 `v1.0.0`은 사용자 요청 시

**완료 조건:** 사용자 "8.5 승인" — **2026-08-26 충족**

---

## 6. 검증 행렬

| 검사 | 8.2 | 8.3 | 8.4 | 8.5 | 자동 | 사용자 |
|---|:---:|:---:|:---:|:---:|:---:|:---:|
| Jump / Balance 테마 색 | O |  |  | O | O | O |
| EditMode 88/88 | O |  |  | O | O |  |
| Release WebGL 로드 |  | O | O | O | 부분 |  |
| 웹에서 화면 제어 숨김 |  | O |  | O | 부분 | O |
| 웹에서 캔버스 크기 유지 |  | O |  | O | 부분 | O |
| 16:9 레터박스 |  | O | O | O | 보조 | O |
| 한글 TMP 회귀 |  | O |  | O | 부분 |  |
| itch zip·페이지 초안 |  |  | O | O |  | O |
| WebGL 경고 분류 |  |  | O | O |  |  |
| 고대비 캡처 |  |  |  | O | 보조 | O |
| 버전 `1.0.0` |  | O |  | O | 보조 |  |
| 콘솔 오류 0 | O | O | O | O | O |  |

"부분"은 Playwright·자체 검증으로 일부만 잠근다는 뜻이다. 에디터 Play Mode는 WebGL 플랫폼 분기를 대신하지 못한다.

---

## 7. 사용자 승인 체크리스트(8.5)

```text
Jump / Balance 슬롯 색이 테마로 읽히고 피격 빨강과 안 섞이는가: 예 (8.2 "좋습니다")
웹에서 창/전체 화면과 해상도 버튼이 없는가: 예 (8.3)
웹에서 게임이 캔버스 크기를 바꾸지 않는가: 예 (8.3)
itch 임베드 1280×720, 16:9 레터박스가 맞는가: 예 (8.3·8.4 초안)
고대비 캡처를 보고 알려진 문제로 남겨도 되는가: 예 (8.5 승인에 포함)

Phase 8 승인: 2026-08-26 "8.5 승인합니다"
수정 요청: 없음
```

---

## 8. 권장 실행 순서

```text
8.1 기획(본 문서)
  → 사용자: 기획 인정 / 수정 의견
  → 8.2 Jump/Balance 재색, 채도 하한, SPEC 병합, 88/88
  → 8.3 Release 프로필, 템플릿, 실제 WebGL 확인
  → 8.4 itch zip·페이지 초안, 경고 분류
  → 8.5 고대비 캡처, 릴리스 노트, 사용자 승인
```

8.2가 색의 기준이므로 배포 후보 빌드보다 앞에 둔다. 8.3의 템플릿·프로필 작업은 8.2와 파일 충돌이 없어 한 개발 주기 안에 겹칠 수 있다. 그 경우에도 커밋·검증 기록은 8.2 / 8.3으로 나눈다. 8.4는 8.3 산출물 없이 시작하지 않는다.

---

## 9. 위험과 완화

| 위험 | 완화 |
|---|---|
| itch가 Gzip `Content-Encoding`을 안 보내 빌드가 안 열린다 | Release 프로필에서 Decompression Fallback을 켠다 |
| Unity Default 템플릿이 캔버스를 창에 늘린다 | `Assets/WebGLTemplates/Multitask/`에서 16:9 contain + 레터박스 |
| 에디터는 `ScreenControlsSupported == true` | 화면 제어·캔버스 크기 최종 확인은 8.3 실제 WebGL만 |
| Jump / Balance HEX는 취향이다 | 8.2에서 제안값을 넣고 슬롯 캡처로 시각 승인받는다 |
| itch iframe이 Right Shift를 가로챈다 | 이미 SPEC §13. 릴리스 노트 조작 절에 한 줄. 우회는 동작 키 리맵 |
| WebGL 경고가 많아 배포를 미루고 싶다 | 플레이를 막는 오류만 차단. 나머지는 분류 후 알려진 문제 |
| 고대비에서 버튼 글자가 안 읽힌다 | 8.5 캡처. 수정은 비목표. 노트에만 남긴다 |
| 사용자 배포 폴더를 덮어쓴다 | 산출은 `ValidationArtifacts/Phase8/`만. Phase 3와 같은 경계 |
| Phase 7 미커밋이 워킹트리에 있다 | 8.1은 문서만 만진다. 그 변경과 섞지 않는다 |
| 문서 이중 기준 | 구현 슬라이스마다 `GAME_DESIGN_SPEC`을 갱신한다. Phase 8 폴더는 실행 계획이다 |

---

## 10. 게이트

| 게이트 | 의미 | 상태 |
|---|---|---|
| Gate P8-A | 본 기획(8.1) 인정 → 8.2 착수 | **통과 (2026-08-25 사용자 승인)** |
| Gate P8-B | 테마 88/88 + 실제 WebGL 캔버스 확인 (8.2~8.3) | **통과 (2026-08-25)** |
| Gate P8-C | itch 패키지 + 사용자 버전 1 승인 (8.4~8.5) | **통과 (2026-08-26)** |

---

## 11. 이후 인계 메모

Phase 8은 Windows 빌드와 고대비 수정을 하지 않는다. 아래는 버전 1 이후 검토 항목이다.

- Windows Release 패키징 (Phase 4부터 후보로만 남아 있음)
- 고대비가 8.5 캡처에서 읽기 어려우면 `CaptureAndApplyVisualSettings` 또는 버튼 예외 규칙
- 분류만 하고 남긴 WebGL 경고를 엔진 업그레이드나 셰이더 쪽에서 줄일지
- itch 업로드 자동화 (`butler`) — 사용자 요청이 있을 때만
- Unity `productName` / `companyName` (`DefaultCompany`)을 공개 이름에 맞출지

---

## 12. 권한 경계

- 커밋/푸시/태그는 사용자 요청 시에만
- itch 업로드는 사용자. 에이전트는 zip 경로와 페이지 초안만 적는다
- 임시 빌드: `ValidationArtifacts/Phase8/` (Git에서 제외된 경로)
- 임시 스크린샷: `Assets/Temp/pipeline-screenshots/`
- 보관 스크린샷: `Docs/Evidence/Phase8_<날짜>/` (`Assets/Docs` 금지)
- `Docs/Phase3`, `Docs/Phase4`, `Docs/Phase6`, `Docs/Phase7` 증거와 기록은 덮어쓰지 않음
- 원본 Scratch 자료는 읽기 전용
- 사용자 배포 폴더 `C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_web`은 이 페이즈에서 손대지 않음
