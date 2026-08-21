# Phase 3 사용자 인수인계

이 문서는 사용자가 현재 프로젝트와 Gate D 재검증 결과를 직접 열어 보고 최종 Gate E를 승인하기 위한 안내서다.

> 최신 상태: Web 한글·레이아웃 문제는 BMJUA 정적 TMP 폰트 내장으로 해결됐고 Windows/Web 자동 Gate D가 통과했다. 아래의 과거 Gate D 경로 설명은 비교 근거로 유지한다. 자동 검증은 `AUTOMATED_GATE_GUIDE.md`, 최종 판정은 `PHASE3_COMPLETION_REPORT.md`를 먼저 읽는다.

## 가장 먼저 알아둘 내용

- 실제 Unity 프로젝트는 같은 이름의 폴더 안에 한 번 더 들어 있다.
- 대표 자산 실험에서 확인한 `TexturedSprite` 정책을 SVG 58개 전체에 적용했다.
- `SEED 1203`은 게임 규칙상 필요한 HUD가 아니라 내부 시드를 표시하던 진단 텍스트다.
- 현재 Git 작업 트리는 Phase 2 변경이 많이 남아 있으므로 임의로 Revert, Reset, Reimport All을 하지 않는 편이 안전하다.
- GPT는 Gate C 승인 범위에서 전체 SVG와 Seed HUD를 수정했다. Gate D에서는 사용자가 만든 Windows/Web 빌드를 읽기·실행만 했고 빌드 파일은 변경하지 않았다.
- 후속 재검증용 Windows/Web 빌드는 프로젝트의 Git 제외 폴더 `ValidationArtifacts`에만 생성했으며 사용자 외부 빌드 폴더는 계속 변경하지 않았다.

## 1. 폴더 지도

### Unity 프로젝트

```text
C:\Users\USER\Desktop\Unity\01. Unity_Project_Files\2d_multitask_scratch\2d_multitask_scratch
```

이 폴더 안에 `Assets`, `Packages`, `ProjectSettings`가 있다. Unity Hub에서 프로젝트를 추가할 때 바깥 폴더가 아니라 이 안쪽 폴더를 선택한다.

### 원본 Scratch 자료

```text
C:\Users\USER\Desktop\임시 multitask 자료
```

원본 HTML, SB3/JSON, SVG 등의 비교 근거다. 직접 삭제·변환하지 않는다.

### Windows 테스트 빌드

```text
C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_windows
```

Gate D에서 사용자가 만든 최신 빌드는 이 폴더 루트의 `2d_multitask_scratch.exe`다. GPT가 이후 별도 테스트 빌드를 만들 때는 사용자의 승인 후 이 Windows 전용 영역만 사용한다.

### 사용자 Web 작업 영역

```text
C:\Users\USER\Desktop\Unity\02. Unity_Build_Profiles\2d_multitask_scratch_web_development
```

Gate D에서 발견한 실제 Web Development 출력 경로다. 사용자가 직접 빌드·배포할 영역이며 GPT는 기존 빌드를 읽기·실행만 했다.

## 2. Unity에서 현재 화면 열기

1. Unity Hub에서 위 실제 프로젝트 폴더를 연다.
2. Editor 버전이 `6000.3.15f1`인지 확인한다.
3. `Assets/Multitask/Scenes/Main.unity`를 연다.
4. Play를 누르고 게임을 시작한다.
5. 런타임 Hierarchy에서 다음 구조를 펼친다.

```text
Main scene의 Controller 오브젝트
└─ MultitaskRuntimeUI
   └─ SessionScreen
      ├─ HudHeader
      └─ GameGrid
         ├─ Slot1
         ├─ Slot2
         ├─ Slot3
         └─ Slot4
```

이 UI는 실행 중 코드가 생성한다. Play를 끄면 사라지는 것이 정상이다.

## 3. 1px Sprite 문제를 직접 확인하는 법

### 대표 자산

1. Project 창에서 `Assets/Multitask/Sprites/click-button.svg`를 선택한다.
2. Inspector의 SVG 생성 타입을 확인한다.
3. 현재 모든 SVG의 메타 기준 값은 `Textured Sprite`다.
4. 같은 파일의 Pixels Per Unit은 `100`이다.
5. Play Mode의 연타 패널에서 버튼이 점이 아니라 원형으로 보이는지 확인한다.

Gate B에서 `UI SVG Image`는 기존 uGUI `Image`와 호환되지 않았고 `Textured Sprite`가 정상 동작했다. Gate C에서 나머지 57개도 같은 정책으로 전환했으며 참조와 Pivot 보존 검사를 통과했다.

### 코드가 의도한 크기

`Assets/Multitask/Runtime/UI/M3GameController.cs`의 ClickGauge 생성 코드는 버튼을 118×118로 만든다. 1280×720이라면 대략 79×79px로 보여야 한다. 점 하나는 의도된 크기가 아니다.

### 확인할 추가 자산

- `catch-player.svg`: 받기 플레이어
- `shoot-projectile.svg`: 쏘기 탄
- `enter-player.svg`: 들어가기 플레이어
- `Assets/Multitask/Sprites/PreservedStates`: 피격·경고·성공 상태

## 4. `SEED 1203`을 직접 확인하는 법

### Scene Inspector

1. `Main.unity`를 연다.
2. `M3GameController` 컴포넌트가 있는 오브젝트를 선택한다.
3. `Initial Seed`가 `1`로 저장되어 있는지 확인한다.

### 코드

- `M3GameController.cs`의 `DefaultSessionSeed`도 `1`이다.
- `M3UiFactory`와 `UpdateHud()`에는 Seed Text 생성·갱신 경로가 없다.
- 같은 파일의 `DefaultFinalUnlockCode`도 `1203`이다.

스크린샷의 숫자는 FINAL 카드가 아니라 별도의 RNG 시드 Text였다. 현재 제품 HUD에서는 제거됐고, `1203` FINAL 코드 규칙은 유지된다.

## 5. 현재 문서 읽는 순서

1. `Docs/Phase3/README.md`
2. `Docs/Phase3/PHASE3_COMPLETION_REPORT.md`
3. `Docs/Phase3/AUTOMATED_GATE_GUIDE.md`
4. `Docs/Phase3/GATE_D_REVALIDATION_RESULT.md`
5. `Docs/Phase3/PHASE3_CURRENT_STATE_AND_PLAN.md`
6. `Docs/GAME_DESIGN_SPEC.md`
7. `Docs/IMPLEMENTATION_STATUS.md`
8. `Docs/USER_TEST_GUIDE.md`
9. 필요할 때만 `Docs/SourceAudit/ORIGINAL_GAME_UNDERSTANDING_2026-08-09.md`

`Docs/Archive/Legacy`는 과거 문서다. 현재 구현 결정을 내릴 때 우선 사용하지 않는다.

## 6. 건드려도 되는 곳과 조심할 곳

### 살펴보기 좋은 곳

- `Assets/Multitask/Runtime/UI`: 화면 생성과 전체 UI 흐름
- `Assets/Multitask/Runtime/Gameplay`: 각 미니게임 규칙
- `Assets/Multitask/Data`: 난이도, 변형, SpriteLibrary
- `Assets/Multitask/Sprites`: 기본 SVG
- `Assets/Multitask/Sprites/PreservedStates`: 상태 SVG
- `Docs/Phase3`: 이번 작업 기준

### 임의 수정하지 않을 곳

- `Library`, `Logs`, `UserSettings`: Unity가 생성하는 로컬 상태
- `Docs/SourceAudit/Generated`: 감사 도구가 자동 생성하는 문서
- `Assets/300Mind`, `Assets/Casual Game Sounds U6`, `Assets/vFolders`: 제3자 패키지 구조
- 외부 원본 Scratch 자료
- `2d_multitask_scratch_web_development`: 이번 Gate D에서 확인한 사용자 Web Development 빌드

## 7. Windows 빌드 실행 주의

`2d_multitask_scratch.exe`만 다른 곳으로 복사하면 실행되지 않는다. 다음 항목이 들어 있는 빌드 폴더 전체를 함께 유지한다.

- `2d_multitask_scratch.exe`
- `2d_multitask_scratch_Data`
- `UnityPlayer.dll`
- `MonoBleedingEdge`
- 기타 함께 생성된 DLL과 런타임 폴더

기존 Phase 2 빌드는 비교용으로 보존한다. Phase 3 빌드가 생겨도 기존 폴더를 덮어쓰지 않는다.

## 8. 사용자가 남겨 주면 좋은 결과

```text
확인한 화면 해상도:
확인한 빌드 또는 Unity Play Mode:

click-button.svg Inspector의 생성 타입:
연타 버튼이 점처럼 보임: 예 / 아니오
세로 게이지는 정상 크기: 예 / 아니오
받기 플레이어가 점처럼 보임: 예 / 아니오
쏘기 탄과 목표가 점처럼 보임: 예 / 아니오

HUD에 SEED 1203이 보임: 예 / 아니오
원하는 시드 진단 방식: 완전 숨김 / 개발 빌드에서만 별도 표시

Phase 3 Gate D 결과 승인: 승인 / 수정 요청
수정 요청:
```

## 9. Phase 3 첫 구현 후 공동 체크리스트

- [ ] 연타 버튼이 의도된 원형 크기로 보인다.
- [ ] 받기 플레이어와 음식이 구분되어 보인다.
- [ ] 쏘기 플레이어, 탄, 목표가 구분되어 보인다.
- [ ] 들어가기 플레이어와 목표가 구분되어 보인다.
- [ ] 다른 7개 게임의 핵심 Sprite도 점으로 보이지 않는다.
- [ ] 오브젝트 외형과 충돌 범위가 맞는다.
- [ ] 일반 HUD에 `SEED`가 없다.
- [ ] VERY HARD 성공 전에는 `1203` 카드가 보이지 않는다.
- [ ] `다시 도전`은 같은 조합, `새 조합`은 새 조합이다.
- [ ] Windows 테스트 빌드는 `2d_multitask_scratch_windows`에 있다.
- [ ] Web에서 한글 메뉴와 안내가 빠지지 않는다.
- [ ] Web 인트로에서 `MULTI`와 `TASK`가 겹치지 않는다.
- [ ] Windows 실제 키보드의 RIGHT SHIFT가 안내 진행과 클릭 게이지에 동작한다.
- [ ] Windows에서 WASD·방향키·RIGHT SHIFT 동시 입력을 확인했다.
- [ ] 10분 동안 재시도·새 조합을 포함해 플레이했다.
- [ ] `2d_multitask_scratch_web_development`에는 GPT가 만든 빌드 변경이 없다.

## 10. 다음 진행 요청 예시

자동 Gate 증거를 검토하고 실제 키보드·플레이 감각까지 확인했다면 다음처럼 요청한다.

```text
Phase 3 Gate E 승인합니다. 실제 RIGHT SHIFT와 동시 입력, 최종 플레이 감각을 확인했습니다. Phase 3를 종료하고 Git 정리 범위를 제안해 주세요.
```

Gate E는 2026-08-21 사용자 승인으로 클로즈됐고 Phase 3는 종료됐다. 후속 작업은 `Docs/Phase4/`를 본다.
