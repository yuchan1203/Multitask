# [Multitask 1] bluepixel 클라우드 세이브 — 이 저장소 전용 지시서

## 이 문서의 대상

**이 Unity 저장소(`2d_multitask_scratch`)의 에이전트만** 읽는다. bluepixel 웹·Roll Over It 2 코드는 대상이 아니다.

선행 문서:

1. [`api-contract.md`](api-contract.md) — `game_id`, 테이블, newer-wins, JSON 필드명
2. [`game-client-common.md`](game-client-common.md) — REST, 세션, 게스트, WebGL
3. 이 파일 — 기존 진행 스토어·설정 UI·테스트에 어떻게 붙일지

제품 규칙의 단일 기준은 여전히 [`Docs/GAME_DESIGN_SPEC.md`](../GAME_DESIGN_SPEC.md)다. **§11은 아직 “횟수는 기기 로컬 + `MT6-`”만 말한다.** 클라우드를 런타임에 넣기 **전에** SPEC §11·§12·§14에 게스트/설정 로그인/newer-wins/`clientUpdatedAt`을 개정한다. 이 핸드오프만 읽고 SPEC을 무시하지 않는다.

저장소 규칙: [`AGENTS.md`](../../AGENTS.md). Unity는 외부 `dotnet build`가 아니라 프로젝트에 고정된 에디터 배치 모드와 Test Runner로 검증한다.

---

## 0. 지금 코드가 이미 하는 일 (새로 만들지 말 것)

클라우드·로그인은 **없다.** 네트워크 호출도 없다.

| 항목 | 현재 구현 |
|---|---|
| Unity | 6000.3.22f1 (`ProjectSettings/ProjectVersion.txt`) |
| 실행 씬 | `Assets/01.Scenes/BootScene.unity`(서비스·저장·클라우드) + 화면 씬 Title/Guide/Setting/Game. 저장과 클라우드는 BootScene에 있어 씬 전환과 무관 |
| 로컬 세이브 JSON | `PlayerAccountState` → PlayerPrefs 키 `multitask.account.v1` |
| 로드 | `GameController.Awake` → `PlayerAccountStore.LoadPersistent()` |
| 오프라인 이전 | 설정 화면 `MT6-` 계정 코드 (`AccountCodeCodec`). 적용은 **전체 덮어쓰기** |
| 설정 미러 | `GameSettingsService`가 별도 PlayerPrefs 키 5개 |
| 한 판 상태 | `RunSession` (HP, 타이머, 단계, 시드). **디스크에 안 남음** |
| 점수/라이프/체크포인트 | 없음 |

`game_id`는 계약서 값 **`multitask_1`** 만 쓴다.

---

## 1. 화면 흐름과 로그인 위치

`AppFlowState` (`Assets/02.Scripts/Runtime/Core/AppFlowState.cs`):

`Boot` → (현재 부팅은 Intro를 건너뛰고) `MainMenu` → `DifficultySelect` / `Catalog` / `Settings`.

한 판: `SessionSetup` → `StageIntroduction` ↔ `StageRunning` ×4 → `Success` 또는 `Failure`.

**`AppFlowState.Login`을 추가하지 않는다.** 로그인은 설정 화면 안의 묶음이다. `AppFlowController.AllowedTransitions`에서 Settings는 MainMenu와만 오간다. 플레이 중 일시정지 메뉴는 없다. 결과 화면 CTA는 `다시 도전` / `메인 메뉴`만 (`GAME_DESIGN_SPEC` §6).

메인 메뉴 버튼: `게임 시작`, `게임 도감`, `설정`.

---

## 2. 한 판이 세이브에 의미하는 것

난이도 `sourceId` 1~6. 해금은 저장하지 않는다. `PlayerAccountStore.IsUnlocked`: 1은 항상 열림, 그다음부터 `Clears(sourceId - 1) >= 1`.

| sourceId | 표시 이름 | 시작 HP | 4단계 초 (`FullRunSeconds`) |
|---:|---|---:|---:|
| 1 | 매우 쉬움 | 100 | 10 |
| 2 | 쉬움 | 80 | 30 |
| 3 | 보통 | 60 | 60 |
| 4 | 어려움 | 40 | 90 |
| 5 | 매우 어려움 | 20 | 120 |
| 6 | 최종 | 1 | 150 |

단계 길이: 1게임×10초 → 2×15초 → 3×20초 → 4×위 표. 공유 HP, 단계 사이 회복 없음. 성공 = 4단계 타이머를 HP>0으로 버팀. 실패 = HP≤0.

자산: `Assets/07.Datas/Difficulties/*.asset`. HP/초를 세이브에 넣지 않는다. 세이브는 횟수만.

---

## 3. `save_data` = 기존 `PlayerAccountState` + `clientUpdatedAt`

계약서 §7과 동일하다. C# 원본:

- `Assets/02.Scripts/Runtime/Progress/PlayerAccountState.cs`
- `DifficultyCountRecord`: `sourceId`, `plays`, `clears`
- `CurrentSchemaVersion = 1`, `DifficultyCount = 6`

**`v`를 2로 올리지 않는다.** `PlayerAccountStore.Parse`는 `state.v > CurrentSchemaVersion`이면 기본값으로 버린다.

추가 필드 (이름 고정):

```csharp
public long clientUpdatedAt; // UTC 밀리초. 사용자 데이터 없으면 0
```

`JsonUtility`는 없는 필드를 기본값(0)으로 둔다. 기존 PlayerPrefs·옛 `MT6-` 코드는 그대로 읽힌다.

기본값 판정 (`api-contract.md` §4.1) — Multitask:

- `clientUpdatedAt == 0`
- 난이도 6개 모두 `plays == 0` 이고 `clears == 0`
- `actionRightShift == "Numpad0"`, `actionSpace == "Space"` (Input System 이름)
- `effectsVolume == 0.65f`, `effectsEnabled == true`, `musicVolume == 0.65f`

`fullscreen` / `resolutionIndex`는 첫 실행 때 `GameSettingsService`가 현재 화면을 읽어 기본 JSON과 다를 수 있다. **기본값 판정에 화면 두 필드를 넣지 않는다.** 넣으면 게스트가 설정만 열어도 “실데이터”가 되어 빈 클라우드를 덮을 수 있다.

넣지 말 것: `RunSession.Health`, `RemainingTime`, `ActiveGameCount`, `Phase`, 조합 시드, 도감 페이지, 미니게임 정의 GUID.

---

## 4. 로컬 저장이 일어나는 훅 (클라우드도 여기만)

| 이벤트 | 코드 | 로컬 | 로그인 중 클라우드 |
|---|---|---|---|
| 새 판 시작 (`BeginSession`, 고정 시드 재시도 일부) | `SessionFlowController.RecordPlay` → `PlayerAccountStore.RecordPlay` | `plays++`, `Save()` | upsert 후보 |
| `다시 도전`이 새 판을 엶 | 위와 같음 (`RecordPlay` 다시) | `plays++` | upsert 후보 |
| `AppFlowState.Success` | `HandleStateChanged` → `RecordClear` | `clears++`, `Save()` | upsert 후보 |
| 실패 / 메인 메뉴 이탈 | `RecordClear` 없음 | `plays`는 이미 오른 상태 | 추가 훅 없음 |
| 동작 키 리맵 성공 | `TryBindAction` | `Save()` | upsert 후보 |
| 설정 값 변경 | `GameSettingsService` + `RefreshSettingsUi`의 `CopyTo`+`Save()` | 이중 PlayerPrefs | 아래 주의 |
| `MT6-` 적용 성공 | `GameController.ApplyAccountCode` → `ReplaceState` + `ApplyFrom` | 통째 교체 | **로컬 쓰기**. `clientUpdatedAt = UtcNow` 후 upsert |

실패해도 `plays`는 유지되고 `clears`는 안 오른다. 중간 단계는 저장하지 않으므로 “이어하기”는 없다.

### 4.1 `Save()`에 클라우드를 무조건 붙이지 말 것

`GameUiPresenter.RefreshSettingsUi()`가 설정 화면을 그릴 때마다 `CopyTo` + `accountStore.Save()`를 호출한다. 여기에 `clientUpdatedAt = UtcNow`와 upsert를 붙이면 **설정을 열기만 해도** 이 기기가 클라우드를 이긴다.

그래서:

- `clientUpdatedAt` 갱신과 upsert는 **값이 실제로 바뀐 저장**에만 한다 (`RecordPlay`, `RecordClear`, `TryBindAction`, `ReplaceState`, 볼륨/토글/해상도 setter).
- `RefreshSettingsUi`의 `Save()`는 로컬 JSON을 설정 서비스와 맞추는 동기화다. 클라우드 시각을 찍지 않는다.
- 구현이 한 메서드로 모이면 `Save(CloudSyncKind.None | StampAndUpload)`처럼 호출부를 나눈다.

로그인 중 upsert는 **비동기**. 플레이 중 히치·실패로 게임을 멈추지 않는다. 실패 메시지는 설정 화면(다음에 열었을 때 보여도 됨).

부팅 `LoadPersistent` 직후 §4.2 마이그레이션을 한다.

### 4.2 마이그레이션

이미 `multitask.account.v1`이 있고 파싱 결과 `clientUpdatedAt == 0`이며 §3 기본값이 **아니면**, 클라우드 GET 전에 한 번 `clientUpdatedAt = UtcNow`를 찍어 로컬 저장한다. 안 하면 실데이터 시각 0이 클라우드에 진다 (`api-contract.md` §4.2).

---

## 5. 설정 UI

생성: `Assets/02.Scripts/Runtime/UI/UiFactory.cs`. 카드 안 현재 묶음: **소리 / 화면 / 조작 / 계정 코드**.

**다섯 번째 묶음 제목: `bluepixel 계정`.** `계정 코드` 묶음은 삭제하지 않는다. 오프라인 백업이다.

넣을 것:

- 이메일, 비밀번호 (마스킹)
- 로그인 버튼 / 로그아웃 버튼 (세션 있을 때)
- 로그인된 이메일 (없으면 “로그인하지 않음”)
- 마지막 동기화 시각 또는 “클라우드에 없음”
- 한 줄 피드백 (실패·성공)

`GAME_DESIGN_SPEC` §14:

- 메뉴 버튼 두 색만. 강조(`MenuButtonAccent`)는 **화면당 주 동작 하나**. 설정 화면 강조는 지금 **`적용`** (계정 코드). 로그인 버튼을 동시에 강조하지 않는다. 로그인은 기본 채움(`MenuButtonFill`).
- 상태 라벨은 “누르면 무엇이 되는지”가 아니라 **지금 값**.
- 웹에서는 창/전체화면·해상도 행을 숨긴다. `fullscreen`·`resolutionIndex`는 JSON에 유지하고 적용만 생략 (`GameSettingsService.ScreenControlsSupported`).
- 카드 행은 `SettingsRowStack`처럼 세로 자리를 안 쓰는 숨김 규칙을 따른다. 묶음이 늘어나면 카드가 길어지거나 스크롤이 필요하면 기존 패딩 상수를 깨지 않는 쪽으로 조정한다. 설정 밖 화면 레이아웃을 바꾸지 않는다.

위젯 참조는 `UiView`에 필드를 추가하고 `GameUiPresenter`에서 바인딩한다. 패턴은 `AccountCodeInput` / `AccountCodeApplyButton`과 같게.

한국어 카피 초안 (확정 전 의뢰인이 바꿔도 됨):

- 묶음 제목: `bluepixel 계정`
- 빈 상태: `로그인하지 않음`
- 성공: `로그인했습니다`
- 로그아웃: `로그아웃했습니다` (로컬 진행은 유지된다는 뜻을 길게 쓰지 않는다)

---

## 6. `MT6-`와 클라우드

`AccountCodeCodec` (`Prefix = "MT6-"`, Crockford Base32, CRC16-CCITT). 설정에서 복사·붙여넣기·적용.

- 계정 코드는 **오프라인 백업으로 유지**한다. 클라우드가 생겨도 제거하지 않는다.
- `Encode`는 `JsonUtility.ToJson(PlayerAccountState)` 전체다. `clientUpdatedAt`이 필드에 있으면 코드에 들어간다.
- 적용 성공(`ApplyAccountCode` → `ReplaceState`): 코드 안의 `clientUpdatedAt`을 믿지 말고 **적용 후 `clientUpdatedAt = UtcNow`**. 로컬 쓰기다. 로그인 중이면 upsert.
- 거부 시 기존 세이브 유지 (`GAME_DESIGN_SPEC` §12). 클라우드를 건드리지 않는다.
- `v`가 현재보다 높으면 거부. 그래서 클라우드 JSON도 `v: 1`이다.
- `AccountCodeEditModeTests` 왕복이 깨지면 필드 추가를 되돌리거나 코덱 테스트를 새 필드에 맞게 고친다. 옛 코드(필드 없음)는 `clientUpdatedAt==0`으로 디코드된 뒤, 적용 성공 시 시각을 찍는다.

테스트가 실 PlayerPrefs를 더럽히지 않게 `CreateIsolated()` / `IsolateInMemory()`를 유지한다.

---

## 7. 설정 서비스와 계정 JSON 이중 저장

`GameSettingsService` 키:

- `multitask.effects-volume` (float, 기본 0.65)
- `multitask.effects-enabled` (int 0/1)
- `multitask.music-volume` (float, 기본 0.65)
- `multitask.fullscreen`
- `multitask.resolution-index`

클라우드에서 이긴 블롭을 `ReplaceState`한 뒤에는 **`settingsService.ApplyFrom(state)`** 로 이 키와 런타임 표시를 맞춘다. `MT6-` 적용과 같은 순서 (`GameController.ApplyAccountCode`).

반대로 로컬이 이겨 업로드할 때는 `CopyTo`로 JSON에 최신 설정이 들어가 있는지 확인한다.

`ActionKeyMap.Apply(state)`는 `ReplaceState` / `LoadPersistent`가 이미 호출한다. 클라우드 로드 후에도 동작 키가 안내·도감·단계 시작과 같아야 한다 (`GAME_DESIGN_SPEC` §13).

---

## 8. 패키지와 REST

`Packages/manifest.json`에 Supabase SDK 없음. Newtonsoft는 직접 의존이 아니다. 계정 JSON은 `JsonUtility`만 쓴다.

WebGL(독립 호스트/임베드 1280×720, `GAME_DESIGN_SPEC` §16)이 배포 대상이므로 [`game-client-common.md`](game-client-common.md)대로 **`UnityWebRequest` REST를 기본**으로 한다.

클라우드 코드 위치 제안 (기존 폴더 관례):

- `Assets/02.Scripts/Runtime/Progress/` — `clientUpdatedAt`, 충돌 리졸버, 스토어 연동
- 또는 `Assets/02.Scripts/Runtime/Cloud/` — Auth 클라이언트. UI는 `Runtime/UI`

제3자 폴더(`Assets/300Mind` 등)에 넣지 않는다.

gitignore할 키 에셋 경로를 정하고 `.gitignore`에 추가한다. 예: `Assets/07.Datas/Local/SupabaseSecrets.asset` (실제 이름은 구현 시). `.meta`가 커밋되면 가이드 에셋만 두고 값은 로컬에 둔다.

---

## 9. 테스트

기존:

- `Assets/02.Scripts/Tests/EditMode/ProgressEditModeTests.cs`
- `Assets/02.Scripts/Tests/EditMode/AccountCodeEditModeTests.cs`
- `Assets/02.Scripts/Tests/PlayMode/ProgressPlayModeTests.cs`
- `Assets/02.Scripts/Tests/PlayMode/CorePlayModeTests.cs`

추가할 것 (실 Supabase 없이):

- 마이그레이션: 옛 JSON(`clientUpdatedAt` 없음, plays>0) → 시각이 0이 아닌 값으로 찍힘
- 기본값 로컬 + 클라우드 있음 → 클라우드 적용, upsert 호출 0회
- 로컬 실데이터 + 클라우드 없음 → upsert 1회
- 로컬이 더 새것 → upsert, 클라우드가 더 새것 → `ReplaceState` 경로
- `RefreshSettingsUi` 동등 호출이 upsert를 유발하지 않음
- 게스트: backend 호출 0회
- 테스트는 `IsolateInMemory()` 또는 임시 PlayerPrefs 키. `multitask.account.v1`를 테스트 후 남겨 두지 않음

`api-contract.md` §5 이후 수동/PlayMode: 테스트 계정 로그인 → 클리어 → 로그아웃 → 재로그인. 다른 계정으로 행이 안 보임.

---

## 10. Unity MCP 시각 검증 (설정 UI를 만진 뒤)

[`.cursor/rules/unity-mcp-verification.mdc`](../../.cursor/rules/unity-mcp-verification.mdc) 순서:

1. `editor_status` — compiling false, ready
2. `editor_play`
3. 설정 화면으로 이동한 뒤 해당 Verifier가 있으면 `eval`
4. `capture_game_view` **`source=screen`** (overlay 포함). `source=camera` 금지
5. `editor_stop`
6. 스크린샷은 `Docs/Evidence/BluepixelSave_<YYYY-MM-DD>/`, `VERIFICATION.md` 갱신. `Assets/Docs/`에 PNG 두지 않음
7. `get_console_logs(types=["error"])`

Verifier가 `StartGame()` 후 Input 없이 Update하면 NRE가 날 수 있다. Input 스텁 또는 null 가드.

실 로그인은 MCP가 비밀번호를 칠 수 없으면 목을 연결한 화면 캡처 + EditMode 리졸버로 나눈다.

---

## 11. 금지

- 한 판 도중 체크포인트 클라우드 저장
- 시드/HP/조합을 `save_data`에 넣기
- 부팅 로그인 강제, 게스트 플레이 제거
- 회원가입 UI
- `user_id`를 다른 사람 UUID로 전송
- service role 키를 클라이언트에 넣기
- publishable/public key를 git·Worklogs에 기록
- `Docs/SourceAudit/Generated` 직접 수정
- 레거시 `1203` 해금 부활
- 설정 강조 버튼을 로그인과 `적용`에 동시에 사용
- 클라우드 구현을 SPEC 개정 없이 머지 (이 문서 서두)

---

## 12. 구현 순서 (이 저장소)

1. SPEC §11/12/14 개정안을 의뢰인에게 확인하고 반영한다.
2. `clientUpdatedAt` + 마이그레이션 + 기본값 판정. 계정 코드 왕복 테스트.
3. `ICloudSaveBackend` 목 + `CloudConflictResolver` EditMode.
4. `PlayerAccountStore` / 설정 setter에 StampAndUpload 경로. `RefreshSettingsUi`는 제외.
5. 설정 카드 `bluepixel 계정` UI. 목 로그인으로 게스트/로그인 표시.
6. §5가 채워지면 REST 실호출. WebGL CORS는 bluepixel 쪽.
7. Test Runner + (UI면) MCP 캡처. `Docs/Worklogs`에 내역서.

§5가 비어 있으면 1~5와 목 테스트까지 하고, 실연동만 의뢰인에게 보류 보고한다.

---

## 13. 결과물 체크리스트

- [ ] SPEC 개정 (구현 착수 조건)
- [ ] `PlayerAccountState.clientUpdatedAt` + 마이그레이션
- [ ] 설정 `bluepixel 계정` (게스트 가능, 강조 버튼 규칙)
- [ ] `MT6-` 유지, 적용 시 시각 재기록
- [ ] newer-wins (`api-contract.md` §4)
- [ ] `game_id = multitask_1` 만 사용
- [ ] 게스트는 클라우드 미호출
- [ ] EditMode 충돌·코덱·격리 테스트
- [ ] (§5 이후) 실계정 왕복 + 오프라인 비차단
- [ ] 작업 내역서 (`Docs/Worklogs`) — 비밀값 없음
