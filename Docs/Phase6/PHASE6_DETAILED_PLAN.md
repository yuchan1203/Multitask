# Phase 6 상세 기획서

- 문서 ID: Phase 6.1 산출물
- 작성일: 2026-08-24 KST
- 상태: **Phase 6 종료 (6.6 승인, 2026-08-25)**
- 선행: Phase 4 종료, 제품 입력 30변형(`GAME_DESIGN_SPEC.md`)
- 제품 기준: `Docs/GAME_DESIGN_SPEC.md` (구현 슬라이스에서 본 문서의 확정 규칙을 반영)
- 실행 씬: `Assets/Multitask/Scenes/Main.unity`
- Unity: `6000.3.15f1`

---

## 1. 사용자 확정 결정

1. 이번 작업 묶음을 **Phase 6**으로 부른다.
2. **6.1 = 기획**, **6.2 이후 = 개발·검증** 패키지다.
3. 난이도 선택 화면에 **난이도별 플레이 횟수·클리어 횟수**를 보여 준다.
4. **이전 난이도를 1회 이상 클리어해야** 다음 난이도가 열린다. `최종`(sourceId 6)도 예외 없다.
5. 레거시 **1203 코드 입력·VERY HARD 성공 시 1203 공개는 제거**한다. 순차 해금이 그 역할을 대체한다.
6. 계정은 **붙여넣기 가능한 코드**로 저장·로드한다. 코드에는 **진행 + 키 매핑 + 효과음/고대비/화면 설정**을 모두 담는다.
7. 키 매핑 1차는 설정에서 **Space 동작 키**와 **Right Shift 동작 키**만 바꾸고 저장한다. 안내·키캡·도감·시작키 문구는 **같은 표시명 함수**로 자동 갱신한다.
8. 결과 화면 CTA는 `다시 도전`과 `메인 메뉴`만 둔다(선행 제품 결정). `다시 도전`은 제품에서 새 랜덤 시드다.

### 용어

| 표현 | Phase 6에서의 의미 |
|---|---|
| 플레이 횟수 | `BeginSession`이 한 판을 시작할 때마다 +1. `다시 도전`으로 새 판을 열어도 +1 |
| 클리어 횟수 | `AppFlowState.Success`로 끝난 판만 +1. 실패·메인 메뉴 이탈은 0 |
| 해금 | `sourceId` 오름차순에서 직전 난이도 `clears >= 1`. `sourceId 1`(매우 쉬움)은 항상 열림 |
| 논리 대역 | 조합기가 쓰는 `RightShiftAction` / `SpaceAction`. 물리 키와 독립 |
| 물리 키 | 플레이어가 설정에서 고른 실제 `Key`. 기본값 Right Shift, Space |
| 계정 코드 | 세이브 페이로드의 버전·체크섬 포함 문자열. 불러오기는 **전체 덮어쓰기** |
| 히든 스테이지 | 더 이상 비밀 코드로 여는 난이도가 아니다. **최종** 난이도와 그 BGM을 가리킨다 |

---

## 2. 현재 기준선(기획 시점)

### 이미 갖춘 것

- 난이도 6개 ScriptableObject(`sourceId` 1~6). 버튼도 6개
- 설정 PlayerPrefs: 볼륨·효과음·고대비·전체화면·해상도 (`GameSettingsService`)
- FINAL만 `hidden` + `legacyUnlockCode=1203`. 메모리 `finalUnlocked`로 잠금
- VERY HARD(`sourceId` 5) 성공 시 결과 화면에 1203 카드
- 입력 하드코딩: `MinigameControlUtility.GameplayKeys`, `MinigameModuleFactory.ActionKey`, `SessionHudPresenter` 키캡, 도감 고정 문구
- Digit0 금지, Space/Right Shift 별도 대역(조합기)

### Phase 6이 닫아야 할 것

- 진행 데이터의 단일 저장소와 난이도 화면 표시
- 순차 해금과 1203 UI/테스트 제거
- WebGL에서도 옮길 수 있는 계정 코드
- 동작 키 2개의 리맵과 모든 안내 문구 동기화

---

## 3. 목표와 비목표

### 목표

1. 난이도 선택에서 각 난이도의 플레이/클리어 횟수를 읽고, 잠긴 난이도는 선택할 수 없다.
2. 매우 쉬움 → 쉬움 → 보통 → 어려움 → 매우 어려움 → 최종 순으로만 해금된다.
3. 1203 입력 패널과 성공 결과의 코드 공개가 없다.
4. 설정에서 계정 코드를 복사·붙여넣기 하면 같은 기기·다른 브라우저에서도 진행·설정·키를 복원한다.
5. Space/Right Shift 논리 동작의 물리 키를 바꿀 수 있고, 안내가 그 키 이름을 따른다.
6. EditMode로 저장·해금·코덱·리맵 계약을 잠그고, 6.6에서 사용자가 Phase 6을 승인한다.

### 비목표

- WASD·방향키 리맵, 패드/마우스 바인딩, 전체 키 커스터마이즈
- 온라인 계정·서버·리더보드
- 클라우드 동기화, 로컬 파일 대화상자(WebGL 기본 경로가 아님)
- 새 미니게임, 난이도 수치 재설계, Prefab 전면 전환
- 1203을 “치트 코드”로 남기기
- Digit0을 동작 키 후보에 넣기

---

## 성공 정의(완료 체크리스트)

Phase 6은 아래가 **모두** 충족되면 종료한다.

- [x] `GAME_DESIGN_SPEC.md`에 §11 이후(또는 해당 절)로 해금·계정 코드·동작 키 리맵이 반영되어 있다.
- [x] 난이도 6버튼에 플레이/클리어가 보이고, 잠긴 버튼은 비활성이다.
- [x] 직전 난이도 클리어 전에는 다음 난이도 세션이 시작되지 않는다.
- [x] Unlock 패널·결과 1203 카드·`finalUnlocked` 분기가 없다.
- [x] 계정 코드 왕복 후 진행·설정·키가 동일하고, 잘못된 코드는 기존 세이브를 유지한다.
- [x] 리맵 후 키캡·도감·단계 시작·모듈 입력이 같은 물리 키를 쓴다.
- [x] 동작 A/B는 WASD·방향키·Escape를 제외하고 바꿀 수 있다. 숫자 `0`은 금지되지 않는다.
- [x] 사용자 6.6 승인.

---

## 4. 제품 규칙 초안 (6.2부터 `GAME_DESIGN_SPEC`에 병합)

### 4.1 난이도 순서와 해금

| 순서 | sourceId | 표시 이름 | 최초 상태 |
|---:|---:|---|---|
| 1 | 1 | 매우 쉬움 | 항상 해금 |
| 2 | 2 | 쉬움 | 매우 쉬움 클리어 ≥ 1 |
| 3 | 3 | 보통 | 쉬움 클리어 ≥ 1 |
| 4 | 4 | 어려움 | 보통 클리어 ≥ 1 |
| 5 | 5 | 매우 어려움 | 어려움 클리어 ≥ 1 |
| 6 | 6 | 최종 | 매우 어려움 클리어 ≥ 1 |

- 해금 키는 **클리어 횟수**다. 플레이만 하고 실패하면 다음 난이도는 열리지 않는다.
- 이미 해금된 난이도는 계속 선택 가능하다(다시 플레이 가능).
- 테스트 전용(`useFixedSeedForTesting`)은 **해금을 우회하지 않는다.** 테스트는 진행 스토어를 픽스처로 채운다.

### 4.2 횟수

- `plays[sourceId] += 1`은 `SessionFlowController.BeginSession` / `BeginSessionWithoutPreparingCombination`(다시 도전으로 새 판)에서 한 번.
- `clears[sourceId] += 1`은 성공 결과로 화면이 바뀔 때 한 번. 같은 성공을 두 번 세지 않는다.
- 카운트는 0 이상 정수. 계정 코드로 덮어쓸 수 있다.

### 4.3 난이도 버튼 문구

해금된 버튼:

```text
{DisplayName}
HP {StartingHealth} | {FullRunSeconds}초
플레이 {plays} · 클리어 {clears}
```

잠긴 버튼:

```text
{DisplayName} | 잠김
이전 난이도를 클리어하세요
```

`interactable = false`. 클릭해도 Unlock 패널이 뜨지 않는다.

### 4.4 1203 제거 범위

삭제 또는 비활성:

- 난이도 화면 Unlock 패널, 입력, 제출/취소 (`SubmitFinalUnlock` / `CancelFinalUnlock`)
- 결과 화면 Final Code 카드 (`ConfigureFinalCodeReveal`, VERY HARD 전용 제목)
- `M3GameController.finalUnlocked`
- 난이도 라벨의 `Hidden && !finalUnlocked` 분기
- PlayMode/문서의 “1203을 입력해 FINAL” 절차

유지:

- `DifficultyDefinition.Hidden` / `LegacyUnlockCode` 필드는 에셋에 남을 수 있으나 **런타임이 읽지 않는다.** 6.3에서 참조를 끊고, 필드 삭제는 선택(에셋 대량 수정 회피).
- `hidden.wav`는 인트로 + **최종 난이도** BGM으로 유지한다. “코드로 여는 히든” 문구만 고친다.

### 4.5 계정 페이로드

공통 JSON(내부). 플레이어에게는 인코딩된 한 줄만 보인다.

```text
{
  "v": 1,
  "difficulties": {
    "1": { "plays": 0, "clears": 0 },
    "2": { "plays": 0, "clears": 0 },
    "3": { "plays": 0, "clears": 0 },
    "4": { "plays": 0, "clears": 0 },
    "5": { "plays": 0, "clears": 0 },
    "6": { "plays": 0, "clears": 0 }
  },
  "actionRightShift": "RightShift",
  "actionSpace": "Space",
  "effectsVolume": 0.65,
  "effectsEnabled": true,
  "highContrast": false,
  "fullscreen": false,
  "resolutionIndex": 1
}
```

- `v`가 더 높으면 로드 거부(“새 버전의 코드”).
- 키 필드는 Unity `Key` enum 이름. 허용 목록 밖이면 로드 거부.
- 로컬 저장과 코드가 **같은 스키마**를 쓴다. PlayerPrefs에는 이 JSON 한 키(또는 동일 필드 분해)만 둔다.

### 4.6 계정 코드 형식

- 접두사 `MT6-` + Crockford Base32(페이로드+CRC16). 대소문자 무시, `I/L/O` 혼동 허용.
- 줄바꿈·공백은 붙여넣기 시 제거.
- 디코드 실패·체크섬 실패·스키마 거부: 피드백만 표시, **기존 세이브 유지**.
- 성공 로드: 진행·설정·키를 적용하고 난이도/설정 UI를 다시 그린다.
- 부분 머지 없음.

### 4.7 동작 키 리맵

논리 스킴은 그대로다. 바뀌는 것은 물리 키 두 개.

| 논리 | 기본 물리 키 | 설정 라벨 |
|---|---|---|
| `RightShiftAction` | `RightShift` | 동작 A (기본 Right Shift) |
| `SpaceAction` | `Space` | 동작 B (기본 Space) |

허용 후보(1차): `RightShift`, `Space`, `LeftShift`, `LeftCtrl`, `RightCtrl`, `Enter`, `Tab`, `Q`, `E`, `F`.

금지:

- `Digit0`, `Numpad0`
- `W` `A` `S` `D`, 네 방향키 (이동 대역과 충돌)
- `Escape` (메뉴)
- 두 동작이 **같은** 물리 키

설정 UI: 버튼 누름 → “키를 누르세요” → 허용이면 저장, 아니면 “그 키는 쓸 수 없습니다”.

표시명 단일 함수(가칭 `KeyDisplayName`): `RIGHT SHIFT`, `SPACE`, `LEFT SHIFT`, `ENTER` 등.  
다음이 모두 이 함수를 쓴다.

- `MinigameControlUtility.DefaultHint` / `GameplayKeys` / `StartKey`
- `MinigameModuleFactory.ActionKey`
- `SessionHudPresenter` 슬롯 제목·키캡
- 단계 시작 `IsAnyKeyHeld(GameplayKeys(...))`
- `InputRouter.AllowedGameplayKeyWasPressedThisFrame` (인트로 등, 리맵된 두 키 포함)
- 도감 동작 가족 문구, 인트로 시작 안내

리맵 직후 메뉴에 있으면 `RebuildModules`. 세션 플레이 중 설정은 기존처럼 세션 밖이므로 재바인드 레이스는 없다.

조합기는 계속 논리 대역만 본다. Space 대역과 Right Shift 대역은 물리 키가 바뀌어도 **별도 대역**이다.

---

## 5. 패키지 분할

### 6.1 기획·기준 확정 — **완료(본 문서)**

**목적:** 범위·성공·페이로드·패키지 경계를 문서로 고정한다.

**산출물**

- `Docs/Phase6/README.md`
- `Docs/Phase6/PHASE6_DETAILED_PLAN.md`(본 문서)
- `Docs/README.md` Phase 6 항목
- Worklog

**완료 조건:** 사용자가 이 기획을 6.2 진입 기준으로 인정한다.  
**런타임 코드 변경:** 없음.

---

### 6.2 진행 저장과 난이도 횟수 UI — **완료**

**목적:** `sourceId`별 plays/clears를 저장하고 난이도 버튼에 그린다. 해금 로직은 아직 넣지 않거나, 스토어 API만 두고 버튼은 전원 해금 상태로 횟수만 보여도 된다. **권장:** 스토어+표시만 하고 잠금은 6.3.

**주요 파일**

- 신규: `Assets/Multitask/Runtime/Progress/PlayerAccountStore.cs` (가칭). 페이로드 load/save
- `GameSettingsService.cs` — 설정 필드를 스토어와 공유하거나, 스토어가 설정을 위임
- `SessionFlowController.cs` — BeginSession / Success에서 카운트
- `GameUiPresenter.SetDifficultyLabels` — 횟수 줄
- EditMode: 카운트 증가, 저장 왕복

**완료 조건**

- 한 판 시작 후 해당 난이도 plays가 1 증가
- 성공 후 clears가 1 증가, 실패 후 clears 불변
- 에디터 재실행(PlayerPrefs) 후에도 숫자가 남음

---

### 6.3 순차 해금과 1203 제거 — **완료**

**목적:** 4.1 해금 표를 적용하고 코드 이스터에그를 제품에서 뺀다.

**주요 파일**

- `M3GameController.SelectDifficulty` — 잠기면 return, Unlock 패널 호출 삭제
- Unlock UI는 생성하지 않거나 비활성
- `SessionFlowController.HandleStateChanged` — 1203 카드 분기 삭제
- `GameAudioService` — Hidden  hum은 `Hidden` 플래그 대신 **sourceId == 6** 또는 마지막 난이도
- PlayMode: 1203 문자열 단언은 “결과/HUD에 1203 없음”으로 유지 가능. FINAL 입장 테스트를 해금 픽스처로 교체
- `GAME_DESIGN_SPEC.md` 해금·히든 용어 갱신
- `USER_TEST_GUIDE.md` 1203/새 조합 절차 정리

**완료 조건**

- sourceId 1만 활성, 2~6 잠김(클리어 0)
- 1을 성공시키면 2가 열림 (EditMode 스토어 픽스처로 재현)
- Unlock 입력으로 최종에 들어갈 수 없음
- 성공 결과에 1203이 없음

---

### 6.4 계정 코드

**목적:** 설정 화면에서 코드를 내보내고 불러온다.

**주요 파일**

- 신규: `AccountCodeCodec.cs` (JSON → Base32+CRC, 역변환)
- `M3UiFactory` 설정 화면: 코드 텍스트, 복사, 붙여넣기, 적용, 피드백
- `GameUiPresenter.RefreshSettingsUi`
- EditMode: 왕복, 체크섬 실패 시 원본 유지, 잘못된 키 enum 거부

**완료 조건**

- 빈 세이브와 임의의 카운트/설정 픽스처가 왕복한다
- 한 글자 틀린 코드는 적용되지 않는다
- WebGL에서도 문자열만으로 동작한다(클립보드 API 실패 시 선택 복사로 폴백)

---

### 6.5 동작 키 리맵과 안내 동기화

**목적:** 두 동작 키를 설정에서 바꾸고, 표시·입력이 한 소스를 쓴다.

**주요 파일**

- `MinigameControlUtility` — `GameplayKeys`/`DefaultHint`가 스토어의 물리 키를 읽음(정적 기본값 + 주입된 맵)
- `MinigameModuleFactory.ActionKey`
- `SessionHudPresenter`, `CatalogPresenter`, 인트로 문구
- `InputRouter.AllowedGameplayKeyWasPressedThisFrame`
- 설정: 리맵 버튼 2개
- EditMode: 허용/금지 키, Digit0 거부, 힌트 문자열 갱신, Space/RightShift 대역은 논리적으로 분리 유지
- Phase4Control 테스트의 `SPACE`/`R SHIFT` 단언은 **표시명 함수** 기준으로 수정

**완료 조건**

- Space 동작을 Enter로 바꾸면 키캡·단계 시작·모듈이 Enter를 씀
- Right Shift 동작과 같은 키로 설정할 수 없음
- Digit0으로 바인드할 수 없음
- 도감 동작 가족 문구에 현재 두 키 이름이 나온다

---

### 6.6 통합 검증 · Phase 6 승인

**목적:** 회귀를 잠그고 사용자 승인으로 Phase 6을 종료한다.

**작업**

- EditMode 해당 픽스처 + Digit0 정적 검색 — **완료**
- PlayMode: 난이도 화면 횟수, 잠금, 설정 코드, 리맵 키캡, 다시 도전 시드 — **완료**
- MCP/pipeline: 난이도 화면·설정 화면 `capture_game_view source=screen` — **완료**
- `PHASE6_COMPLETION_REPORT.md` (승인 후)

**완료 조건:** 사용자 “6.6 승인”. 2026-08-25에 수령했다.

---

## 6. 검증 행렬

| 검사 | 6.2 | 6.3 | 6.4 | 6.5 | 6.6 | 자동 | 사용자 |
|---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| plays/clears 증가 | O |  |  |  | O | O | O |
| 난이도 버튼 문구 | O | O |  |  | O | 보조 | O |
| 순차 해금 |  | O |  |  | O | O | O |
| 1203 제거 |  | O |  |  | O | O | O |
| 코드 왕복·실패 안전 |  |  | O |  | O | O | O |
| 설정 필드 코드 포함 |  |  | O | O | O | O |  |
| 리맵 입력=안내 |  |  |  | O | O | O | O |
| Digit0 금지 |  |  | O | O | O | O |  |
| 다시 도전 시드 규칙 |  |  |  |  | O | O | O |

---

## 7. 사용자 승인 체크리스트(6.6)

```text
난이도 화면에서 횟수가 맞는가: 예
잠긴 난이도를 선택할 수 없는가: 예
이전 난이도 클리어 후 다음이 열리는가: 예
1203 입력/공개가 없는가: 예
계정 코드를 다른 세션에 붙여넣어 복원되는가: 예
Space/Right Shift를 바꾼 뒤 안내와 조작이 같은가: 예

Phase 6 승인: 승인 (2026-08-25)
수정 요청: (없음)
```

---

## 8. 권장 실행 순서

```text
6.1 기획(본 문서)
  → 사용자: 기획 인정 / 수정 의견
  → 6.2 스토어 + 횟수 UI
  → 6.3 해금 + 1203 제거 + SPEC 병합
  → 6.4 계정 코드
  → 6.5 키 리맵 + 안내 단일화
  → 6.6 통합 검증·사용자 승인
```

6.2와 6.3은 의존이 강해 **한 개발 주기**에 넣을 수 있다. 그 경우에도 커밋·검증 기록은 6.2 / 6.3으로 나눈다.  
6.4는 페이로드 필드가 6.2에 있어야 한다. 키 필드는 6.5 전까지 기본값을 쓴다.  
6.5를 6.4보다 먼저 하지 않는다(코드에 키를 넣기 전에 리맵 UI가 생기면 스키마가 두 번 바뀐다).

---

## 9. 위험과 완화

| 위험 | 완화 |
|---|---|
| 해금과 1203를 한 번에 지우면 PlayMode가 대량 실패 | 6.3에서 테스트 픽스처를 먼저 고친다 |
| 계정 코드가 너무 길어짐 | JSON minify + Base32. 단어 문장은 하지 않음 |
| 리맵이 WASD와 겹침 | 허용 목록. 이동 키·Digit0·Escape 금지 |
| WebGL에서 일부 키 미수신 | 1차 허용 목록을 흔한 키로 제한. 문제 키는 6.6에서 제외 |
| PlayerPrefs 소실 | 계정 코드가 백업. 로드 실패 시 덮어쓰지 않음 |
| 문서 이중 기준 | 구현 슬라이스마다 `GAME_DESIGN_SPEC`을 갱신. Phase 6 폴더는 실행 계획 |
| 테스트가 해금에 막힘 | `PlayerAccountStore`를 테스트가 직접 채움. 제품 치트 코드 없음 |

---

## 10. 게이트

| 게이트 | 의미 | 상태 |
|---|---|---|
| Gate P6-A | 본 기획(6.1) 인정 → 6.2 착수 | **통과(사용자 6.2 승인)** |
| Gate P6-B | 진행 표시 + 순차 해금 + 1203 제거(6.2~6.3) | **통과(6.3 완료)** |
| Gate P6-C | 계정 코드 + 키 리맵(6.4~6.5) | **통과(6.5 완료)** |
| Gate P6-D | 통합 검증 + 사용자 Phase 6 승인(6.6) | **통과(사용자 6.6 승인 · 커밋·푸시 클로즈, 2026-08-25)** |

---

## 11. 권한 경계

- 커밋/푸시는 사용자 요청 시에만
- 임시 검증: `ValidationArtifacts`, 스크린샷은 `Docs/Evidence/Phase6_<날짜>/`
- `Docs/Phase4` 증거는 덮어쓰지 않음
- 원본 Scratch 자료는 읽기 전용
- Web 배포 폴더는 이 페이즈에서 손대지 않음
