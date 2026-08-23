# Phase 2 마무리 구현 계획서

> **레거시 계획서 (2026-08-09).** 보존형 Phase 2를 끝내기 위해 작성된 당시 실행 계획이며 **현재 제품 규칙이 아닙니다.**  
> **현재 규칙:** [`GAME_DESIGN_SPEC.md`](GAME_DESIGN_SPEC.md)

- 작성일: 2026-08-09
- 대상 프로젝트: `2d_multitask_scratch`
- 제품 목표: Scratch 원본을 최대한 그대로 옮기는 보존형 포팅
- 현재 상태: 2026-08-10 기준 26개 변형, 오른쪽 Shift 치환, Space 제외, 자동 테스트와 Windows 빌드가 완료됨. 원본 화면/오디오 나란히 비교와 사용자 수동 승인은 남아 있음.
- 완료 판정: 이 문서의 P0~P7 종료 조건과 최종 승인표를 모두 통과해야 함

## 1. 이 문서의 역할

현재 저장소에는 원본 분석 문서와 사용자 테스트 가이드는 있지만, 보존형 포팅을 끝내기 위한 최신 작업 순서가 없다. 삭제된 `Docs/Planning/PHASE2_DETAILED_PLAN.md`는 현재 제품 방향이 확정되기 전의 리메이크 단계 문서이므로 복원하거나 그대로 따르지 않는다.

이 문서는 다음 세 자료를 연결하는 실행 계획이다.

1. `Docs/SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`: 원본 규칙과 확정된 보존 기준
2. `Docs/SourceAudit/Generated/`: Scratch 정적 분석 근거
3. `Assets/Multitask/`: 실제 Unity 구현과 테스트

작업자는 각 패키지의 체크박스를 순서대로 처리하고, 종료 조건을 충족한 뒤 다음 패키지로 이동한다. 컴파일 성공만으로 완료 처리하지 않는다.

이 문서는 작업 순서와 승인 조건을 보존하는 계획서다. 최신 완료 상태와 검증 근거는 `Docs/IMPLEMENTATION_STATUS.md`를 기준으로 하며, 6절 이후의 세부 체크박스는 당시 구현 절차를 보존한 이력이지 현재 상태표가 아니다.

## 2. 변경할 수 없는 제품 결정

다음 항목은 재기획 대상이 아니다.

1. 원본 규칙과 수치를 가능한 한 그대로 복원한다.
2. 한 화면의 네 구역과 공용 체력을 유지한다.
3. 한 판은 `1개 10초 → 1+2개 15초 → 1+2+3개 20초 → 1+2+3+4개 난이도 시간` 순서다.
4. 단계 사이에 체력을 회복하지 않는다.
5. 같은 게임 가족과 충돌 입력 대역은 한 조합에 중복하지 않는다.
6. 원본 숫자 `0` 동작키는 Unity에서 **오른쪽 Shift**로 치환한다.
7. Space 동작 변형을 제외한 26개 유효 변형과 원본의 ID 충돌 규칙을 복원한다.
8. 받기의 위험 물체, 양궁 타이밍 커서, 균형 사인파 교란은 제거한다.
9. 숨김 코드 `1203`과 FINAL 난이도를 유지한다.
10. VERY HARD 성공 결과에서만 `1203`을 공개하는 Unity 보완 연출을 유지한다.
11. 원본 PNG 121개는 삭제하지 않는다. 필요한 이미지만 Unity 런타임 자산으로 복사해 사용한다.
12. 의미가 확인되지 않은 `download` 배경은 정상 진행에 넣지 않되 원본 파일은 보존한다.

의도적 호환 변경은 오른쪽 Shift 입력 치환, Space 입력 제외, `1203` 공개 보완이다. 나머지 원본과의 차이는 편의 기능이라는 이유로 임의 승인하지 않는다.

## 3. 현재 기준선과 목표

| 영역 | 현재 구현 | Phase 2 완료 목표 |
|---|---|---|
| 실행 씬 | `Main.unity` 1개 | 유지 |
| 난이도 | 일반 5개 + FINAL 1개 | 원본 수치와 결과 흐름까지 유지 |
| 게임 가족 | 11개 | 유지하되 원본 규칙과 수치 복원 |
| 변형 | Space를 제외한 원본 ID 26개 | 유지 |
| 조합기 | 가족·입력 대역 충돌 금지와 균등 후보 생성 | 유지 |
| 진행 | 기존 게임을 포함해 1→2→3→4개 누적 활성 | 유지 |
| 받기 | 이식판 음식 7종 모두 수집 대상, 놓치면 피해 | 사용자 확정 수량으로 유지 |
| 양궁 | 4단계 충전, 놓아서 발사, 내려오는 표적 | 유지 |
| 균형 | 직접 회전과 공/막대 접촉 물리 | 유지 |
| 입력 | 방향키, WASD, 오른쪽 Shift | Space가 다시 유입되지 않게 유지 |
| 검증 | 현재 리메이크 규칙을 검증하는 EditMode/PlayMode | 보존 규칙을 직접 검증하는 자동 테스트 + 수동 비교 |

기존 테스트는 회귀 기준으로 활용하되 `Training`, `FullRun`, 16개 변형, 타이밍 양궁처럼 폐기할 동작을 성공 조건으로 삼는 테스트는 목표 동작에 맞게 교체한다.

## 4. 전체 완료 조건

아래 조건을 모두 만족해야 Phase 2를 완료로 표시한다.

- [x] `Assets/Multitask/Data/Variants`에 legacy ID가 중복되지 않는 26개 변형이 있다.
- [x] Enter·Space 동작 변형이 조합 후보에서 제거되고 오른쪽 Shift 4개 변형이 들어간다.
- [x] 1,000개 이상의 고정 시드 검사에서 가족 또는 입력 대역 충돌이 한 건도 없다.
- [x] 충분한 시드 범위에서 26개 후보가 모두 실제 조합에 등장한다.
- [x] 1/2/3/4개 단계의 활성 모듈 집합과 10/15/20/난이도 시간이 정확하다.
- [x] 단계 전환 전후 공용 체력이 동일하고 판 시작 때만 초기화된다.
- [x] 받기·양궁·균형의 승인되지 않은 Unity 규칙이 코드와 UI에서 사라진다.
- [x] 11개 게임의 입력, 생성 주기, 이동, 작은 피해 4~6, 큰 피해 9~11가 원본 근거와 일치한다.
- [x] VERY HARD 성공만 `1203`을 공개하고 FINAL 성공은 원본 크레딧 흐름으로 끝난다.
- [x] EditMode와 PlayMode 전체 테스트가 통과한다.
- [x] Windows 플레이어 빌드에서 Shader, Missing Reference, 입력 누락이 없다.
- [ ] 지정 해상도 수동 검사와 Scratch/Unity 나란히 비교가 승인된다.
- [x] `Docs/USER_TEST_GUIDE.md`가 최종 누적 진행과 입력 체계를 설명한다.

### 4.1 2026-08-10 실행 결과

- [x] 26개 legacy ID와 오른쪽 Shift 4개 변형을 Main 씬에 연결하고 Enter·Space 조합 후보를 제거했다.
- [x] 5,000개 시드에서 모든 후보가 관측되고, 1,000개 시드에서 가족·입력 충돌이 없음을 자동 검사했다.
- [x] 누적 1→2→3→4 활성, 10/15/20/난이도 시간, 단계 사이 HP 보존을 EditMode와 PlayMode에서 검사했다.
- [x] 받기 위험물, 양궁 타이밍 커서, 균형 사인파/42도 실패를 제거하고 원본 입력·피해 규칙으로 교체했다.
- [x] 피하기 예고/감쇠, 클릭 상한, 칸피하기·격자 디바운스, 날기·점프·쏘기·들어가기의 정적 분석 수치를 반영했다.
- [x] VERY HARD 성공의 `1203` 공개, 둥근 UI, 재시도/새 조합 회귀를 PlayMode에서 확인했다.
- [x] Unity EditMode 16개, PlayMode 4개와 Windows 64-bit 개발 빌드가 통과했다.
- [x] `Docs/GAME_DESIGN_SPEC.md`, `Docs/USER_TEST_GUIDE.md`, `Docs/PROJECT_STRUCTURE.md`를 누적 진행/26개 변형 기준으로 갱신했다.
- [x] 1280×720·1600×900·1920×1080과 창/전체 화면 기능은 사용자가 정상 동작을 확인했다.
- [x] 날기 장애물은 세로로 긴 직사각형 하나로 확정·구현했고, 인트로·히든 상징 음악과 전 스테이지 안내 페이드 일시정지·이어재생을 자동 검사했다.
- [ ] 원본 Sprite가 연결된 최신 빌드로 11개 Scratch HTML 나란히 비교와 10분 장기 실행을 사용자 승인한다.

## 5. 작업 원칙

### 5.1 원본 근거 우선순위

규칙이나 수치가 충돌하면 다음 순서로 결정한다.

1. 실제 패키징 HTML 플레이 결과
2. Scratch `project.json` 실행 블록
3. 원본 Sprite, SVG, PNG, 오디오
4. 생성된 SourceAudit 보고서
5. 현재 Unity 구현

현재 Unity 동작은 원본 근거가 없으면 정답으로 간주하지 않는다. 근거가 부족한 항목은 추측 구현하지 않고 계획서의 `확인 필요`로 남긴다.

### 5.2 Unity 자산 안전

- 씬과 ScriptableObject는 GUID와 실제 YAML 참조를 확인한 뒤 수정한다.
- 이동/이름 변경 시 `.meta`를 함께 보존한다.
- 제3자 에셋 폴더는 정리 목적으로 수정하거나 평탄화하지 않는다.
- `Main.unity`의 현재 직렬화 참조를 대규모로 다시 쓰지 않는다.
- 외부 `dotnet build`가 아니라 Unity `6000.3.15f1` 배치 모드로 검증한다.
- 각 패키지 시작 전에 `git status --short`로 사용자 변경과 작업 범위를 구분한다.

## 6. 구현 패키지

## P0. 기준선 고정과 실패 테스트 작성

### 목적

현재 동작을 보존 목표와 혼동하지 않도록, 먼저 목표 규칙을 테스트로 고정한다.

### 주요 파일

- `Assets/Multitask/Tests/EditMode/CoreEditModeTests.cs`
- `Assets/Multitask/Tests/PlayMode/CorePlayModeTests.cs`
- `Assets/Multitask/Tests/PlayMode/VeryHardCodeRevealPlayModeTests.cs`
- 필요하면 테스트를 책임별 파일로 분리

### 작업

- [ ] 현재 Unity Test Runner 전체 결과와 Console 오류를 기준선으로 기록한다.
- [ ] 기존 사용자 변경과 Phase 2 변경 대상 파일을 분리해 기록한다.
- [ ] `FourTrainingSlotsThenFullRun...` 테스트를 누적 진행 목표 테스트로 교체한다.
- [ ] 16개 변형을 기대하는 단언을 26개 목표 단언으로 바꾼다.
- [ ] 양궁 커서와 균형 사인파를 성공 조건으로 삼는 테스트를 제거한다.
- [ ] 완료 조건 이름을 그대로 반영한 실패 테스트를 먼저 추가한다.

### 필수 테스트 이름

- `VariantCatalog_HasExactlyTwentySixUniqueLegacyIds`
- `CombinationGenerator_RejectsFamilyAndInputBandConflicts`
- `CombinationGenerator_CoversAllTwentySixCandidatesAcrossSeeds`
- `RunSession_ActivatesOneTwoThreeFourGamesWithoutHealing`
- `StageDurations_AreTenFifteenTwentyAndDifficultySeconds`
- `Catch_AllItemsAreCollectibleAndOnlyMissesCauseDamage`
- `Archery_ChargesReleasesAndResolvesArrowTargetCollision`
- `Balance_HasNoAutomaticDisturbanceAndFailsOnlyWhenBallLeavesBounds`
- `VeryHardSuccess_Reveals1203_OnlyOnItsSuccessResult`

### 종료 조건

- 목표 규칙 테스트가 구현 전 예상한 이유로 실패한다.
- 기존 `1203`, 설정, UI 둥근 모서리 회귀 테스트는 계속 유지된다.

## P1. 26개 변형과 원본 조합기 복원

### 목적

현재의 슬롯별 16개 후보를 Space 대역을 제외한 legacy ID 기반 26개 후보로 교체한다.

### 주요 파일

- `Assets/Multitask/Runtime/Data/MinigameRuntimeProfile.cs`
- `Assets/Multitask/Runtime/Data/MinigameDefinition.cs`
- `Assets/Multitask/Runtime/Session/CombinationGenerator.cs`
- `Assets/Multitask/Runtime/UI/M3GameController.cs`
- `Assets/Multitask/Data/Variants/*.asset`

### 데이터 모델 변경

- [ ] `MinigameDefinition`에 `legacyId`를 추가하고 1~64 범위를 검증한다.
- [ ] 각 변형에 명시적인 `startKey` 또는 동일 역할의 타입 안전 메타데이터를 둔다.
- [ ] `RightShiftAction`과 `InputChannel.RightShift`를 추가한다.
- [ ] Enter와 Space 동작 변형을 제거한다.
- [ ] `preferredSlot`을 조합 가능 조건에서 제거한다. 화면 슬롯은 뽑힌 순서 0~3으로 결정한다.
- [ ] `selectionWeight` 기반 편향을 제거하고 원본처럼 남아 있는 ID 중 무작위 선택한다.
- [ ] 가족 중복 금지와 입력 대역 교차 금지를 별도 검증 함수로 만든다.

### 목표 26개 legacy ID

| ID | 가족 | Unity 입력 |
|---:|---|---|
| 1 | 피하기 | 방향키 좌우 |
| 2 | 쏘기 | 방향키 좌우 |
| 3 | 받기 | 방향키 좌우 |
| 4 | 칸피하기 | 방향키 좌우 |
| 8 | 균형 | 방향키 좌우 |
| 9 | 피하기 | A/D |
| 10 | 쏘기 | A/D |
| 11 | 받기 | A/D |
| 12 | 칸피하기 | A/D |
| 16 | 균형 | A/D |
| 17 | 피하기 | 방향키 상하 |
| 18 | 쏘기 | 방향키 상하 |
| 19 | 받기 | 방향키 상하 |
| 20 | 칸피하기 | 방향키 상하 |
| 25 | 피하기 | W/S |
| 26 | 쏘기 | W/S |
| 27 | 받기 | W/S |
| 28 | 칸피하기 | W/S |
| 33 | 날기 | 오른쪽 Shift |
| 34 | 양궁 | 오른쪽 Shift |
| 35 | 점프 | 오른쪽 Shift |
| 36 | 클릭 | 오른쪽 Shift |
| 49 | 들어가기 | 방향키 2축 |
| 50 | 칸피하기XY | 방향키 2축 |
| 57 | 들어가기 | WASD 2축 |
| 58 | 칸피하기XY | WASD 2축 |

### 충돌 규칙

- [ ] 같은 가족의 다른 legacy ID를 동시에 뽑지 않는다.
- [ ] 1~8, 9~16, 17~24, 25~32, 33~40, 49~56, 57~64 각 입력 대역에서 최대 하나만 뽑는다.
- [ ] 방향키 2축은 방향키 좌우/상하와 함께 뽑지 않는다.
- [ ] WASD 2축은 A/D 및 W/S와 함께 뽑지 않는다.
- [ ] 오른쪽 Shift 대역에서는 한 조합에 최대 하나만 뽑는다.
- [ ] legacy ID 37~48과 그 밖의 원본 고정 금지 ID는 생성하지 않는다.

### 자산 마이그레이션

- [ ] 기존 16개 `.asset` 중 의미가 같은 것은 GUID를 유지하며 메타데이터를 확장한다.
- [ ] Enter·Space 변형은 참조를 제거한 뒤 삭제하고 숫자 `0` 계열은 오른쪽 Shift 변형으로 안전하게 전환한다.
- [ ] 새 변형은 일관된 이름을 사용한다. 예: `001-dodge-arrow-horizontal.asset`.
- [ ] Main 씬의 변형 배열에 26개가 모두 연결되었는지 YAML/Inspector 양쪽에서 확인한다.

### 종료 조건

- 26개 legacy ID가 정확히 한 번씩 존재한다.
- 동일 시드는 동일 조합을 만들고, 충돌 조합은 생성되지 않는다.
- 테스트 시드 범위에서 26개 후보가 모두 관측된다.
- Enter 변형과 화면 슬롯 선호도에 의존하는 선택 코드가 남지 않는다.

## P2. 누적 등장 세션과 앱 흐름 복원

### 목적

`Training/FullRun` 모델을 원본의 안내-누적 활성 단계로 교체한다.

### 주요 파일

- `Assets/Multitask/Runtime/Session/RunSession.cs`
- `Assets/Multitask/Runtime/Session/RunPhase.cs`
- `Assets/Multitask/Runtime/Core/AppFlowState.cs`
- `Assets/Multitask/Runtime/Core/AppFlowController.cs`
- `Assets/Multitask/Runtime/Events/GameEventType.cs`
- `Assets/Multitask/Runtime/Bootstrap/MultitaskBootstrap.cs`
- `Assets/Multitask/Runtime/UI/M3GameController.cs`
- `Assets/Multitask/Runtime/UI/M3UiFactory.cs`

### 상태 모델

권장 상태 이름은 다음과 같다. 실제 이름은 달라도 책임이 같아야 한다.

```text
SessionSetup
  -> Introduction(activeCount=1)
  -> ActiveStage(activeCount=1, 10s)
  -> Introduction(activeCount=2)
  -> ActiveStage(activeCount=2, 15s)
  -> Introduction(activeCount=3)
  -> ActiveStage(activeCount=3, 20s)
  -> Introduction(activeCount=4)
  -> ActiveStage(activeCount=4, difficulty seconds)
  -> Success | Failure
```

### 작업

- [ ] `Training`, `FullRun`, `ActiveTrainingSlot` 용어를 제거하거나 마이그레이션한다.
- [ ] `activeGameCount`, `stageIndex`, `stageRemainingTime`을 세션의 단일 상태로 관리한다.
- [ ] 판 시작 때만 난이도 시작 체력을 설정한다.
- [ ] 단계 1/2/3의 제한 시간은 각각 10/15/20초로 고정한다.
- [ ] 단계 4만 난이도 자산의 생존 시간을 사용한다.
- [ ] 각 단계 종료 시 전체 모듈에 Stop을 보내고 다음 안내 뒤 0..activeCount-1 모듈을 다시 Start한다.
- [ ] 이전 단계 게임이 다음 단계에 반드시 다시 포함되게 한다.
- [ ] 안내 화면은 새로 추가되는 게임과 조작 키를 보여 주고 해당 시작키의 `isPressed`를 기다린다.
- [ ] 너무 짧은 탭만으로 안내를 통과하지 않도록 원본의 held-key 의미를 보존한다.
- [ ] 플레이어용 `연습 건너뛰기` 버튼과 `FULL RUN` 문구를 제거한다.
- [ ] 필요하면 자동 테스트 전용 시간 가속 API를 런타임 UI와 분리하여 둔다.
- [ ] 피해는 모든 활성 단계에서 공용 체력에 적용한다.
- [ ] 단계 전환, 재시도, 새 조합, 메인 복귀 때 모듈과 풀 오브젝트가 남지 않게 한다.

### 종료 조건

- 활성 모듈 수가 실제로 1, 2, 3, 4 순서로 증가한다.
- 단계 2에서 게임 1+2, 단계 3에서 1+2+3이 함께 다시 실행된다.
- 단계 사이 HP가 보존되고 재시도/새 판에서만 초기화된다.
- 최종 단계 타이머 0만 성공을 발생시키고 HP 0은 어느 단계에서든 실패를 발생시킨다.
- 화면과 코드에 플레이어 대상 `연습`, `Training`, `FullRun`, `건너뛰기`가 남지 않는다.

## P3. 승인되지 않은 세 미니게임 규칙 교체

### P3-A. 받기

대상: `CatchMinigameModule.cs`, 받기 모델/테스트, 관련 UI와 Sprite 연결

- [x] `Good` 필드와 위험 물체 확률 분기를 제거한다.
- [x] 사용자 확정 음식 이미지 7종을 모두 수집 가능한 물체로 취급한다.
- [x] 생성 주기를 정확히 3초로 맞춘다.
- [x] 플레이어 접촉은 성공과 삭제만 발생시킨다.
- [x] 화면 아래로 놓친 물체만 4~6 피해를 준다.
- [x] 원본 음식 이미지 7종을 Sprite 배열로 연결한다.

종료 조건: 어떤 수집물도 접촉 피해를 주지 않고, 모든 놓침이 원본 범위 피해를 준다.

### P3-B. 양궁

대상: `ArcheryMinigameModule.cs`, `Phase2GameplayModels.cs`, `M3GameController.CreateArcheryModule`

- [ ] `ArcheryTimingModel`, TimingMeter, SweetSpot, Cursor, 정확도 62% 판정을 제거한다.
- [ ] 키를 누르는 동안 0.2초마다 1~4단계 활 충전을 구현한다.
- [ ] 키를 놓거나 4단계에 도달하면 화살을 생성한다.
- [ ] 발사 뒤 약 1초 재사용 대기를 둔다.
- [ ] 화살을 원본 방향으로 초당 환산한 14 Scratch 단위/프레임 체감 속도로 이동한다.
- [ ] 표적을 10초마다 생성하고 아래로 이동시킨다.
- [ ] 화살-표적 충돌은 성공, 화살 경계 도달은 4~6 피해, 표적 바닥 도달은 9~11 피해로 처리한다.
- [ ] 오른쪽 Shift 단일 변형만 사용하며 Space 입력 경로를 제거한다.

종료 조건: 화면과 코드에 움직이는 정확도 커서가 없고, press/hold/release 입력 테스트가 통과한다.

### P3-C. 균형

대상: `BalanceMinigameModule.cs`, `BalanceMotionModel`, 공/막대 UI와 테스트

- [ ] 합성 사인파 `disturbance`와 42도 임계 실패를 제거한다.
- [ ] 키를 누르는 동안 막대를 Scratch 기준 프레임당 3도 체감으로 직접 회전한다.
- [ ] 공에 중력, 막대 접촉, 빨간 보정 마스크 역할의 접촉 보정을 구현한다.
- [ ] 막대 기울기에 따라 공이 좌우로 이동하게 한다.
- [ ] 공이 화면 가장자리/중앙 경계를 벗어날 때만 9~11 피해를 준다.
- [ ] 피격 뒤 공을 막대 위로 되돌린다.

종료 조건: 입력이 없을 때 막대가 스스로 움직이지 않고, 실패는 공의 경계 이탈로만 발생한다.

## P4. 나머지 8개 게임의 원본 수치 복원

각 게임은 정적 분석 수치를 Unity 초 단위로 환산한 뒤 실제 Scratch HTML과 체감 비교한다. 임의의 난이도 보정값은 두지 않는다.

| 게임 | 구현 대상 | 필수 원본 기준 |
|---|---|---|
| 피하기 | `DodgeMovementModel`, `DodgeMinigameModule` | 입력 가속 ±1, 감쇠 ×0.9, 1~2초 생성, 예고 약 50프레임, 작은 피해 4~6 |
| 클릭 | `ClickGaugeModel`, `ClickGaugeMinigameModule` | press-release당 +10, 상한 표시 98, 1 미만에서 9~11 피해 후 100 복귀 |
| 칸피하기 | `LaneDodgeMinigameModule` | 5칸, 입력당 한 칸, 0.2초 디바운스, 2~4초 생성, 4~6 피해 |
| 칸피하기XY | `GridDodgeMinigameModule` | 입력당 24 단위, 0.2초 디바운스, 4방향×5경로, 4~6 피해 |
| 날기 | `FlightMotionModel`, `FlightMinigameModule` | 동작키 속도 4, 중력 -0.2, 2~4초 생성, 개별 막대 형태 확인, 4~6 피해 |
| 점프 | `JumpMotionModel`, `JumpMinigameModule` | 정확한 24프레임 궤적, 4~6초 생성, 4~6 피해 |
| 쏘기 | `ShootMinigameModule` | 자동 0.1초 발사, 2~4초 운석, 충돌 4~6, 놓친 운석 9~11 |
| 들어가기 | `TwoAxisMovementModel`, `EnterTargetMinigameModule` | 키 유지 시 직접 이동, 4~6초 목표, 약 5초 기회, 시간 초과 9~11 |

### 공통 작업

- [ ] 각 모듈의 무작위 피해 범위를 작은 실패 4~6, 큰 실패 9~11 기준으로 분류한다.
- [ ] `Random.Range(int, int)`의 최대값 제외 특성을 반영해 4~6은 `(4, 7)`, 9~11은 `(9, 12)`로 구현한다.
- [ ] 생성 간격과 이동 속도를 상수 또는 읽기 전용 원본 프로필로 모아 근거를 주석으로 연결한다.
- [ ] 프레임률 30/60/120에서 같은 시간 후 위치와 이벤트 횟수의 허용 오차를 검증한다.
- [ ] 방향이 다른 legacy 변형에서 이동축, 생성축, UI 배치가 함께 회전/전환되는지 확인한다.
- [ ] 풀에서 반환된 오브젝트의 크기, 색, 회전, 활성 상태가 다음 대여에 누적되지 않게 한다.

### 확인 필요 항목

날기 장애물이 원본에서 단일 막대인지 위·아래 쌍인지 문서 근거만으로 확정하지 않는다. 패키징 HTML을 녹화하거나 프레임 단위로 확인한 뒤 구현 형태를 결정하고, 확인 결과를 원본 이해 문서에 추가한다.

### 종료 조건

- 8개 게임 각각 독립 EditMode 모델 테스트와 PlayMode 한 사이클 테스트가 있다.
- 원본과 다르게 재조정된 피해, 주기, 입력 방식이 남지 않는다.
- 모든 26개 입력 변형에서 모듈 생성과 조작이 가능하다.

## P5. 화면, 원본 Sprite, 오디오 흐름 복원

### 화면 흐름

대상: `M3UiFactory.cs`, `M3GameController.cs`, `Main.unity`, `SpriteLibrary.asset`

- [x] 인트로 시작 입력을 W/A/S/D, 방향키, 오른쪽 Shift로만 제한한다.
- [ ] 메인, 난이도, 도감, 게임 안내, 결과, FINAL 크레딧의 전환 순서를 원본과 맞춘다.
- [ ] 11페이지 도감의 순서, 입력 설명, 순환 이동을 검증한다.
- [ ] 누적 단계 안내에는 새로 추가될 게임과 시작키만 명확히 표시한다.
- [ ] 결과 화면은 일반 성공/실패, VERY HARD 코드 공개, FINAL 크레딧을 구분한다.
- [ ] 둥근 모서리는 유지하되 원본 정보 구조와 입력 가독성을 방해하지 않게 한다.
- [ ] 세 해상도와 창/전체 화면에서 네 구역, HP, 시간, 안내가 잘리지 않게 한다.

### Sprite 정책

- [x] 기존 24개 런타임 SVG에 원본 상태 SVG 34개를 역할별로 추가하고 Sprite Library에 39개 상태 참조를 연결한다.
- [x] 실제 사용하는 원본 SVG만 `Assets/Multitask/Sprites/PreservedStates` 아래로 복사하고 Scratch 회전 중심을 커스텀 피벗으로 보존한다.
- [x] Unity용 대체 이미지보다 원본 상태 Sprite를 우선 연결한다.
- [x] Scratch 텍스트 이미지는 가져오지 않고 안내와 오른쪽 Shift 키캡을 Unity 텍스트로 생성한다.
- [x] 구형 연타 게이지 100프레임은 가져오지 않고 형태만 참고한 절차형 세로 게이지를 사용한다.
- [ ] 사용하지 않는 PNG도 외부 원본 자료 폴더에서는 삭제하거나 변환하지 않는다.
- [ ] `download` 배경은 참조 근거가 생기기 전까지 런타임에서 제외한다.

### 오디오 정책

대상: `GameAudioService.cs`, `Assets/Multitask/Audio`, 난이도/씬 참조

- [ ] Scratch 원본 오디오 이름과 Unity AudioClip의 대응표를 작성한다.
- [ ] 일반 난이도별 두 BGM 후보 중 무작위 선택을 검증한다.
- [x] 인트로와 히든 스테이지에 지정된 `난이도 6 배경음악`을 연결한다.
- [x] 모든 난이도에서 조작 안내 시 BGM을 페이드 아웃·일시정지하고, 재개 시 같은 위치에서 페이드 인한다.
- [ ] 발사, 생성, 수집, 피격, 성공, 실패 효과음을 원본 사건과 연결한다.
- [ ] 음악과 효과음의 중복 AudioSource, 씬 전환 누수, 클립 누락을 검사한다.
- [ ] 원본에 없는 효과음은 기본값으로 강제하지 않고 근거를 기록한다.

### 종료 조건

- 원본과 Unity를 같은 진행 순서로 녹화했을 때 화면/오디오 사건이 대응한다.
- 히든 크레딧과 인트로·히든 상징 음악, 전 단계 페이드 일시정지·이어재생이 실제 플레이어 빌드에서 완료된다.

## P6. 기존 완료 기능 회귀 보호

다음 기능은 새 흐름을 구현하면서 깨지지 않게 유지한다.

- [ ] VERY HARD(`sourceId = 5`) 성공에서만 `1203` 카드가 보인다.
- [ ] 일반 난이도 성공, 모든 실패, FINAL 결과에서는 코드 카드가 숨겨진다.
- [ ] `1203` 입력으로만 FINAL 난이도에 진입한다.
- [ ] 설정의 효과음, 고대비, 창/전체 화면, 해상도 값이 재실행 후 유지된다.
- [ ] 버튼, 입력창, 슬롯 카드의 `ImageWithRoundedCorners`가 빌드에서도 정상 렌더링된다.
- [ ] Rounded Corners Shader가 플레이어 빌드에서 제거되지 않는다.
- [ ] 재시도는 같은 조합, 새 조합은 새 시드를 사용한다.

설정 화면과 둥근 UI는 플랫폼 편의 기능으로 유지할 수 있지만 게임 규칙, 입력 충돌, 시간, 체력에는 영향을 주면 안 된다.

## P7. 최종 검증, 문서화, 승인

### 자동 검증

- [x] Unity EditMode 전체 통과 (16/16)
- [x] Unity PlayMode 전체 통과 (4/4)
- [x] 컴파일 오류 0
- [x] Asset Import 오류 0
- [x] Missing Script/Reference 0
- [x] Shader 누락 0
- [x] `NullReferenceException` 0
- [x] Windows 개발 빌드 성공

권장 PowerShell 명령 형태:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe' `
  -batchmode -nographics -projectPath '<actual-project-root>' `
  -runTests -testPlatform EditMode -testResults '<temp-results>\editmode.xml' `
  -logFile '<temp-results>\editmode.log' -quit
```

PlayMode도 `-testPlatform PlayMode`로 별도 실행한다. 결과 XML의 test-case 수, 실패 수와 로그의 컴파일/Shader/Null 오류를 함께 확인한다.

### 수동 검증 행렬

| 항목 | 범위 |
|---|---|
| 해상도 | 1280×720, 1600×900, 1920×1080 |
| 화면 모드 | 창 모드, 전체 화면 |
| 난이도 | 일반 5종 각 1회, FINAL 성공/실패 |
| 입력 | 방향키 좌우/상하/2축, A/D, W/S, WASD, 오른쪽 Shift |
| 진행 | 1개, 2개, 3개, 4개 단계와 단계 사이 HP |
| 장기 실행 | 최소 10분, 반복 재시도/새 조합 포함 |
| 원본 비교 | 11개 게임 각각 Scratch HTML과 Unity 나란히 확인 |

### 문서 마감

- [ ] `Docs/SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`에 새로 확인한 날기/시각/오디오 근거를 반영한다.
- [ ] `Docs/USER_TEST_GUIDE.md`에서 연습/Full Run 문구와 승인되지 않은 게임 설명을 제거한다.
- [ ] `Docs/PROJECT_STRUCTURE.md`를 실제 최종 파일 구조와 맞춘다.
- [ ] 이 계획서의 상태표와 체크박스를 실제 결과로 갱신한다.
- [ ] 자동 테스트 결과와 수동 승인 결과를 분리해 기록한다.

### 최종 승인표

| 게이트 | 상태 | 증거 |
|---|---|---|
| 26개 변형/원본 충돌 규칙 | 자동 완료 | EditMode 5,000 시드 후보 관측·1,000 시드 충돌 검사 |
| 누적 1→2→3→4 진행/HP 유지 | 자동 완료 | EditMode·PlayMode 누적 세션 검사 |
| 받기 원본 규칙 | 자동 완료 | EditMode 수집/놓침 피해 검사 |
| 양궁 원본 규칙 | 자동 완료 | EditMode 충전·release·화살/표적 충돌 검사 |
| 균형 원본 규칙 | 자동 완료 | EditMode 입력 없는 교란/경계 이탈 검사 |
| 나머지 8개 수치 복원 | 코드 반영·수동 비교 대기 | 프레임/주기 코드와 모델 검사, HTML 나란히 비교 필요 |
| 원본 화면/Sprite/오디오 | 부분 완료 | 원본 상태 SVG 34개·39개 참조와 BGM 상태 전환 완료, 나란히 비교·실청 필요 |
| `1203`/설정/둥근 UI 회귀 | 자동 완료 | PlayMode VERY HARD/일반 결과·Rounded Corners 검사 |
| EditMode/PlayMode/빌드 | 자동 완료 | EditMode 16/16, PlayMode 4/4, Windows 빌드 성공 |
| 사용자 최종 승인 | 미완료 | 갱신된 사용자 테스트 가이드로 수동 확인 필요 |

Phase 2는 이 표의 모든 행이 `완료`가 되고 증거 경로가 기록된 뒤에만 완료로 선언한다.

## 7. 권장 실행 순서와 중간 점검점

```text
P0 목표 테스트
  -> P1 26개 변형/조합기
  -> P2 누적 세션
  -> P3 받기/양궁/균형
  -> P4 나머지 8개 게임
  -> P5 화면/Sprite/오디오
  -> P6 기존 기능 회귀
  -> P7 전체 테스트/빌드/사용자 승인
```

각 패키지 종료 시 다음 네 항목을 남긴다.

1. 변경 파일 목록
2. 원본 근거 링크 또는 SourceAudit 위치
3. 통과한 자동 테스트
4. 남아 있는 수동 확인 또는 위험

P1과 P2를 끝내기 전에 미니게임 세부 조정을 대량으로 시작하지 않는다. 입력 변형과 활성 모듈 수가 바뀌면 모듈 테스트 조건도 바뀌므로, 조합기와 세션을 먼저 확정해야 한다.

## 8. 구현 중 판단이 필요한 경계

현재 즉시 작업을 막는 사용자 결정은 없다. 다음 항목만 실행 근거 확인이 필요하다.

- 날기 장애물의 정확한 원본 형태
- 프레임 단위 속도를 Unity 초 단위로 환산할 때 사용할 실제 Scratch 체감 프레임률
- 원본 PNG 121개 중 각 게임 의상과 정확히 대응하는 파일
- 난이도별 BGM 후보와 FINAL 네 단계 음악의 정확한 파일 대응

이 항목은 패키징 HTML과 원본 자산에서 먼저 조사한다. 근거가 끝내 확인되지 않는 경우 임의로 결정하지 말고, 가능한 선택지와 시각/게임플레이 차이를 사용자에게 제시한 뒤 승인을 받는다.
